using System;
using UnityEngine;

public enum UnderBedState { Dormant, Scratching, Emerging, FullyExposed, PlayerHiding, Retreat, Attack }
public enum UnderBedOutcome { Canceled, Defended, Failed, FakeOut }

// A future shared director can implement this contract; no other threat locations are created here.
public interface IMonsterEncounterCoordinator
{
    bool TryStartEncounter(UnderBedMonsterAI encounter);
    void EncounterEnded(UnderBedMonsterAI encounter, UnderBedOutcome outcome);
}

[DefaultExecutionOrder(25)]
public sealed class UnderBedMonsterAI : MonoBehaviour
{
    public BedroomPhaseController phases;
    public BlanketController blanket;
    public UnderBedEncounterConfig[] nightConfigs;
    public Transform visualRoot, head, hiddenPosition, emergingPosition, exposedPosition, attackPosition;
    public Renderer[] handRenderers, headRenderers, bodyRenderers, legRenderers;
    public AudioSource scratchingSource, emergingSource, exposedSource, breathingSource, retreatSource, safeCueSource, attackSource;
    [Tooltip("Optional future director implementing IMonsterEncounterCoordinator.")] public MonoBehaviour encounterCoordinator;
    [Tooltip("Plays the Mouth clips: Emerge (stretched to the night's emerging time), Exposed, Retreat, Attack.")] public MonsterAnimation anim;
    [Tooltip("The bite frame of Mouth_Attack (frame 11 at 24 fps). The clip itself lands the mouth in the player's face.")] [Min(0)] public float biteSeconds = 11 / 24f;
    public bool encountersEnabled = true;
    [Tooltip("Loud 2D sting when this monster attacks (plus a short camera shake). Optional.")] public AudioClip jumpscareSting;

