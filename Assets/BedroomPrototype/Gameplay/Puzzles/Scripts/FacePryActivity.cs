using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Day 3 morning: after The Truth's talks the player takes the metal ruler from the desk, presses E at the corpse and stands
// at the head of the bed (a short fade), looking down at the face, to take the twelve glass pieces off it. With the cursor
// visible: hover a piece (it lights up), hold the left mouse button on it and drag it (any direction). The piece
// lifts, tilts and shakes with the drag, the ruler's tip wedges under it and the creaks get louder; at about 120 px (at 1080p) it pops
// off. Letting go early, it settles back half way (keeps 50 % of its progress). Any order. The heartbeat rises with each piece.
// Idle for a moment, the piece nearest the cursor pulses (a guide that works with Hints off); a popped piece kicks the view.
// After the first piece the corpse stirs now and then: he breathes in and the glass trembles (the warning), then he breathes
// out and the face shakes (the stir). A piece held during the stir snaps back to nothing with a crack. Stirs come more often
// as more of the face is bare. There is no fail state. The last piece leaves the bare face, the thoughts, and The Truth's last line.
// Text comes from the Morning and GameUI tables; objectives and the help line follow the Hints setting.
public sealed class FacePryActivity : MonoBehaviour
{
    public enum Step { Waiting, Intro, FindTool, HaveTool, Prying, Reveal, Done }
    public BedroomPhaseController phases;
    public CorpseGlassReveal glass;
    [Tooltip("The ruler lying on the desk.")] public GameObject rulerOnDesk;
    [Tooltip("The ruler held during the close-up.")] public Transform rulerInHand;
    [Tooltip("Camera pose standing at the head of the bed, looking down at the corpse's face.")] public Transform closeUp;
    [Tooltip("Field of view of the close-up (0 = unchanged).")] [Range(0, 90)] public float closeUpFov = 28;
    [Tooltip("Tiny5 pixel font (PixelFontBuilder).")] public TMP_FontAsset font;
    public int day = 3; public string objectiveId = "pry";
    [Header("Prying")]
    [Tooltip("Drag away from the face's centre that pops a piece, in pixels at a 1080-pixel-high screen (scaled to the screen height).")] [Min(1)] public float dragPixels = 120;
    [Tooltip("Share of its progress a piece keeps when the mouse is let go early.")] [Range(0, 1)] public float keepOnRelease = .5f;
    [Tooltip("Seconds a let-go piece takes to settle back.")] [Min(.01f)] public float settleSeconds = .25f;
    [Tooltip("At full progress: lift off the face (m), slide outward (m) and tilt (degrees, outer edge up).")] public float lift = .012f, slide = .008f, tilt = 24;
    [Tooltip("Creak ticks per piece, louder as it goes.")] [Min(1)] public int ticks = 4;
    [Tooltip("Look-around range (degrees) while prying; the view follows the cursor near the screen edges.")] [Min(0)] public float lookRange = 7;
    [Tooltip("Multiplies lift, slide and tilt (a stronger, easier to read pull).")] [Min(0)] public float poseScale = 1.6f;
    [Tooltip("How far (m) the dragged piece shakes at full progress.")] [Min(0)] public float dragJitter = .0015f;
    [Tooltip("Seconds without touching a piece before the nearest one pulses.")] [Min(.1f)] public float idleGuideSeconds = 2;
    [Tooltip("The view's kick (degrees) when a piece pops off.")] [Min(0)] public float popKickDegrees = 2.5f;
    [Header("Stirs: the corpse notices")]
    [Tooltip("Off: no stirs (the calm version).")] public bool stirs = true;
    [Tooltip("Seconds between stirs with 1 piece off (x) down to 11 off (y); each gap varies by stirJitter.")] public Vector2 stirInterval = new Vector2(5.5f, 2.6f);
    [Range(0, .9f)] public float stirJitter = .3f;
    [Tooltip("The warning: he breathes in and the glass trembles.")] [Min(.1f)] public float stirWarnSeconds = .75f;
    [Tooltip("The stir: he breathes out and the face shakes; a piece held now snaps back.")] [Min(.1f)] public float stirSeconds = 1.1f;
    [Tooltip("Tremble (m) of every piece at the end of the warning (x) and during the stir (y).")] public Vector2 stirTremble = new Vector2(.0008f, .0028f);
    [Min(0)] public float caughtKickDegrees = 4.5f; [Range(0, 1)] public float stirBreathVolume = .9f;
    public int StirCount { get; private set; }
    public int Caught { get; private set; }
    public bool StirWarning => stirPhase == 1;
    public bool Stirring => stirPhase == 2;
    [Tooltip("Thoughts after these pieces (1-based), Morning table.")] public int[] thoughtAfter = { 1, 4, 8 }; public string[] thoughtKeys = { "d3.pry.first", "d3.pry.quiet", "d3.pry.jaw" };
    [Min(0)] public float holdOnBareFace = 1.5f;
    [Header("Feedback (empty clips are skipped)")]
    public AudioClip heartbeatLoop, glassPopClip; [Range(0, 1)] public float heartbeatVolume = .6f, popVolume = .8f;
    [Tooltip("Looped (with fades) while a piece is being dragged; louder with its progress.")] public AudioClip strainLoop; [Tooltip("The creak/crack ticks while a piece comes loose.")] public AudioClip crackClip; [Tooltip("When the face is bare.")] public AudioClip revealSting;
    [Range(0, 1)] public float strainVolume = .35f, crackVolume = .7f, revealVolume = .8f; [Min(.01f)] public float strainFadeSeconds = .15f;

