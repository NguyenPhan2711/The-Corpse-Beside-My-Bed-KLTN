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
    [Header("Chomp (Mouth_Attack moves the body itself)")]
    [Tooltip("Where the mouth is at the bite frame, in the visual root's space (measured from the clip by MonsterSceneSetup).")] public Vector3 biteMouthOffset = new Vector3(0, 1.2f, 1);
    [Tooltip("The bite frame of Mouth_Attack (frame 11 at 24 fps).")] [Min(0)] public float biteSeconds = 11 / 24f;
    [Tooltip("At the bite the mouth is this far in front of the bed camera.")] [Min(0)] public float biteDistance = .4f;
    public bool encountersEnabled = true;
    [Tooltip("Loud 2D sting when this monster attacks (plus a short camera shake). Optional.")] public AudioClip jumpscareSting;

    public bool attacksEnabled = true;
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
    Vector3 retreatStart;
    Quaternion retreatRotation;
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
                if (stateTime >= config.scratchingDuration) { if (FakeOut) EndFakeOut(); else ChangeState(UnderBedState.Emerging); }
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
                // The lunge, bite and head shake are in Mouth_Attack; the root stays where FailDefense put it.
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
        currentState = value; stateTime = 0; StateChanged?.Invoke(value);
        if (anim) switch (value)
        {
            case UnderBedState.Emerging: anim.Play("Mouth_Emerge", CurrentConfig.emergingDuration, true); break;
            case UnderBedState.FullyExposed: case UnderBedState.PlayerHiding: anim.Play("Mouth_Exposed"); break;
            case UnderBedState.Retreat: anim.Play("Mouth_Retreat", CurrentConfig.retreatDuration, true); break;
            case UnderBedState.Attack: anim.Play("Mouth_Attack", 0, true); break;
            case UnderBedState.Dormant: case UnderBedState.Scratching: anim.Stop(); break;
        }
        if (value == UnderBedState.Emerging) { Stop(scratchingSource); Play(emergingSource, CurrentConfig.emerging); }
    }
    void Expose(float window)
    {
        AnimateEmergence(1); ChangeState(UnderBedState.FullyExposed); reactionDeadline = Time.timeAsDouble + window;
        if (encounterCoordinator is BedroomEncounterDirector director) { director.BeginBedDefense(this); reactionDeadline += director.ConcurrentDefenseGrace(this); }
        exposureSequence = blanket.PressSequence;
        Stop(scratchingSource); Stop(emergingSource); Play(exposedSource, CurrentConfig.exposed); Play(breathingSource, CurrentConfig.breathing, true);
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
        retreatStart = visualRoot.position; retreatRotation = visualRoot.rotation;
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
    void FailDefense(string reason)
    {
        FailedDefenses++; DefenseFailed?.Invoke(this);
        if (CurrentConfig.logDefenses) Debug.Log("Under-bed defense failed: " + reason);
        if (!attacksEnabled) { Finish(UnderBedOutcome.Failed); ReturnDormant(); return; }
        phases.PlayJumpscare(jumpscareSting);
        PlaceForBite(); SetVisible(true, true, true, true);
        phases.SetObservationLock(this, true); ChangeState(UnderBedState.Attack); StopAudio(); Play(attackSource, CurrentConfig.attacking);
    }
    // Mouth_Attack lunges the body about 1 m forward and 0.6 m up. Face the bed camera (yaw only) and stand back far enough
    // that at the bite frame the mouth is biteDistance in front of the camera, filling the screen.
    void PlaceForBite()
    {
        var view = phases.view.transform; var target = view.position + view.forward * biteDistance;
        var facing = Vector3.ProjectOnPlane(view.position - target, Vector3.up); if (facing.sqrMagnitude < 1e-4f) facing = Vector3.ProjectOnPlane(view.position - visualRoot.position, Vector3.up);
        var rotation = Quaternion.LookRotation(facing.normalized, Vector3.up);
        visualRoot.SetPositionAndRotation(target - rotation * Vector3.Scale(biteMouthOffset, visualRoot.lossyScale), rotation);
    }
    public Vector3 BiteTarget => phases.view.transform.position + phases.view.transform.forward * biteDistance;
    // Scratching stops and nothing emerges; ends like a real encounter so pacing and cooldown still apply.
    void EndFakeOut()
    {
        Stop(scratchingSource);
        if (CurrentConfig.logDefenses) Debug.Log("Under-bed fake-out: scratching stopped without emergence.");
        Finish(UnderBedOutcome.FakeOut); ReturnDormant(); FakeOut = false;
    }
    void ReturnDormant()
    {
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
    void AnimateEmergence(float t)
    {
        float slide = Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / .28f));
        float rise = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.25f, 1, t));
        visualRoot.position = t < .28f ? Vector3.Lerp(hiddenPosition.position, emergingPosition.position, slide) : Vector3.Lerp(emergingPosition.position, exposedPosition.position, rise);
        visualRoot.rotation = Quaternion.Slerp(emergingPosition.rotation, exposedPosition.rotation, rise);
        SetVisible(t > .03f, t >= .36f, t >= .58f, t >= .58f);
    }
    void AnimateRetreat(float t)
    {
        float shrink = Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / .55f));
        visualRoot.position = t < .55f ? Vector3.Lerp(retreatStart, emergingPosition.position, shrink) : Vector3.Lerp(emergingPosition.position, hiddenPosition.position, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.55f, 1, t)));
        visualRoot.rotation = Quaternion.Slerp(retreatRotation, emergingPosition.rotation, t);
        SetVisible(t < 1, t < .55f, t < .5f, t < .5f);
    }
    void HideVisual()
    {
        SetVisible(false, false, false, false);
        if (visualRoot != null && hiddenPosition != null) visualRoot.SetPositionAndRotation(hiddenPosition.position, hiddenPosition.rotation);
    }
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
            if (CurrentConfig == null || !NightActive) return "";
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







