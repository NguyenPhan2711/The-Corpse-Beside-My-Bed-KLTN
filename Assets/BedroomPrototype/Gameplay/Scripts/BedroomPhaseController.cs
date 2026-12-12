using System.Collections;
using System;
using System.Collections.Generic;
using UnityEngine;

public enum NightPlayerState { InBed, GettingOutOfBed, OutOfBed, ReturningToBed }
public enum BedroomPhase { MorningExploration, MorningDesk, NightGameplay, NightWon, NightLost, NightIntroduction, MorningOpening, MorningPry }
public enum LoseCause { Door, Window, UnderBed, Corpse, Other }

public sealed class BedroomPhaseController : MonoBehaviour
{
    public BedroomPlayerController movement;
    public CharacterController capsule;
    public Camera view;
    public PlayerInteractor interactor;
    public MorningTaskManager tasks;
    public PrototypeNightManager night;
    public TimeOfDayLightingController timeOfDayLighting;
    public RoomLightSwitch ceilingSwitch;
    public WindowNightExcursion nightExcursion;
    public Collider nightBedInteractionVolume;
    public NightPlayerState PlayerState { get; private set; } = NightPlayerState.InBed;
    public bool NightStanding => PlayerState == NightPlayerState.OutOfBed;
    // Up or getting up: a door or under-bed monster that appears now catches the player at once (ReturningToBed counts as in bed).
    public bool PlayerUpAtNight => PlayerState == NightPlayerState.OutOfBed || PlayerState == NightPlayerState.GettingOutOfBed;
    bool frozenForAttack;
    // A monster caught the player standing: no more walking or looking while its attack plays (also if they were still getting up).
    public void FreezeForAttack() { frozenForAttack = true; SuspendMovement(); }
    // Standing and caught: the head is whipped round toward the monster (the standing camera has no anchor to pose it).
    public void TurnCameraToward(Vector3 point, float seconds) { if (NightStanding) StartCoroutine(TurnCamera(point, seconds)); }
    // Standing, frozen for an attack: the camera turns to target over turnSeconds, then follows it (slerp 1 - exp(-rate dt)).
    // Runs in LateUpdate, after the animation, so a moving bone stays on screen.
    public void TrackCamera(Transform target, float turnSeconds, float followRate)
    {
        if (!NightStanding || !target) return;
        cameraTrack = target; trackStarted = Time.time; trackTurnSeconds = Mathf.Max(.01f, turnSeconds); trackRate = followRate; trackFrom = view.transform.rotation;
        trackLast = target.position; trackVelocity = Vector3.zero;
    }
    public bool TrackingCamera => cameraTrack;
    Transform cameraTrack; float trackStarted, trackTurnSeconds, trackRate; Quaternion trackFrom; Vector3 trackLast, trackVelocity;
    void TrackStep()
    {
        if (!cameraTrack) return;
        if (!NightStanding || State != BedroomPhase.NightGameplay) { cameraTrack = null; return; }
        // Aimed 1/rate s ahead of the target's motion: the smoothing's lag is cancelled, so a fast leap stays on screen.
        if (Time.deltaTime > 0) trackVelocity = Vector3.Lerp(trackVelocity, (cameraTrack.position - trackLast) / Time.deltaTime, .5f); trackLast = cameraTrack.position;
        var aim = cameraTrack.position + (trackRate > 0 ? trackVelocity / trackRate : Vector3.zero);
        var to = Quaternion.LookRotation(aim - view.transform.position, Vector3.up); float t = Time.time - trackStarted;
        view.transform.rotation = t < trackTurnSeconds ? Quaternion.Slerp(trackFrom, to, Mathf.SmoothStep(0, 1, t / trackTurnSeconds)) : Quaternion.Slerp(view.transform.rotation, to, 1 - Mathf.Exp(-trackRate * Time.deltaTime));
    }
    IEnumerator TurnCamera(Vector3 point, float seconds)
    {
        var from = view.transform.rotation; var to = Quaternion.LookRotation(point - view.transform.position, Vector3.up); float t = 0;
        while (t < seconds && NightStanding && State == BedroomPhase.NightGameplay) { t += Time.deltaTime; view.transform.rotation = Quaternion.Slerp(from, to, Mathf.SmoothStep(0, 1, t / seconds)); yield return null; }
    }
    public event Action<NightPlayerState> NightPlayerStateChanged;
    public bool IsNightPhase => State == BedroomPhase.NightGameplay || State == BedroomPhase.NightIntroduction;
    public NightIntroductionController introductions; public CorpseEncounterController corpse;
    Transform narrativeFocus; float narrativeFocusBlend; public float narrativeFocusLift=.18f;
    public bool CanUseNightActions => State == BedroomPhase.NightGameplay && PlayerState == NightPlayerState.InBed && !IsTransitioning && night.Running && !ui.ModalOpen && !ui.GameplayInputSuppressed;
    public bool CanUseNightDefenses => (!corpse || !corpse.BlocksOtherDefenses) && State == BedroomPhase.NightGameplay && PlayerState == NightPlayerState.InBed && !IsTransitioning && night.Running && !ui.ModalOpen && !ui.GameplayInputSuppressed;
    void SetPlayerState(NightPlayerState value) { if (PlayerState == value) return; PlayerState = value; if (nightBedInteractionVolume) nightBedInteractionVolume.enabled = value == NightPlayerState.OutOfBed && State == BedroomPhase.NightGameplay; NightPlayerStateChanged?.Invoke(value); }
    Coroutine nightTravel;
    public bool CanStartNight => tasks.BedUnlocked && ceilingSwitch != null && !ceilingSwitch.IsOn;
    public BedroomGameUI ui;
    public Transform morningCameraAnchor, nightCameraAnchor, morningBodyAnchor, nightBodyAnchor, sleepingSpot;
    public Transform bodyModel;
    public Animator bodyAnimator;
    public RuntimeAnimatorController seatedController, lyingController;
    public Collider chairSeat, protagonistPillow;
    [Tooltip("Height of the body model's Hips bone above the chair seat when sitting. Depends on where the model's rig puts the hips.")]
    public float seatedHipsAboveSeat = .10f;
    [Header("Laptop")]
    [Tooltip("Camera pose that frames the laptop screen while the laptop is open.")] public Transform laptopFrameAnchor;
    [Min(.01f)] public float laptopFrameSeconds = .35f;
    float laptopFrameBlend;
    public Renderer windowPane;
    [Min(.05f)] public float cameraTransitionSeconds = .65f;
    public float deskYawLimit = 65, deskPitchLimit = 40, nightYawLimit = 165, nightPitchLimit = 65;
    [Header("Morning opening")]
    public MorningOpeningController opening;
    public EndingController ending;
    [Tooltip("Day 2 morning activity.")] public TornDrawingPuzzle tornDrawing;
    [Tooltip("Day 3 morning activity.")] public FacePryActivity facePry;
    [Tooltip("Head on the pillow, looking along the bed.")] public Transform openingCameraAnchor;
    [Tooltip("Mouse-look limits around the opening anchor, in degrees. Right turns toward the corpse.")] [Range(0, 180)] public float openingLookLeft = 15, openingLookRight = 95, openingLookUp = 25, openingLookDown = 30;
    BedroomPhase state = BedroomPhase.MorningExploration;
    public event Action<BedroomPhase> PhaseChanged;
    public BedroomPhase State { get => state; private set { if (state == value) return; state = value; PhaseChanged?.Invoke(value); } }
    [Header("Jumpscare")]
    [Min(0)] public float jumpscareShakeSeconds = .4f;
    [Tooltip("Camera shake strength at the start of the shake (metres / degrees); it fades out over the shake.")] public float jumpscareShakeDistance = .05f, jumpscareShakeDegrees = 3.5f;
    public LoseCause LastLoseCause { get; private set; } = LoseCause.Other;
    public bool EndingActive { get; private set; }
    // A monster's attack, the black hold after it, or the night result screens: no pause menu then.
    public bool JumpscareActive => State == BedroomPhase.NightLost || (corpse && corpse.State == CorpseEncounterState.Surrender) || (corpse && corpse.director && ((corpse.director.door && corpse.director.door.State == DoorMonsterState.Attack) || (corpse.director.window && corpse.director.window.State == WindowMonsterState.Attack) || (corpse.director.underBed && corpse.director.underBed.State == UnderBedState.Attack)));
    float shakeRemaining; Vector3 shakeOffset; Quaternion shakeTilt = Quaternion.identity; Vector3 shakenPosition; Quaternion shakenRotation; AudioSource stingSource;
    readonly HashSet<object> observationLocks = new HashSet<object>();
    public bool IsObservationLocked => observationLocks.Count > 0;
    public void SetObservationLock(object owner, bool locked) { if (locked) observationLocks.Add(owner); else observationLocks.Remove(owner); }
    public bool IsTransitioning { get; private set; }
    Vector3 standingPosition, cameraLocalPosition, modelLocalPosition;
    Quaternion standingRotation, cameraLocalRotation, modelLocalRotation;
    RuntimeAnimatorController developmentController;
    float yaw, pitch;
    void Start()
    {
        cameraLocalPosition = view.transform.localPosition; cameraLocalRotation = view.transform.localRotation;
        modelLocalPosition = bodyModel.localPosition; modelLocalRotation = bodyModel.localRotation;
        developmentController = bodyAnimator.runtimeAnimatorController;
        standingPosition = movement.transform.position; standingRotation = movement.transform.rotation;
        night.Won += OnNightWon;
        if (ChapterSelect.TryTake(out var chapter)) StartCoroutine(StartChapterNextFrame(chapter));
    }
    // After every Start has run (the opening stays off while a chapter is pending; the glass sets itself up on frame 2).
    IEnumerator StartChapterNextFrame(ChapterSelect.Chapter chapter) { for (int i = 0; i < 3; i++) yield return null; StartChapter(chapter.day, chapter.night); }
    // Main menu > Chapters: a morning, or a night right after its introduction, with the world as the earlier days leave it
    // (the days before played as skipped; glass stage and corpse from the day, as the jumps below set them).
    public void StartChapter(int day, bool atNight)
    {
        day = Mathf.Clamp(day, 1, 3); tasks.CompleteDaysAsSkipped(atNight ? day : day - 1);
        Debug.Log("[Chapters] " + (atNight ? "Night " : "Day ") + day);
        if (atNight) { BeginIntroductionAt(day); introductions.SkipToGameplay(); return; }
        BeginMorningAt(day);
        if (opening && opening.PlaysOn(day)) opening.TryBegin(day);
    }
    void OnDestroy() { if (night != null) night.Won -= OnNightWon; }
    void Update()
    {if(GamePause.IsPaused)return;
        if (IsTransitioning || State == BedroomPhase.MorningExploration || NightStanding) return;
        if (State == BedroomPhase.MorningOpening) { UpdateOpeningLook(); return; }
        if (State == BedroomPhase.MorningDesk && interactor.CancelPressed)
        {
            if (ui.ModalOpen) ui.CloseModal(); else StandUp();
            return;
        }
        if ((ui.ModalOpen && !ui.DialogueAllowsLook) || (State != BedroomPhase.MorningDesk && State != BedroomPhase.NightGameplay && State != BedroomPhase.NightIntroduction)) return;
        if (IsNightPhase && IsObservationLocked) return;
        if (interactor.ClickPressed) CaptureCursor();
        if (Cursor.lockState != CursorLockMode.Locked) return;
        var look = interactor.Look * movement.mouseSensitivity * (State == BedroomPhase.NightGameplay && corpse ? corpse.LookScale : 1); // heavier while the corpse pulls (T20)
        yaw = Mathf.Clamp(yaw + look.x, -(State == BedroomPhase.MorningDesk ? deskYawLimit : nightYawLimit), State == BedroomPhase.MorningDesk ? deskYawLimit : nightYawLimit);
        pitch = Mathf.Clamp(pitch - look.y, -(State == BedroomPhase.MorningDesk ? deskPitchLimit : nightPitchLimit), State == BedroomPhase.MorningDesk ? deskPitchLimit : nightPitchLimit);
    }
    void LateUpdate()
    {
        // Undo last frame's shake if nothing has moved the camera since, then pose it, then add this frame's shake.
        if (view.transform.position == shakenPosition && view.transform.rotation == shakenRotation) view.transform.SetPositionAndRotation(view.transform.position - shakeOffset, view.transform.rotation * Quaternion.Inverse(shakeTilt));
        shakeOffset = Vector3.zero; shakeTilt = Quaternion.identity;
        TrackStep(); PoseCamera();
        if (shakeRemaining > 0)
        {
            shakeRemaining -= Time.deltaTime; float k = Mathf.Clamp01(shakeRemaining / Mathf.Max(.01f, jumpscareShakeSeconds));
            k *= shakeScale;
            shakeOffset = UnityEngine.Random.insideUnitSphere * jumpscareShakeDistance * k;
            shakeTilt = Quaternion.Euler(UnityEngine.Random.Range(-1f, 1f) * jumpscareShakeDegrees * k, UnityEngine.Random.Range(-1f, 1f) * jumpscareShakeDegrees * k, UnityEngine.Random.Range(-1f, 1f) * jumpscareShakeDegrees * k);
            view.transform.SetPositionAndRotation(view.transform.position + shakeOffset, view.transform.rotation * shakeTilt);
        }
        shakenPosition = view.transform.position; shakenRotation = view.transform.rotation;
    }
    // Loud 2D sting plus a short strong camera shake when a monster's attack starts.
    public void PlayJumpscare(AudioClip sting, bool shake = true)
    {
        if (sting)
        {
            if (!stingSource) { stingSource = GameAudio.NewSource(gameObject); stingSource.priority = 0; }
            stingSource.PlayOneShot(sting);
        }
        if (shake) ShakeCamera(1);
    }
    // The jumpscare shake at a scale (1 = full).
    public void ShakeCamera(float scale) { shakeRemaining = jumpscareShakeSeconds; shakeScale = Mathf.Max(0, scale); }
    float shakeScale = 1;
    // Hand-over after Night 3 (NightScreens calls it on the "6:00" screen).
    public void StartEnding()
    {
        if (EndingActive) return; EndingActive = true;
        if (ending) ending.Begin(ui.nightScreens && ui.nightScreens.IsShowing); else Debug.LogWarning("[Ending] No EndingController assigned.");
    }
    // Day 3: sitting on the bed, the camera moves to a fixed close-up over the corpse's face (no walking; the cursor is free).
    // fov > 0: the close-up's field of view (set while the screen is black, put back the same way).
    public bool BeginPry(Transform closeUp, float fov = 0)
    {
        if (State != BedroomPhase.MorningExploration || IsTransitioning || ui.ModalOpen) return false;
        CacheStanding(); pryFovWas = view.fieldOfView; StartCoroutine(PryRoutine(closeUp, fov)); return true;
    }
    float pryFovWas;
    // A short fade to the head of the bed (standing behind the headboard, looking down at the face) and back.
    IEnumerator PryRoutine(Transform closeUp, float fov)
    {
        IsTransitioning = true; SuspendMovement();
        yield return Fade(0, 1);
        SetBodyVisible(false); view.transform.SetPositionAndRotation(closeUp.position, closeUp.rotation); if (fov > 0) view.fieldOfView = fov;
        yield return Fade(1, 0);
        State = BedroomPhase.MorningPry; IsTransitioning = false; ReleaseCursor();
    }
    public void EndPry() { if (State == BedroomPhase.MorningPry && !IsTransitioning) StartCoroutine(EndPryRoutine()); }
    IEnumerator EndPryRoutine()
    {
        IsTransitioning = true;
        yield return Fade(0, 1);
        view.fieldOfView = pryFovWas; RestoreStanding(); SetBodyVisible(true); State = BedroomPhase.MorningExploration;
        yield return Fade(1, 0);
        IsTransitioning = false;
    }
    // The player's own body would stand between the camera and the bed during the close-up.
    void SetBodyVisible(bool visible) { foreach (var r in bodyModel.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = !visible; }
    // Developer shortcut: a fresh morning of this day, standing next to the bed.
    public void DebugBeginMorning(int day) { if (Application.isEditor || Debug.isDebugBuild) BeginMorningAt(day); }
    // A fresh morning of this day, standing next to the bed (developer jump and Chapters).
    public void BeginMorningAt(int day)
    {
        if (State == BedroomPhase.MorningPry && pryFovWas > 0) view.fieldOfView = pryFovWas; // left mid-pry: the close-up lens goes back
        CancelEnding(); if (opening) opening.Cancel(); if (introductions) introductions.CancelIntroduction(); StopAllCoroutines(); nightTravel = null; IsTransitioning = false; shakeRemaining = 0;
        night.StopNight(); ui.CancelDialogue(); if (ui.LaptopOpen) ui.laptop.Close(); ui.DismissResult(); ClearHeldDefenses(); SetPlayerState(NightPlayerState.InBed);
        tasks.ResetDay(day); tasks.SetDay(day); timeOfDayLighting.RestartDay(); SetBodyVisible(true);
        RestoreStandingAt(opening.standPoint.position, opening.standPoint.rotation); standingPosition = opening.standPoint.position; standingRotation = opening.standPoint.rotation;
        State = BedroomPhase.MorningExploration; ui.SetFade(0);
        if (corpse) corpse.reveal.ResetForNight(day); // after leaving the night: a restarted Day 3 has its face glass back
    }
    // Developer Skip night (F7, F6 panel): ends the night as a win, exactly as if the clock reached 6 AM (monsters stop and
    // hide, "night survived" shows, the next morning follows the normal path). From the introduction it skips that first.
    public bool DebugSkipNight()
    {
        if (!DevMode.Enabled) return false;
        if (State == BedroomPhase.NightIntroduction && !IsTransitioning) { if (introductions) introductions.DebugSkipToGameplay(); else BeginNightGameplay(); }
        if (State != BedroomPhase.NightGameplay || !night.Running) return false;
        night.CompleteNow(); return true;
    }
    void CancelEnding() { if (ending) ending.Cancel(); EndingActive = false; }
    // Developer shortcut: straight to the ending from anywhere, as if Night 3 had just been survived.
    public void DebugJumpToEnding()
    {
        if (!(Application.isEditor || Debug.isDebugBuild)) return;
        CancelEnding(); if (opening) opening.Cancel(); if (introductions) introductions.CancelIntroduction(); StopAllCoroutines(); nightTravel = null; IsTransitioning = false; shakeRemaining = 0;
        night.StopNight(); ui.CancelDialogue(); if (ui.LaptopOpen) ui.laptop.Close(); ui.DismissResult(); ui.SetFade(1);
        SuspendMovement(); tasks.DebugSetDay(3); SetPlayerState(NightPlayerState.InBed); State = BedroomPhase.NightWon; ClearHeldDefenses();
        StartEnding();
    }
    void PoseCamera()
    {
        if (State == BedroomPhase.MorningOpening && !IsTransitioning) { ApplyOpeningCamera(); return; }
        if (IsTransitioning || NightStanding || (State != BedroomPhase.MorningDesk && State != BedroomPhase.NightGameplay && State != BedroomPhase.NightIntroduction)) return;
        var anchor = State == BedroomPhase.MorningDesk ? morningCameraAnchor : nightCameraAnchor;
        Vector3 position = anchor.position; Quaternion rotation = anchor.rotation * Quaternion.Euler(pitch, yaw, 0);
        // Ease the same camera in front of the laptop screen while it is open, and back out when it closes.
        if (State == BedroomPhase.MorningDesk && laptopFrameAnchor)
        {
            laptopFrameBlend = Mathf.MoveTowards(laptopFrameBlend, ui.LaptopFramed ? 1 : 0, GamePause.UnscaledDeltaTime / laptopFrameSeconds);
            float k = Mathf.SmoothStep(0, 1, laptopFrameBlend);
            position = Vector3.Lerp(position, laptopFrameAnchor.position, k); rotation = Quaternion.Slerp(rotation, laptopFrameAnchor.rotation, k);
        }
        else laptopFrameBlend = 0;
        view.transform.SetPositionAndRotation(position, rotation);
        if (State == BedroomPhase.NightIntroduction && narrativeFocus) { view.transform.position += Vector3.up*(narrativeFocusLift*narrativeFocusBlend); view.transform.rotation = Quaternion.Slerp(view.transform.rotation, Quaternion.LookRotation(narrativeFocus.position-view.transform.position, Vector3.up), narrativeFocusBlend); }
        if (State == BedroomPhase.NightGameplay && corpse) corpse.ApplyCameraEffect(view.transform);
    }
    public void CaptureCursor() { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
    public void ReleaseCursor() { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
    public bool SitAtDesk()
    {
        if (State != BedroomPhase.MorningExploration || IsTransitioning || ui.ModalOpen) return false;
        CacheStanding(); StartCoroutine(SitRoutine()); return true;
    }
    void CacheStanding()
    {
        standingPosition = movement.transform.position; standingRotation = movement.transform.rotation;
        cameraLocalPosition = view.transform.localPosition; cameraLocalRotation = view.transform.localRotation;
    }
    void SuspendMovement() { movement.enabled = false; capsule.enabled = false; }
    void SetBody(bool lying)
    {
        movement.transform.SetPositionAndRotation(lying ? sleepingSpot.position : morningBodyAnchor.position, Quaternion.identity);
        bodyAnimator.runtimeAnimatorController = lying ? lyingController : seatedController;
        bodyModel.localPosition = modelLocalPosition;
        bodyModel.localRotation = lying ? Quaternion.Euler(90, 0, 0) * Quaternion.Euler(0, 180, 0) : Quaternion.identity;
        bodyAnimator.applyRootMotion = false; bodyAnimator.Rebind(); bodyAnimator.Update(0);
        if (!lying)
        {
            var hips = bodyAnimator.GetBoneTransform(HumanBodyBones.Hips);
            bodyModel.position += new Vector3(morningBodyAnchor.position.x - hips.position.x, chairSeat.bounds.max.y + seatedHipsAboveSeat - hips.position.y, morningBodyAnchor.position.z - hips.position.z);
        }
        else
        {
            // Measure every skinned mesh (body, hair...) so the whole figure is centred, not just the first renderer.
            var min = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue); var max = -min; var mesh = new Mesh();
            foreach (var r in bodyAnimator.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                r.BakeMesh(mesh);
                foreach (var v in mesh.vertices) { var p = r.transform.TransformPoint(v); min = Vector3.Min(min, p); max = Vector3.Max(max, p); }
            }
            Destroy(mesh); var center = (min + max) * .5f;
            bodyModel.position += new Vector3(nightBodyAnchor.position.x - center.x, protagonistPillow.bounds.max.y + .01f - min.y, nightBodyAnchor.position.z - center.z);
        }
    }
    IEnumerator SitRoutine()
    {
        IsTransitioning = true; var startP = view.transform.position; var startR = view.transform.rotation;
        SuspendMovement(); SetBody(false); view.transform.SetPositionAndRotation(startP, startR);
        yield return MoveCamera(morningCameraAnchor.position, morningCameraAnchor.rotation);
        yaw = pitch = 0; State = BedroomPhase.MorningDesk; IsTransitioning = false; CaptureCursor();
    }
    public bool StandUp()
    {
        if (State != BedroomPhase.MorningDesk || IsTransitioning || ui.ModalOpen) return false;
        StartCoroutine(StandRoutine()); return true;
    }
    IEnumerator StandRoutine()
    {
        IsTransitioning = true;
        yield return MoveCamera(standingPosition + standingRotation * cameraLocalPosition, standingRotation * cameraLocalRotation);
        RestoreStanding(); State = BedroomPhase.MorningExploration; IsTransitioning = false;
    }
    void RestoreStanding() => RestoreStandingAt(standingPosition, standingRotation);
    void RestoreStandingAt(Vector3 destination, Quaternion rotation, bool enableMovement = true)
    {
        movement.transform.SetPositionAndRotation(destination, rotation);
        bodyModel.localPosition = modelLocalPosition; bodyModel.localRotation = modelLocalRotation;
        bodyAnimator.runtimeAnimatorController = developmentController; bodyAnimator.Rebind(); bodyAnimator.Update(0);
        view.transform.localPosition = cameraLocalPosition; view.transform.localRotation = cameraLocalRotation;
        movement.ResetViewPitch(); Physics.SyncTransforms(); capsule.enabled = enableMovement; movement.enabled = enableMovement; if (enableMovement) CaptureCursor();
    }
    IEnumerator MoveCamera(Vector3 destination, Quaternion rotation)
    {
        var p = view.transform.position; var q = view.transform.rotation; float time = 0;
        while (time < cameraTransitionSeconds) { time += GamePause.UnscaledDeltaTime; float t = Mathf.SmoothStep(0, 1, Mathf.Clamp01(time / cameraTransitionSeconds)); view.transform.SetPositionAndRotation(Vector3.Lerp(p, destination, t), Quaternion.Slerp(q, rotation, t)); yield return null; }
        view.transform.SetPositionAndRotation(destination, rotation);
    }
    public bool GoToBed()
    {
        if (State != BedroomPhase.MorningExploration || IsTransitioning || !CanStartNight || ui.ModalOpen) return false;
        CacheStanding(); StartCoroutine(BedRoutine()); return true;
    }
    IEnumerator BedRoutine()
    {
        IsTransitioning = true;
        SuspendMovement();
        yield return Fade(0, 1);
        SetBody(true);
        yield return MoveCamera(nightCameraAnchor.position, nightCameraAnchor.rotation);
        timeOfDayLighting.EnterNight(); yaw = pitch = 0;
        night.PrepareNight(); State = BedroomPhase.NightIntroduction; yield return Fade(1, 0); IsTransitioning = false; ClearHeldDefenses(); if(introductions)introductions.BeginIntroduction();else BeginNightGameplay(); CaptureCursor();
    }
    IEnumerator Fade(float from, float to)
    {
        float t = 0; while (t < .4f) { t += GamePause.UnscaledDeltaTime; ui.SetFade(Mathf.Lerp(from, to, t / .4f)); yield return null; } ui.SetFade(to);
    }
    void OnNightWon() { shakeRemaining = 0; ResetNightPosture(); State = BedroomPhase.NightWon; ui.ShowNightSurvived(tasks.CurrentDay, tasks.CurrentDay >= Mathf.Min(3, tasks.content.days.Length)); }
    public void LoseNight() => LoseNight(LoseCause.Other);
    // Called when a monster's attack has played out. The screen cuts to black at once (the corpse has already faded
    // there), holds in silence, then shows the game over screen for this cause.
    public void LoseNight(LoseCause cause)
    {
        if (State != BedroomPhase.NightGameplay || (IsTransitioning && nightTravel == null)) return; // caught while getting up: ResetNightPosture stops the walk
        LastLoseCause = cause; shakeRemaining = 0;
        ui.ShowGameOver(cause);
        ResetNightPosture(); night.StopNight(); ui.SetFade(0); State = BedroomPhase.NightLost;
    }
    public bool LeaveBedAtNight(Transform exit)
    {
        if (State != BedroomPhase.NightGameplay || IsTransitioning || PlayerState != NightPlayerState.InBed || !night.Running) return false;
        nightTravel = StartCoroutine(NightTravelRoutine(exit, false)); return true;
    }
    public bool ReturnToNightBed()
    {
        if (State != BedroomPhase.NightGameplay || IsTransitioning || PlayerState != NightPlayerState.OutOfBed || !night.Running) return false;
        nightTravel = StartCoroutine(NightTravelRoutine(null, true)); return true;
    }
    IEnumerator NightTravelRoutine(Transform exit, bool returning)
    {
        IsTransitioning = true; SetPlayerState(returning ? NightPlayerState.ReturningToBed : NightPlayerState.GettingOutOfBed); SuspendMovement(); yield return Fade(0, 1);
        if (returning) { SetBody(true); view.transform.SetPositionAndRotation(nightCameraAnchor.position, nightCameraAnchor.rotation); yaw = pitch = 0; }
        else { RestoreStandingAt(exit.position, exit.rotation, false); }
        yield return Fade(1, 0); IsTransitioning = false; nightTravel = null;
        if (!returning && !frozenForAttack) { Physics.SyncTransforms(); capsule.enabled = true; movement.enabled = true; }
        SetPlayerState(returning ? NightPlayerState.InBed : NightPlayerState.OutOfBed); CaptureCursor();
    }
    void ResetNightPosture()
    {
        frozenForAttack = false; cameraTrack = null;
        if (PlayerState == NightPlayerState.InBed && nightTravel == null) return;
        if (nightTravel != null) StopCoroutine(nightTravel);
        nightTravel = null; SetPlayerState(NightPlayerState.InBed); IsTransitioning = false; ui.SetFade(0);
        SuspendMovement(); SetBody(true); view.transform.SetPositionAndRotation(nightCameraAnchor.position, nightCameraAnchor.rotation); yaw = pitch = 0;
    }
    public void RetryNight()
    {
        if (State != BedroomPhase.NightLost) return;
        ui.DismissResult(); ui.SetFade(0); night.PrepareNight(); State = BedroomPhase.NightIntroduction; ClearHeldDefenses(); if(introductions)introductions.BeginIntroduction(true);else BeginNightGameplay(); CaptureCursor();
    }
    public void NextMorning()
    {
        if (State != BedroomPhase.NightWon || tasks.CurrentDay >= Mathf.Min(3, tasks.content.days.Length) || IsTransitioning) return;
        StartCoroutine(MorningRoutine());
    }
    IEnumerator MorningRoutine()
    {
        IsTransitioning = true; yield return Fade(0, 1); ui.DismissResult(); tasks.BeginNextDay();
        if (opening && opening.PlaysOn(tasks.CurrentDay)) { IsTransitioning = false; opening.TryBegin(tasks.CurrentDay); yield break; }
        RestoreStanding();
        State = BedroomPhase.MorningExploration; yield return Fade(1, 0); IsTransitioning = false;
    }
    public void SetNarrativeFocus(Transform target,float blend){narrativeFocus=target;narrativeFocusBlend=Mathf.Clamp01(blend);}
    public void ClearHeldDefenses(){movement.GetComponent<BlanketController>()?.ClearHeldInput();movement.GetComponent<HoldBreathController>()?.ClearHeldInput();movement.GetComponent<NightFlashlightController>()?.ClearHeldInput();}
    public void BeginNightGameplay(){if(State!=BedroomPhase.NightIntroduction||IsTransitioning)return;State=BedroomPhase.NightGameplay;ClearHeldDefenses();night.BeginNight();CaptureCursor();}
    public void DebugBeginIntroduction(int day){if(Application.isEditor||Debug.isDebugBuild)BeginIntroductionAt(day);}
    // That night's introduction, lying in bed (developer jump and Chapters).
    public void BeginIntroductionAt(int day)
    {
        CancelEnding();if(opening)opening.Cancel();if(introductions)introductions.CancelIntroduction();StopAllCoroutines();nightTravel=null;IsTransitioning=false;night.StopNight();ui.CancelDialogue();ui.DismissResult();State=BedroomPhase.MorningExploration;tasks.SetDay(day);SuspendMovement();SetBody(true);view.transform.SetPositionAndRotation(nightCameraAnchor.position,nightCameraAnchor.rotation);yaw=pitch=0;SetPlayerState(NightPlayerState.InBed);if(ceilingSwitch)ceilingSwitch.SetLight(false);timeOfDayLighting.EnterNight(true);night.PrepareNight();State=BedroomPhase.NightIntroduction;ClearHeldDefenses();ui.SetFade(0);introductions.BeginIntroduction();CaptureCursor();
    }
    // Morning opening: head on the pillow; the player only turns their head (no camera moves of its own).
    public void BeginOpening()
    {
        IsTransitioning = false; SuspendMovement(); SetBody(true); yaw = pitch = 0;
        State = BedroomPhase.MorningOpening; view.transform.SetPositionAndRotation(openingCameraAnchor.position, openingCameraAnchor.rotation); CaptureCursor();
    }
    // Turns the head toward a point while sitting at the desk (within the look limits).
    public void AimDeskCamera(Vector3 point)
    {
        if (State != BedroomPhase.MorningDesk) return; var local = morningCameraAnchor.InverseTransformPoint(point);
        yaw = Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, -deskYawLimit, deskYawLimit); pitch = Mathf.Clamp(-Mathf.Atan2(local.y, new Vector2(local.x, local.z).magnitude) * Mathf.Rad2Deg, -deskPitchLimit, deskPitchLimit);
    }
    // Turns the head on the pillow toward a point (within the look limits). The ending starts this way.
    public void AimOpeningCamera(Vector3 point)
    {
        var rest = openingCameraAnchor.forward; var to = point - openingCameraAnchor.position;
        yaw = Mathf.Clamp(Mathf.DeltaAngle(Mathf.Atan2(rest.x, rest.z) * Mathf.Rad2Deg, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg), -openingLookLeft, openingLookRight);
        pitch = Mathf.Clamp(Mathf.Asin(rest.normalized.y) * Mathf.Rad2Deg - Mathf.Asin(to.normalized.y) * Mathf.Rad2Deg, -openingLookUp, openingLookDown);
    }
    void UpdateOpeningLook()
    {
        bool inEnding = EndingActive && ending;
        if ((ui.ModalOpen && !ui.DialogueAllowsLook) || !(inEnding ? ending.LookEnabled : opening && opening.LookEnabled)) return;
        if (interactor.ClickPressed) CaptureCursor();
        if (Cursor.lockState != CursorLockMode.Locked) return;
        var look = interactor.Look * movement.mouseSensitivity;
        yaw = Mathf.Clamp(yaw + look.x, -openingLookLeft, openingLookRight);
        pitch = Mathf.Clamp(pitch - look.y, -(inEnding ? ending.lookUp : openingLookUp), openingLookDown);
    }
    void ApplyOpeningCamera()
    {
        // Turning around the world vertical keeps the bed level on screen while the head turns.
        view.transform.SetPositionAndRotation(openingCameraAnchor.position, Quaternion.AngleAxis(yaw, Vector3.up) * openingCameraAnchor.rotation * Quaternion.Euler(pitch, 0, 0));
    }
    public bool FinishOpeningGetUp(Transform stand)
    {
        if (State != BedroomPhase.MorningOpening || IsTransitioning || ui.ModalOpen) return false;
        StartCoroutine(OpeningGetUpRoutine(stand)); return true;
    }
    IEnumerator OpeningGetUpRoutine(Transform stand)
    {
        IsTransitioning = true; yield return Fade(0, 1);
        RestoreStandingAt(stand.position, stand.rotation, false);
        standingPosition = stand.position; standingRotation = stand.rotation; State = BedroomPhase.MorningExploration;
        yield return Fade(1, 0); Physics.SyncTransforms(); capsule.enabled = true; movement.enabled = true; IsTransitioning = false; CaptureCursor();
    }
    public void DebugEndOpening(Transform stand)
    {
        if(!(Application.isEditor||Debug.isDebugBuild))return;
        EndOpening(stand);
    }
    // Ends the opening at once (skip): standing at the stand point, no fade, movement on.
    public void EndOpening(Transform stand)
    {
        StopAllCoroutines(); IsTransitioning = false; ui.SetFade(0);
        if (State == BedroomPhase.MorningOpening) { RestoreStandingAt(stand.position, stand.rotation); standingPosition = stand.position; standingRotation = stand.rotation; State = BedroomPhase.MorningExploration; }
        else if (State == BedroomPhase.MorningExploration) { Physics.SyncTransforms(); capsule.enabled = true; movement.enabled = true; CaptureCursor(); }
    }
}