    public Step CurrentStep { get; private set; }
    public int Removed => 12 - (glass ? glass.PiecesLeft : 12);
    public int Hovered { get; private set; } = -1;
    public int Active { get; private set; } = -1;
    public int Ticks { get; private set; }
    public float Progress(int i) => progress.TryGetValue(i, out var v) ? v : 0;
    public float DragPixels => dragPixels * Mathf.Max(1, Screen.height) / 1080f;
    public bool Today => phases.tasks.CurrentDay == day && !phases.EndingActive;
    // Shown by MorningOpeningController in the usual objective line.
    public string ObjectiveText => !Today || phases.ui.DialogueActive ? null : CurrentStep == Step.FindTool ? GameText.UI("objective.findTool") : CurrentStep == Step.HaveTool || CurrentStep == Step.Prying ? GameText.Format(GameText.GameUI, "objective.removeGlass", Removed) : null;

    readonly Dictionary<int, float> progress = new Dictionary<int, float>();
    Collider[] pieceColliders; Canvas canvas; TMP_Text help; AudioSource heart, sfx, strain; float strainTarget;
    MaterialPropertyBlock block; int highlighted = -1, popIndex = -1, lastTick; bool popping; float lookYaw, lookPitch;
    float idleSince, kick; int guided = -1;
    int stirPhase; float stirTimer = -1, tremble; bool trembled, caughtThoughtSaid; AudioSource breath;
    Vector2 dragFrom, dragDirection; float dragStartProgress; float[] shown; Vector3[] homePosition; Quaternion[] homeRotation; Vector3 faceCentre; bool homesTaken;
    static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

    void Awake()
    {
        pieceColliders = glass.fragments.Select(f => f.GetComponent<Collider>()).ToArray(); block = new MaterialPropertyBlock(); shown = new float[glass.fragments.Length];
        heart = GameAudio.NewSource(gameObject, GameAudio.Channel.Sfx, true); sfx = GameAudio.NewSource(gameObject); strain = GameAudio.NewSource(gameObject, GameAudio.Channel.Sfx, true); breath = GameAudio.NewSource(gameObject);
        BuildHud(); if (rulerInHand) rulerInHand.gameObject.SetActive(false);
    }
    void OnEnable() { phases.tasks.Changed += OnTasksChanged; }
    void OnDisable() { if (phases) phases.tasks.Changed -= OnTasksChanged; }
    void Start() { OnTasksChanged(); }

