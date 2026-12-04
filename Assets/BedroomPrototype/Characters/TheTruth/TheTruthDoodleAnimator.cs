using UnityEngine;

// Brings the paper-doodle Truth to life without an animation clip. It only reads the dialogue UI and the day counter.
// - Idle: the hanging legs swing slowly (and the arms sway a touch).
// - While one of The Truth's dialogue lines is typing: the body bobs 1-2 cm in stepped, PS1-like jumps and the face
//   shows "talking"; otherwise "neutral" ("half-closed" on Day 3).
// - A small tilt whenever a new Truth line starts.
// - "smile" only on the ending's "You're still here." line (ending.line07), during the ending.
// Faces are cells of one 2x2 atlas, picked by offsetting the face material's texture (MaterialPropertyBlock).
public sealed class TheTruthDoodleAnimator : MonoBehaviour
{
    public enum Face { Neutral, Talking, HalfClosed, Smile }

    public BedroomPhaseController phases;
    [Tooltip("Rig bones from TheTruthDoodle.fbx.")] public Transform body, armL, armR, legL, legR;
    public Renderer face;
    public string speakerId = "TheTruth";
    [Tooltip("Dialogue key of the one line that gets the smile (only while the ending plays).")] public string smileKey = "ending.line07";
    public int halfClosedDay = 3;

    [Header("Idle")] public float legSwingDegrees = 14; public float legSwingSeconds = 2.8f; public float armSwayDegrees = 3;
    [Header("Talking")] [Tooltip("Body bob height in metres.")] public float bobHeight = .015f; public float bobsPerSecond = 3.5f;
    [Tooltip("Pose updates per second while talking (stepped, PS1-like).")] public float stepsPerSecond = 12;
    [Tooltip("Bob snaps to steps of this size (metres).")] public float bobStep = .005f;
    public float tiltDegrees = 7; public float tiltSeconds = .4f;

    // Character axes (up, side, forward) come from the parent (TheTruth root): the model root carries the import's axis fix.
    Transform Frame => transform.parent ? transform.parent : transform;

    public Face CurrentFace { get; private set; }
    public bool Talking { get; private set; }
    public float Bob { get; private set; }

    static readonly int BaseMapST = Shader.PropertyToID("_BaseMap_ST");
    MaterialPropertyBlock block;
    Vector3 bodyRest; Quaternion bodyRot, armLRot, armRRot, legLRot, legRRot;
    DialogueSequence lastSequence; int lastLine = -1; float tiltTime = -1, tiltSign = 1, swingPhase;
    Face shownFace = (Face)(-1);

    void Awake()
    {
        if (!phases) phases = FindAnyObjectByType<BedroomPhaseController>();
        block = new MaterialPropertyBlock();
        if (body) { bodyRest = body.localPosition; bodyRot = body.localRotation; }
        if (armL) armLRot = armL.localRotation; if (armR) armRRot = armR.localRotation;
        if (legL) legLRot = legL.localRotation; if (legR) legRRot = legR.localRotation;
        swingPhase = Random.value * 10;
        SetFace(Face.Neutral);
    }

    void LateUpdate()
    {
        float t = Time.time;
        var ui = phases ? phases.ui : null;
        DialogueLine line = null;
        if (ui && ui.DialogueActive && ui.CurrentDialogue && ui.CurrentDialogue.lines != null && ui.DialogueLineIndex >= 0 && ui.DialogueLineIndex < ui.CurrentDialogue.lines.Length)
        {
            var candidate = ui.CurrentDialogue.lines[ui.DialogueLineIndex];
            if (candidate != null && candidate.speaker == speakerId) line = candidate;
        }
        if (line != null && (ui.CurrentDialogue != lastSequence || ui.DialogueLineIndex != lastLine)) { tiltTime = 0; tiltSign = Random.value < .5f ? -1 : 1; }
        lastSequence = ui ? ui.CurrentDialogue : null; lastLine = ui ? ui.DialogueLineIndex : -1;
        Talking = line != null && ui.DialogueTyping;

        // Face
        bool smile = line != null && phases.EndingActive && IsSmileLine(line);
        SetFace(smile ? Face.Smile : Talking ? Face.Talking : phases && phases.tasks && phases.tasks.CurrentDay == halfClosedDay ? Face.HalfClosed : Face.Neutral);

        // Body: stepped bob while talking, tilt at the start of a line.
        float stepped = Mathf.Floor(t * stepsPerSecond) / stepsPerSecond;
        Bob = Talking ? Mathf.Round(Mathf.Abs(Mathf.Sin(stepped * bobsPerSecond * Mathf.PI)) * bobHeight / bobStep) * bobStep : 0;
        float tilt = 0;
        if (tiltTime >= 0) { tiltTime += Time.deltaTime; tilt = tiltSign * tiltDegrees * Mathf.Sin(Mathf.Clamp01(tiltTime / tiltSeconds) * Mathf.PI); if (tiltTime >= tiltSeconds) tiltTime = -1; }
        if (body)
        {
            var up = body.parent ? body.parent.InverseTransformDirection(Frame.up) : Frame.up;
            var forward = body.parent ? body.parent.InverseTransformDirection(Frame.forward) : Frame.forward;
            body.localPosition = bodyRest + up * Bob;
            body.localRotation = Quaternion.AngleAxis(tilt, forward) * bodyRot;
        }

        // Limbs: slow leg swing (out of step with each other), slight arm sway.
        float swing = Mathf.Sin((t + swingPhase) * 2 * Mathf.PI / legSwingSeconds);
        Swing(legL, legLRot, legSwingDegrees * swing);
        Swing(legR, legRRot, legSwingDegrees * Mathf.Sin((t + swingPhase) * 2 * Mathf.PI / legSwingSeconds + 2.2f));
        Swing(armL, armLRot, armSwayDegrees * Mathf.Sin((t + swingPhase) * 1.3f));
        Swing(armR, armRRot, -armSwayDegrees * Mathf.Sin((t + swingPhase) * 1.3f + 1));
    }

    // Rotates a limb about the character's side axis (forward/back swing), whatever the bone's own axes are.
    void Swing(Transform bone, Quaternion rest, float degrees)
    {
        if (!bone) return;
        var axis = bone.parent ? bone.parent.InverseTransformDirection(Frame.right) : Frame.right;
        bone.localRotation = Quaternion.AngleAxis(degrees, axis) * rest;
    }

    bool IsSmileLine(DialogueLine line)
    {
        var reference = line.localizedText != null ? line.localizedText.TableEntryReference : default;
        if (reference.ReferenceType == UnityEngine.Localization.Tables.TableEntryReference.Type.Name) return reference.Key == smileKey;
        string smileText = GameText.Get(GameText.Dialogue, smileKey, "");
        return !string.IsNullOrEmpty(smileText) && line.Text == smileText;
    }

    public void SetFace(Face value)
    {
        CurrentFace = value;
        if (!face || value == shownFace) return;
        shownFace = value;
        int i = (int)value; // atlas: TL neutral, TR talking, BL half-closed, BR smile; the quad's UVs cover the TL cell
        var offset = new Vector2(i % 2 == 1 ? .5f : 0, i >= 2 ? -.5f : 0);
        face.GetPropertyBlock(block); block.SetVector(BaseMapST, new Vector4(1, 1, offset.x, offset.y)); face.SetPropertyBlock(block);
    }
}