    public bool attacksEnabled = true;
    [Header("Caught standing (T16): Mouth_AttackStanding")]
    [Tooltip("The bed's floor footprint (Bed frame). The clip's root goes under the player's eye, facing away from the nearest point of it, so the monster starts between the bed and the player.")]
    public BoxCollider bedFootprint;
    [Tooltip("Room floor height (world y).")] public float floorHeight;
    [Tooltip("Eye height Mouth_AttackStanding was authored for; the root is raised/lowered by the difference (at most standingMaxLift).")] public float standingClipEyeHeight = 1.65f;
    [Min(0)] public float standingMaxLift = .15f;
    [Tooltip("Bite frame 15 of 24 fps: a small camera shake.")] [Min(0)] public float standingBiteSeconds = 15 / 24f;
    [Tooltip("Frame 21, after the head shake: the lose screen.")] [Min(0)] public float standingLoseSeconds = 21 / 24f;
    [Tooltip("The camera turns to the head over this time, then follows it at standingFollowRate (slerp 1 - exp(-rate dt)).")] [Min(.01f)] public float standingTurnSeconds = .12f;
    [Min(0)] public float standingFollowRate = 20;
    [Range(0, 1)] public float standingBiteShake = .4f;
    public const string StandingClip = "Mouth_AttackStanding";
    bool standingCatch, standingBitten;
    // True while Mouth_AttackStanding plays (out of bed when it came out).
    public bool CatchingStanding => State == UnderBedState.Attack && standingCatch;
    public bool preserveAttackTailOnLoss = true;
    [SerializeField] UnderBedState currentState = UnderBedState.Dormant;
    [SerializeField] float stateTime, dormantRemaining, hiddenHoldTime;
    public UnderBedState State => currentState;
    public float StateElapsed => stateTime;
    public UnderBedEncounterConfig CurrentConfig => nightConfigs == null || nightConfigs.Length == 0 ? null : nightConfigs[Mathf.Clamp(phases.tasks.CurrentDay - 1, 0, nightConfigs.Length - 1)];
    public float RemainingReaction => State == UnderBedState.FullyExposed ? Mathf.Max(0, (float)(reactionDeadline - Time.timeAsDouble)) : 0;
    public float RemainingDormant => dormantRemaining;
    public float HiddenHoldTime => hiddenHoldTime;
    public bool SafeToUncover { get; private set; }
    public bool FakeOut { get; private set; }
    public int SuccessfulDefenses { get; private set; }
    public int FailedDefenses { get; private set; }
    public event Action<UnderBedState> StateChanged;
    public event Action<UnderBedMonsterAI> EncounterBegan, DefenseSucceeded, DefenseFailed;
    public event Action<UnderBedMonsterAI, UnderBedOutcome> EncounterEnded;
    public event Action SafeToUncoverCue;
    bool sessionActive, encounterActive;
    int releaseWarnings;
    float safeCueUntil;
    double reactionDeadline;
    uint exposureSequence;
    IMonsterEncounterCoordinator Coordinator => encounterCoordinator as IMonsterEncounterCoordinator;
    bool NightActive => phases.State == BedroomPhase.NightGameplay && phases.night.Running;
    void OnEnable()
    {
        if (blanket != null) { blanket.CoverStarted += OnCoverStarted; blanket.CoverReleased += OnCoverReleased; }
        if (phases != null) phases.PhaseChanged += OnPhaseChanged;
    }
    void Start() { HideVisual(); }
    void OnDisable()
    {
        if (blanket != null) { blanket.CoverStarted -= OnCoverStarted; blanket.CoverReleased -= OnCoverReleased; }
        if (phases != null) phases.PhaseChanged -= OnPhaseChanged;
        StopSession(); if (attackSource) attackSource.Stop();
    }
    void OnPhaseChanged(BedroomPhase state) { if (state != BedroomPhase.NightGameplay) StopSession(); }
    void Update()
    {if(GamePause.IsPaused)return;
        var config = CurrentConfig;
        if (!NightActive || !encountersEnabled || config == null || !config.encounterEnabled) { if (sessionActive || encounterActive) StopSession(); return; }
        if (!sessionActive) { sessionActive = true; ResetEncounter(); }
        stateTime += Time.deltaTime;
        switch (State)
        {
            case UnderBedState.Dormant:
                dormantRemaining -= Time.deltaTime;
                if (dormantRemaining <= 0 && !(encounterCoordinator is BedroomEncounterDirector)) TryBegin();
                break;
            case UnderBedState.Scratching:
                if (stateTime >= config.scratchingDuration) { if (FakeOut) EndFakeOut(); else if (phases.PlayerUpAtNight) CaughtStanding(); else ChangeState(UnderBedState.Emerging); }
                break;
            case UnderBedState.Emerging:
                AnimateEmergence(Mathf.Clamp01(stateTime / config.emergingDuration));
                if (stateTime >= config.emergingDuration && (!(encounterCoordinator is BedroomEncounterDirector sharedDirector) || sharedDirector.TryBeginDefense(this))) Expose(config.reactionWindow);
                break;
            case UnderBedState.FullyExposed:
                if (encounterCoordinator is BedroomEncounterDirector director && director.DeferBedAttack(this)) { reactionDeadline += Time.deltaTime; break; }
                if (phases.PlayerState != NightPlayerState.InBed) { FailDefense("Return-to-bed grace expired"); break; }
                if (Time.timeAsDouble >= reactionDeadline) FailDefense("Missed the exposed reaction window");
                break;
            case UnderBedState.PlayerHiding:
                if (blanket.IsCovered && blanket.HoldRequested) hiddenHoldTime += Time.deltaTime;
                // Retreat occupies the final part of the required hold: default total is about 3 seconds, not 3+2.
                if (hiddenHoldTime >= Mathf.Max(0, config.requiredHidingDuration - config.retreatDuration)) BeginRetreat();
                break;
            case UnderBedState.Retreat:
                if (blanket.IsCovered && blanket.HoldRequested) hiddenHoldTime += Time.deltaTime;
                AnimateRetreat(Mathf.Clamp01(stateTime / config.retreatDuration));
                if (stateTime >= config.retreatDuration && hiddenHoldTime >= config.requiredHidingDuration) Succeed();
                break;
            case UnderBedState.Attack:
                if (!attacksEnabled) { Finish(UnderBedOutcome.Failed); ReturnDormant(); break; }
                if (standingCatch)
                {
                    // The burst, the scuttle, the leap, the bite (frame 15) and the head shake are all in the clip; the root stays put.
                    if (!standingBitten && stateTime >= standingBiteSeconds) { standingBitten = true; phases.ShakeCamera(standingBiteShake); }
                    if (stateTime >= standingLoseSeconds) { Finish(UnderBedOutcome.Failed); phases.LoseNight(LoseCause.UnderBed); }
                    break;
                }
                // The lunge onto the mattress, the bite (frame 11) and the head shake are all in Mouth_Attack; the root stays on its anchor.
                if (stateTime >= config.attackDuration) { Finish(UnderBedOutcome.Failed); phases.LoseNight(LoseCause.UnderBed); }
                break;
        }
    }
    void LateUpdate()
    {
        if (State == UnderBedState.Attack && attackSource) attackSource.transform.position = head.position;
    }
    bool TryBegin(bool forced = false)
    {
        if (!NightActive || !encountersEnabled || CurrentConfig == null || !CurrentConfig.encounterEnabled) return false;
        if (Coordinator != null && !(forced && encounterCoordinator is BedroomEncounterDirector shared ? shared.TryAcquire(this) : Coordinator.TryStartEncounter(this))) { dormantRemaining = CurrentConfig.directorRetryDelay; return false; }
        encounterActive = true; SafeToUncover = false; hiddenHoldTime = 0; releaseWarnings = 0;
        FakeOut = encounterCoordinator is BedroomEncounterDirector roller ? roller.RollChance(CurrentConfig.fakeOutChance) : UnityEngine.Random.value < CurrentConfig.fakeOutChance;
        ChangeState(UnderBedState.Scratching); HideVisual(); StopAudio(); Play(scratchingSource, CurrentConfig.scratching, CurrentConfig.loopScratching);
        EncounterBegan?.Invoke(this); return true;
    }
    void ChangeState(UnderBedState value)
    {
        if (value != UnderBedState.Attack) standingCatch = false;
        currentState = value; stateTime = 0; StateChanged?.Invoke(value);
        if (anim) switch (value)
        {
            case UnderBedState.Emerging: anim.Play("Mouth_Emerge", CurrentConfig.emergingDuration, true); break;
            case UnderBedState.FullyExposed: case UnderBedState.PlayerHiding: anim.Play("Mouth_Exposed"); break;
            case UnderBedState.Retreat: anim.Play("Mouth_Retreat", CurrentConfig.retreatDuration, true); break;
            case UnderBedState.Attack: if (standingCatch) anim.Play(StandingClip, 0, true, true); else anim.Play("Mouth_Attack", 0, true); break;
            case UnderBedState.Dormant: case UnderBedState.Scratching: anim.Stop(); break;
        }
        if (value == UnderBedState.Emerging) { Stop(scratchingSource); Play(emergingSource, CurrentConfig.emerging); }
    }
    void Expose(float window)
    {
        AnimateEmergence(1); ChangeState(UnderBedState.FullyExposed); reactionDeadline = Time.timeAsDouble + window;
        if (encounterCoordinator is BedroomEncounterDirector director) { director.BeginBedDefense(this); reactionDeadline += director.ConcurrentDefenseGrace(this); }
        exposureSequence = blanket.PressSequence;
        Stop(scratchingSource); Stop(emergingSource); Play(exposedSource, CurrentConfig.exposed, CurrentConfig.loopExposed); Play(breathingSource, CurrentConfig.breathing, true);
    }
    void OnCoverStarted(BlanketController cover)
    {
        if (!NightActive || State != UnderBedState.FullyExposed || Time.timeAsDouble >= reactionDeadline) return;
        if (cover.PressSequence <= exposureSequence || !cover.FreshUncoveredPress) return;
        hiddenHoldTime = 0; ChangeState(UnderBedState.PlayerHiding);
    }
    void OnCoverReleased(BlanketController cover)
    {
        if (!NightActive || (State != UnderBedState.PlayerHiding && State != UnderBedState.Retreat)) return;
        if (CurrentConfig.earlyReleaseRule == UnderBedEncounterConfig.EarlyReleaseRule.OneWarning && releaseWarnings == 0)
        {
            releaseWarnings++; hiddenHoldTime = 0; Expose(CurrentConfig.warningReactionWindow);
            if (CurrentConfig.logDefenses) Debug.Log("Under-bed warning: blanket released early. Uncover fully and time a fresh hold.");
        }
        else FailDefense("Released blanket before the retreat cue");
    }
    void BeginRetreat()
    {
        ChangeState(UnderBedState.Retreat); Stop(breathingSource); Play(retreatSource, CurrentConfig.retreating);
    }
    void Succeed()
    {
        SafeToUncover = true; safeCueUntil = Time.time + 3; SuccessfulDefenses++;
        Stop(retreatSource); Play(safeCueSource, CurrentConfig.safeToUncover);
        SafeToUncoverCue?.Invoke(); DefenseSucceeded?.Invoke(this);
        if (CurrentConfig.logDefenses) Debug.Log("Under-bed defense succeeded. Safe to uncover.");
        Finish(UnderBedOutcome.Defended); ReturnDormant();
    }
    // Director: a wrong defense while it is out (exposed, or the player hiding from it).
    public void FailWrongDefense() { if (NightActive && (State == UnderBedState.FullyExposed || State == UnderBedState.PlayerHiding || State == UnderBedState.Retreat)) FailDefense("Wrong defense"); }
    void FailDefense(string reason)
    {
        FailedDefenses++; DefenseFailed?.Invoke(this);
        if (CurrentConfig.logDefenses) Debug.Log("Under-bed defense failed: " + reason);
        if (!attacksEnabled) { Finish(UnderBedOutcome.Failed); ReturnDormant(); return; }
        phases.PlayJumpscare(jumpscareSting);
        Pin(); SetVisible(true, true, true, true);
        phases.SetObservationLock(this, true); ChangeState(UnderBedState.Attack); StopAudio(); Play(attackSource, CurrentConfig.attacking);
    }
    // Out of bed when it would come out: an instant loss (ReturningToBed counts as in bed). It bursts out from under the bed
    // and attacks the player where they stand (Mouth_AttackStanding), then the lose screen. Without the clip: sting, lose screen.
    void CaughtStanding()
    {
        phases.FreezeForAttack();
        if (!attacksEnabled) { FailDefense("Out of bed when it came out"); return; }
        FailedDefenses++; DefenseFailed?.Invoke(this);
        if (CurrentConfig.logDefenses) Debug.Log("Under-bed defense failed: out of bed when it came out");
        phases.PlayJumpscare(jumpscareSting, false); StopAudio();
        if (!anim || anim.Length(StandingClip) <= 0) { phases.ShakeCamera(1); Finish(UnderBedOutcome.Failed); phases.LoseNight(LoseCause.UnderBed); return; }
        PlaceStandingRoot(); SetVisible(true, true, true, true); phases.SetObservationLock(this, true);
        standingCatch = true; standingBitten = false; ChangeState(UnderBedState.Attack); Play(attackSource, CurrentConfig.attacking);
        phases.TrackCamera(head, standingTurnSeconds, standingFollowRate);
    }
    // The clip's root: on the floor under the player's eye, yaw only, forward = from the nearest point of the bed's footprint to
    // the player (the monster starts 1.6 m behind the root, toward the bed). Inside the footprint: it comes from in front.
    void PlaceStandingRoot()
    {
        var eye = phases.view.transform.position; Vector3 away = Vector3.zero;
        if (bedFootprint) { var b = bedFootprint.bounds; away = new Vector3(eye.x - Mathf.Clamp(eye.x, b.min.x, b.max.x), 0, eye.z - Mathf.Clamp(eye.z, b.min.z, b.max.z)); }
        if (away.sqrMagnitude < 1e-4f) away = Vector3.ProjectOnPlane(-phases.view.transform.forward, Vector3.up);
        if (away.sqrMagnitude < 1e-4f) away = Vector3.forward;
        float lift = Mathf.Clamp(eye.y - floorHeight - standingClipEyeHeight, -standingMaxLift, standingMaxLift);
        visualRoot.SetPositionAndRotation(new Vector3(eye.x, floorHeight + lift, eye.z), Quaternion.LookRotation(away.normalized, Vector3.up));
    }
    // Scratching stops and nothing emerges; ends like a real encounter so pacing and cooldown still apply.
    void EndFakeOut()
    {
        Stop(scratchingSource);
        if (CurrentConfig.logDefenses) Debug.Log("Under-bed fake-out: scratching stopped without emergence.");
        Finish(UnderBedOutcome.FakeOut); ReturnDormant(); FakeOut = false;
    }
    void ReturnDormant()
    {
        Stop(exposedSource); // the chatter ends with the encounter: silence = it has gone
        ChangeState(UnderBedState.Dormant); HideVisual(); phases.SetObservationLock(this, false);
        dormantRemaining = encounterCoordinator is BedroomEncounterDirector scheduler ? scheduler.SampleCooldown(CurrentConfig.cooldownRange) : UnityEngine.Random.Range(Mathf.Max(0, CurrentConfig.cooldownRange.x), Mathf.Max(CurrentConfig.cooldownRange.x, CurrentConfig.cooldownRange.y));
    }
    void Finish(UnderBedOutcome outcome)
    {
        if (!encounterActive) return; encounterActive = false;
        Coordinator?.EncounterEnded(this, outcome); EncounterEnded?.Invoke(this, outcome);
    }
    void StopSession()
    {
        bool keepAttack = preserveAttackTailOnLoss && phases && phases.State == BedroomPhase.NightLost && State == UnderBedState.Attack;
        Vector3 attackAudioPosition = attackSource ? attackSource.transform.position : Vector3.zero;
        if (encounterCoordinator is BedroomEncounterDirector shared) shared.CancelRequest(this);
        Finish(UnderBedOutcome.Canceled); sessionActive = false; currentState = UnderBedState.Dormant; stateTime = 0; SafeToUncover = false;
        HideVisual(); StopAudio(keepAttack ? attackSource : null); if (phases != null) phases.SetObservationLock(this, false);
        if (keepAttack && attackSource) attackSource.transform.position = attackAudioPosition;
    }
    public bool StartScheduledEncounter() { if (State != UnderBedState.Dormant) return false; sessionActive = true; return TryBegin(true); }
    public bool ForceStartEncounter()
    {
        if (!Application.isPlaying || !NightActive || !encountersEnabled || CurrentConfig == null) return false;
        if (!sessionActive) sessionActive = true;
        ResetEncounter(); return TryBegin(true);
    }
    [ContextMenu("Force encounter (Play mode night only)")]
    void DebugForceStart() { ForceStartEncounter(); }
    [ContextMenu("Reset encounter")]
    public void ResetEncounter()
    {
        Finish(UnderBedOutcome.Canceled); ChangeState(UnderBedState.Dormant); HideVisual(); StopAudio();
        SafeToUncover = FakeOut = false; hiddenHoldTime = 0; releaseWarnings = 0;
        dormantRemaining = encounterCoordinator is BedroomEncounterDirector ? 0 : CurrentConfig == null ? 15 : CurrentConfig.initialDelay;
        if (phases != null) phases.SetObservationLock(this, false);
    }
    public void SetEncountersEnabled(bool value) { encountersEnabled = value; if (!value) StopSession(); }
    // The Mouth clips are authored relative to hiddenPosition and do all the crawling, turning, rising and lunging:
    // the root sits there in every state. Emerge starts under the bed, so the model can be visible from its first frame.
    void Pin() { if (visualRoot != null && hiddenPosition != null) visualRoot.SetPositionAndRotation(hiddenPosition.position, hiddenPosition.rotation); }
    void AnimateEmergence(float t) { Pin(); SetVisible(true, true, true, true); }
    void AnimateRetreat(float t) { Pin(); SetVisible(t < 1, t < 1, t < 1, t < 1); }
    void HideVisual() { SetVisible(false, false, false, false); Pin(); }
    void SetVisible(bool hand, bool face, bool body, bool legs)
    {
        Visible(handRenderers, hand); Visible(headRenderers, face); Visible(bodyRenderers, body); Visible(legRenderers, legs);
    }
    static void Visible(Renderer[] renderers, bool value) { if (renderers != null) foreach (var r in renderers) if (r != null) r.enabled = value; }
    static void Play(AudioSource source, AudioClip clip, bool loop = false) { if (source == null || clip == null) return; source.clip = clip; source.loop = loop; source.Play(); }
    static void Stop(AudioSource source) { if (source != null) source.Stop(); }
    void StopAudio(AudioSource preserve = null) { foreach (var source in new[] { scratchingSource, emergingSource, exposedSource, breathingSource, retreatSource, safeCueSource, attackSource }) if (source != preserve) Stop(source); }
    public string Cue
    {
        get
        {
            if (CurrentConfig == null || !NightActive || State == UnderBedState.Attack) return "";
            // Standing while it scratches: "Get back in bed!" on every night (the Hints setting still hides it).
            if (phases.PlayerState != NightPlayerState.InBed && State == UnderBedState.Scratching) return GameText.Cue("cue.getBackToBed");
            if (!CurrentConfig.showTextCues && !(encounterCoordinator is BedroomEncounterDirector cueDirector && cueDirector.showThreatCuesOnAllNights)) return "";
            if (phases.PlayerState != NightPlayerState.InBed && State != UnderBedState.Dormant) return GameText.Cue("underBed.returnToBed");
            if (SafeToUncover && Time.time < safeCueUntil) return GameText.Cue("underBed.safe");
            if ((State == UnderBedState.Emerging || State == UnderBedState.FullyExposed) && blanket.HoldRequested) return GameText.Cue("underBed.tooSoon");
            if (State == UnderBedState.Scratching) return GameText.Cue("underBed.scratching");
            if (State == UnderBedState.Emerging) return GameText.Cue("underBed.emerging");
            if (State == UnderBedState.FullyExposed) return releaseWarnings > 0 ? GameText.Cue("underBed.exposedWarned") : GameText.Cue("underBed.exposed");
            if (State == UnderBedState.PlayerHiding || State == UnderBedState.Retreat) return GameText.Cue("underBed.hiding");
            return "";
        }
    }
}