    // A new Day 3 (or a restarted one) starts over; a finished one stays finished.
    void OnTasksChanged()
    {
        if (!Today) { if (CurrentStep != Step.Waiting && CurrentStep != Step.Done) Reset(); return; }
        if (phases.tasks.IsComplete(objectiveId)) { if (CurrentStep != Step.Done && CurrentStep != Step.Reveal) { CurrentStep = Step.Done; ShowRuler(false, false); } return; }
        if (CurrentStep == Step.Done) Reset();
    }
    void Reset()
    {
        StopAllCoroutines(); CurrentStep = Step.Waiting; progress.Clear(); stirPhase = 0; stirTimer = -1; tremble = 0; caughtThoughtSaid = false; popping = false; popIndex = -1; Active = Hovered = -1; SetHighlight(-1); ShowRuler(true, false);
        if (homesTaken) for (int i = 0; i < shown.Length; i++) { shown[i] = 0; PosePiece(i, 0); }
    }
    void ShowRuler(bool onDesk, bool inHand) { if (rulerOnDesk) rulerOnDesk.SetActive(onDesk && Today); if (rulerInHand) rulerInHand.gameObject.SetActive(inHand); }

    void Update()
    {
        if (GamePause.IsPaused) return;
        if (rulerOnDesk) { bool desk = Today && CurrentStep <= Step.FindTool && !phases.IsNightPhase; if (rulerOnDesk.activeSelf != desk) rulerOnDesk.SetActive(desk); }
        // The Truth's talks are over: the thoughts that lead to the activity.
        if (Today && CurrentStep == Step.Waiting && phases.tasks.IsComplete(phases.tasks.Definition.truthObjectiveId) && !phases.tasks.IsComplete(objectiveId) && !phases.ui.ModalOpen && !phases.IsTransitioning && (phases.State == BedroomPhase.MorningExploration || phases.State == BedroomPhase.MorningDesk))
        { CurrentStep = Step.Intro; StartCoroutine(Say(new[] { "d3.pry.intro0", "d3.pry.intro1" }, () => CurrentStep = Step.FindTool)); }
        bool prying = CurrentStep == Step.Prying && phases.State == BedroomPhase.MorningPry && !phases.IsTransitioning;
        UpdateStir(prying && !phases.ui.DialogueActive && !popping);
        if (prying && !phases.ui.DialogueActive && !popping) Pry(); else { if (Active >= 0) Release(); if (!prying) SetHighlight(-1); Guide(-1); idleSince = Time.unscaledTime - idleGuideSeconds * .5f; }
        UpdatePieces(); UpdateFeedback(prying);
    }

    // ---------------- the ruler, the corpse ----------------
    public bool CanTakeRuler => Today && CurrentStep == Step.FindTool && !phases.ui.ModalOpen && !phases.IsTransitioning;
    public void TakeRuler() { if (!CanTakeRuler) return; ShowRuler(false, false); CurrentStep = Step.HaveTool; StartCoroutine(Say(new[] { "d3.pry.ruler" }, null)); }
    public bool CanSit => Today && CurrentStep == Step.HaveTool && phases.State == BedroomPhase.MorningExploration && !phases.ui.ModalOpen && !phases.IsTransitioning;
    // Fades to the head of the bed (standing, looking down at the face).
    public void Sit() { if (CanSit && phases.BeginPry(closeUp, closeUpFov)) { TakeHomes(); lookYaw = lookPitch = 0; idleSince = Time.unscaledTime - idleGuideSeconds + 1; CurrentStep = Step.Prying; ShowRuler(false, true); } }
    void TakeHomes()
    {
        if (homesTaken) return; int n = glass.fragments.Length; homePosition = new Vector3[n]; homeRotation = new Quaternion[n]; var sum = Vector3.zero;
        for (int i = 0; i < n; i++) { var t = glass.fragments[i].transform; homePosition[i] = t.localPosition; homeRotation[i] = t.localRotation; sum += glass.fragments[i].bounds.center; }
        faceCentre = sum / Mathf.Max(1, n); homesTaken = true;
    }

    // ---------------- prying ----------------
    void Pry()
    {
        var mouse = Mouse.current; if (mouse == null) return;
        var pos = mouse.position.ReadValue(); int under = PieceUnder(pos);
        if (Active < 0 && mouse.leftButton.wasPressedThisFrame && under >= 0)
        { Active = under; dragFrom = pos; dragStartProgress = Progress(under); dragDirection = OutwardScreenDirection(under); lastTick = Mathf.FloorToInt(dragStartProgress * ticks); }
        if (Active >= 0)
        {
            if (!mouse.leftButton.isPressed) Release();
            else
            {
                var drag = pos - dragFrom; float along = drag.magnitude; // any direction pulls it off
                float p = Mathf.Clamp01(dragStartProgress + along / DragPixels); progress[Active] = p; strainTarget = p;
                int tick = Mathf.FloorToInt(p * ticks);
                if (tick > lastTick && p < 1) { Ticks++; if (crackClip) { sfx.pitch = Random.Range(.92f, 1.08f) + p * .15f; sfx.PlayOneShot(crackClip, crackVolume * Mathf.Lerp(.3f, 1, p)); } }
                lastTick = tick;
                if (p >= 1) StartCoroutine(Pop(Active));
            }
        }
        Hovered = Active >= 0 ? Active : under; SetHighlight(Hovered);
        if (Hovered >= 0) idleSince = Time.unscaledTime;
        Guide(Time.unscaledTime - idleSince >= idleGuideSeconds ? NearestPiece(pos) : -1);
    }
    // The piece nearest the cursor that can still be pried (for the idle guide).
    int NearestPiece(Vector2 screen)
    {
        int found = -1; float best = float.MaxValue;
        for (int i = 0; i < pieceColliders.Length; i++) if (i != popIndex && pieceColliders[i] && pieceColliders[i].enabled && glass.fragments[i].enabled) { float d = (PieceScreenPoint(i) - screen).sqrMagnitude; if (d < best) { best = d; found = i; } }
        return found;
    }
    // Pulses a piece's glow (its edge catches the light, on and off) until the player touches one.
    void Guide(int i)
    {
        if (guided >= 0 && guided != i && guided != highlighted && glass.fragments[guided]) glass.fragments[guided].SetPropertyBlock(null);
        guided = i; if (i < 0 || i == highlighted) return;
        float pulse = .5f + .5f * Mathf.Sin(Time.unscaledTime * 5f); var r = glass.fragments[i]; var m = r.sharedMaterial; var glow = m.HasProperty(EmissionId) ? m.GetColor(EmissionId) : Color.black;
        block.Clear(); block.SetColor(EmissionId, glow * (1 + 1.6f * pulse) + new Color(.2f, .2f, .22f) * pulse); r.SetPropertyBlock(block);
    }
    // ---------------- stirs ----------------
    void UpdateStir(bool live)
    {
        float dt = Time.unscaledDeltaTime;
        if (!stirs || !live) { if (stirPhase != 0) { stirPhase = 0; stirTimer = Mathf.Max(stirTimer, 1.5f); } tremble = Mathf.MoveTowards(tremble, 0, dt * .01f); return; }
        if (stirPhase == 0)
        {
            tremble = Mathf.MoveTowards(tremble, 0, dt * .01f);
            if (Removed < 1) return; // the first piece comes off in peace
            if (stirTimer < 0) stirTimer = NextStirGap();
            stirTimer -= dt; if (stirTimer <= 0) BeginStirWarning();
        }
        else if (stirPhase == 1)
        {
            stirTimer -= dt; tremble = stirTremble.x * Mathf.Clamp01(1 - stirTimer / stirWarnSeconds);
            if (stirTimer <= 0) { stirPhase = 2; stirTimer = stirSeconds; StirCount++; Breathe(false); kick = Mathf.Max(kick, 1.2f); }
        }
        else
        {
            stirTimer -= dt; tremble = stirTremble.y;
            if (Active >= 0) CatchPlayer();
            if (stirTimer <= 0) { stirPhase = 0; stirTimer = NextStirGap(); }
        }
    }
    float NextStirGap() { float k = Mathf.Clamp01((Removed - 1) / 10f); return Mathf.Lerp(stirInterval.x, stirInterval.y, k) * Random.Range(1 - stirJitter, 1 + stirJitter); }
    void BeginStirWarning() { stirPhase = 1; stirTimer = stirWarnSeconds; Breathe(true); }
    // He breathes in (the warning) and out (the stir): the corpse's own breath clips, low and slow.
    void Breathe(bool inhale)
    {
        var c = phases.corpse; var clip = c ? (inhale ? c.breathIn : c.breathOut) : null; if (!clip || !breath) return;
        breath.pitch = inhale ? .85f : .78f; breath.PlayOneShot(clip, stirBreathVolume);
    }
    // Held during the stir: the piece snaps back to nothing with a crack and the view jolts. The first time, a thought explains it.
    void CatchPlayer()
    {
        int i = Active; Active = -1; strainTarget = 0; Caught++;
        progress[i] = 0; shown[i] = 0; if (homesTaken) PosePiece(i, 0); lastTick = 0;
        kick = Mathf.Max(kick, caughtKickDegrees); idleSince = Time.unscaledTime;
        if (crackClip) { sfx.pitch = .7f; sfx.PlayOneShot(crackClip, crackVolume); }
        if (!caughtThoughtSaid) { caughtThoughtSaid = true; StartCoroutine(Say(new[] { "d3.pry.stir" }, null)); }
    }
    // Developer/checks: start a stir now (its warning first).
    public void DebugStir() { if (CurrentStep == Step.Prying && stirPhase == 0) BeginStirWarning(); }
    void Release() { if (Active < 0) return; progress[Active] = Progress(Active) * keepOnRelease; Active = -1; strainTarget = 0; }
    // Screen direction from the face's centre to a piece (zero for a piece at the centre: any direction pulls it off).
    public Vector2 OutwardScreenDirection(int i)
    {
        var d = PieceScreenPoint(i) - (Vector2)phases.view.WorldToScreenPoint(faceCentre);
        return d.magnitude < 12f * Mathf.Max(1, Screen.height) / 1080f ? Vector2.zero : d.normalized;
    }
    public Vector2 PieceScreenPoint(int i) => phases.view.WorldToScreenPoint(glass.fragments[i].bounds.center);
    int PieceUnder(Vector2 screen)
    {
        var ray = phases.view.ScreenPointToRay(screen); float best = float.MaxValue; int found = -1;
        for (int i = 0; i < pieceColliders.Length; i++) if (i != popIndex && pieceColliders[i] && pieceColliders[i].enabled && glass.fragments[i].enabled && pieceColliders[i].Raycast(ray, out var hit, 3) && hit.distance < best) { best = hit.distance; found = i; }
        return found;
    }
    // Lifted, slid outward and tilted (outer edge up) by its shown progress; a let-go piece settles back smoothly.
    void UpdatePieces()
    {
        if (!homesTaken) return; float rate = Time.unscaledDeltaTime / settleSeconds; bool shake = tremble > 0 || trembled; trembled = tremble > 0;
        for (int i = 0; i < shown.Length; i++)
        {
            if (i == popIndex || !glass.fragments[i] || !glass.fragments[i].enabled) continue;
            float target = Progress(i); float next = i == Active ? target : Mathf.MoveTowards(shown[i], target, rate);
            if (Mathf.Approximately(next, shown[i]) && next == 0 && !shake) continue; shown[i] = next; PosePiece(i, next);
        }
    }
    void PosePiece(int i, float p)
    {
        var t = glass.fragments[i].transform; var parent = t.parent; t.localPosition = homePosition[i]; t.localRotation = homeRotation[i];
        if (tremble > 0) t.position += Random.insideUnitSphere * tremble; // the face twitches under the glass
        if (p <= 0) return;
        var normal = (phases.view.transform.position - faceCentre).normalized; var outward = Vector3.ProjectOnPlane(glass.fragments[i].bounds.center - faceCentre, normal);
        if (outward.sqrMagnitude < 1e-6f) outward = Vector3.ProjectOnPlane(parent ? parent.up : Vector3.forward, normal); outward.Normalize();
        float s = Mathf.SmoothStep(0, 1, p); t.position += (normal * lift * s + outward * slide * s) * poseScale;
        if (i == Active) t.position += Random.insideUnitSphere * dragJitter * p; // the strain shows: the piece rattles in place
        t.rotation = Quaternion.AngleAxis(tilt * poseScale * s, Vector3.Cross(outward, normal)) * t.rotation;
    }
    IEnumerator Pop(int i)
    {
        popping = true; popIndex = i; Active = -1; strainTarget = 0; SetHighlight(-1); Guide(-1); kick = popKickDegrees; idleSince = Time.unscaledTime; if (pieceColliders[i]) pieceColliders[i].enabled = false; progress.Remove(i);
        if (glassPopClip) { sfx.pitch = 1; sfx.PlayOneShot(glassPopClip, popVolume); }
        yield return glass.PopPiece(i); popping = false; popIndex = -1; shown[i] = 0; phases.tasks.SetStoryValue("d3.pieces", Removed.ToString()); // refreshes the objective line
        int k = System.Array.IndexOf(thoughtAfter, Removed); if (k >= 0 && k < thoughtKeys.Length) yield return Say(new[] { thoughtKeys[k] }, null);
        if (Removed >= 12) yield return Finish();
    }
    IEnumerator Finish()
    {
        CurrentStep = Step.Reveal; if (revealSting) sfx.PlayOneShot(revealSting, revealVolume); yield return GamePause.WaitRealtime(holdOnBareFace);
        yield return Say(new[] { "d3.reveal.line0", "d3.reveal.line1", "d3.reveal.line2" }, null, 3.5f);
        ShowRuler(false, false); phases.EndPry(); while (phases.IsTransitioning) yield return null;
        phases.tasks.CompleteObjective(objectiveId); glass.ApplyCompleted(); CurrentStep = Step.Done;
        yield return Say(new[] { "d3.truth.after" }, null, 3.5f, "TheTruth");
    }

    // ---------------- feedback ----------------
    void SetHighlight(int i)
    {
        if (highlighted == i) return;
        if (highlighted >= 0 && glass.fragments[highlighted]) glass.fragments[highlighted].SetPropertyBlock(null);
        highlighted = i; if (i < 0) return;
        var r = glass.fragments[i]; var m = r.sharedMaterial; var glow = m.HasProperty(EmissionId) ? m.GetColor(EmissionId) : Color.black;
        block.Clear(); block.SetColor(EmissionId, glow * 2.2f + new Color(.18f, .18f, .2f)); r.SetPropertyBlock(block); // its edge catches the light
    }
    // The strain loop follows the dragged piece's progress and fades out as soon as the mouse is let go.
    void UpdateStrain()
    {
        if (!strain || !strainLoop) return; float target = Active >= 0 ? strainVolume * Mathf.Lerp(.35f, 1, strainTarget) : 0;
        if (target > 0 && !strain.isPlaying) { strain.clip = strainLoop; strain.volume = 0; strain.Play(); }
        if (!strain.isPlaying) return;
        strain.volume = Mathf.MoveTowards(strain.volume, target, strainVolume * Time.unscaledDeltaTime / strainFadeSeconds); strain.pitch = 1 + strainTarget * .12f;
        if (target <= 0 && strain.volume <= 0) strain.Stop();
    }
    // The heartbeat rises with the pieces already off the face.
    void UpdateFeedback(bool prying)
    {
        UpdateStrain(); bool beat = (prying || CurrentStep == Step.Reveal) && phases.State == BedroomPhase.MorningPry; float k = Removed / 12f;
        if (heartbeatLoop) { heart.clip = heartbeatLoop; float jump = stirPhase == 1 ? .25f : stirPhase == 2 ? .45f : 0; heart.volume = Mathf.Min(1, heartbeatVolume * (Mathf.Lerp(.2f, 1, k) + jump)); heart.pitch = Mathf.Lerp(1, 1.4f, k) + jump * .5f; if (beat && !heart.isPlaying) heart.Play(); else if (!beat && heart.isPlaying) heart.Stop(); }
        bool showHelp = prying && GameSettings.HintsOn && !phases.ui.DialogueActive; help.gameObject.SetActive(showHelp); if (showHelp) help.text = GameText.UI("prompt.pry");
    }
    void LateUpdate()
    {
        if (phases.State != BedroomPhase.MorningPry || phases.IsTransitioning || !closeUp) return;
        // A small look-around: the view leans toward the cursor near the screen edges (held still while dragging a piece).
        var mouse = Mouse.current; var cam = phases.view.transform;
        if (mouse != null && Active < 0)
        {
            var c = mouse.position.ReadValue(); float x = Edge(c.x / Mathf.Max(1, Screen.width) * 2 - 1), y = Edge(c.y / Mathf.Max(1, Screen.height) * 2 - 1);
            float rate = 1 - Mathf.Exp(-4 * Time.unscaledDeltaTime); lookYaw = Mathf.Lerp(lookYaw, x * lookRange, rate); lookPitch = Mathf.Lerp(lookPitch, -y * lookRange, rate);
        }
        kick = Mathf.MoveTowards(kick, 0, Mathf.Max(kick, .5f) * 6 * Time.unscaledDeltaTime);
        cam.SetPositionAndRotation(closeUp.position, closeUp.rotation * Quaternion.Euler(lookPitch - kick, lookYaw, 0));
        if (rulerInHand && rulerInHand.gameObject.activeSelf)
        {
            // The ruler's tip wedges under the inner edge of the piece being worked (or hovered); it rests low on the right otherwise.
            int target = Active >= 0 ? Active : Hovered; Vector3 tip = cam.position + cam.forward * .35f + cam.right * .12f - cam.up * .12f;
            if (target >= 0 && glass.fragments[target]) { var b = glass.fragments[target].bounds; var inward = (faceCentre - b.center); tip = b.center + Vector3.ClampMagnitude(inward, b.extents.magnitude * .6f) + (faceCentre - cam.position).normalized * .004f; }
            var from = cam.position + cam.right * .16f - cam.up * .14f + cam.forward * .12f; var dir = (tip - from).normalized; var wobble = Active >= 0 ? Mathf.Sin(Time.unscaledTime * 38) * .0015f * Progress(Active) : 0;
            var at = tip - dir * .13f + cam.right * wobble;
            rulerInHand.SetPositionAndRotation(Vector3.Lerp(rulerInHand.position, at, 1 - Mathf.Exp(-14 * Time.unscaledDeltaTime)), Quaternion.Slerp(rulerInHand.rotation, Quaternion.LookRotation(dir, cam.up), 1 - Mathf.Exp(-14 * Time.unscaledDeltaTime)));
        }
    }
    static float Edge(float v) { float a = Mathf.Clamp01((Mathf.Abs(v) - .5f) / .5f); return Mathf.Sign(v) * a; }
    void BuildHud()
    {
        canvas = PixelUi.CreateCanvas(transform, "Face glass canvas", 90); // the HUD and its thoughts (100) stay on top
        help = PixelUi.Text(PixelUi.Place(canvas.transform, "Help", new Vector2(.5f, 0), new Vector2(0, 8), new Vector2(640, PixelUi.BodyLineHeight)), font, PixelUi.Body, PixelUi.Dim, TextAlignmentOptions.Center);
    }

    IEnumerator Say(string[] keys, System.Action then, float seconds = 2.8f, string speaker = "Thought")
    {
        var lines = keys.Where(k => GameText.Get(GameText.Morning, k, "").Length > 0).Select(k => { var l = new DialogueLine { speaker = speaker, text = "" }; l.localizedText.SetReference(GameText.Morning, k); return l; }).ToArray();
        if (lines.Length > 0)
        {
            while (phases.ui.DialogueActive) yield return null;
            var s = ScriptableObject.CreateInstance<DialogueSequence>(); s.hideFlags = HideFlags.DontSave; s.name = s.sequenceId = "face-glass"; s.blockMovement = true; s.allowLook = phases.State != BedroomPhase.MorningPry; s.advanceWithInteract = true; s.autoAdvanceSeconds = seconds; s.lines = lines;
            bool done = false; if (phases.ui.TryShowDialogue(s, () => done = true)) while (!done && phases.ui.DialogueActive) yield return null; else Destroy(s);
            if (phases.State == BedroomPhase.MorningPry) phases.ReleaseCursor();
        }
        then?.Invoke();
    }

    // ---------------- developer mode ----------------
    public void DebugRemoveAllGlass()
    {
        if (!DevMode.Allowed) return;
        if (!Today || phases.IsNightPhase) phases.DebugBeginMorning(day);
        StopAllCoroutines(); popping = false; if (phases.ui.DialogueActive) phases.ui.CancelDialogue(); if (phases.State == BedroomPhase.MorningPry) phases.EndPry();
        phases.tasks.CompleteObjective(objectiveId); glass.ApplyCompleted(); CurrentStep = Step.Done; ShowRuler(false, false); Active = -1; progress.Clear();
    }
}
