using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization.Tables;

// "Monsters: in-room clips for window + under bed" (T13). The re-exported Eyes and Mouth clips carry all the movement,
// authored relative to one fixed anchor per monster: Eyes from a new clipAnchor outside under the window, Mouth from
// the under-bed hiddenPosition. This re-imports the models (T10 settings, new Eyes_LeanIn), adds the window clipAnchor,
// pins both visual roots on their anchors, re-places the torch face target in the stare pose, measures the head bone
// against the numbers in the task, and adds the Door_Bang credits to the in-game Credits page. Safe to run again.
public static class InRoomClipSetup
{
    static readonly Vector3 EyesAnchor = new Vector3(0, 0, 3.2f); const float EyesYaw = 180;
    static readonly Vector3 StareHead = new Vector3(-.24f, 1.35f, 2.06f), ExposedHead = new Vector3(-.10f, .66f, .44f);
    static readonly string[] CreditLines =
    {
        "\"Large wood door Knocking\" by aroth4 (freesound.org) - CC0 - via ESC-50",
        "\"Door Open and Close - Close Mic\" by E-Audio (freesound.org) - CC0 - via ESC-50",
    };

    [MenuItem("Tools/Bedroom Prototype/Monsters: In-Room Clips (window + under bed)")]
    public static string Apply()
    {
        var log = new List<string> { MonsterModelSetup.Apply() };
        var phases = Object.FindAnyObjectByType<BedroomPhaseController>(FindObjectsInactive.Include); var d = phases.corpse.director;
        log.Add(RootMotion("Eyes", d.window.visual)); log.Add(RootMotion("Mouth", d.underBed.visualRoot));
        log.Add(Window(d.window)); log.Add(UnderBed(d.underBed, phases)); log.Add(Moonlight(phases)); log.Add(Credits());
        AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(phases.gameObject.scene); EditorSceneManager.SaveScene(phases.gameObject.scene);
        var text = string.Join("; ", log); Debug.Log("[InRoomClipSetup] " + text); return text;
    }

    static AnimationClip Clip(string monster, string name) => AssetDatabase.LoadAllAssetsAtPath(MonsterModelSetup.ModelPath(monster)).OfType<AnimationClip>().First(c => c.name == name);
    static Transform Bone(Transform root, string name) => root.GetComponentsInChildren<Transform>(true).First(t => t.name == name);

    // The pelvis carries big translations now; only the still `root` bone may be the motion node, and nothing applies root motion.
    static string RootMotion(string monster, Transform visual)
    {
        var importer = (ModelImporter)AssetImporter.GetAtPath(MonsterModelSetup.ModelPath(monster));
        var animator = visual.GetComponentInChildren<Animator>(true); if (animator) { animator.applyRootMotion = false; EditorUtility.SetDirty(animator); }
        float drift = 0; var model = animator ? animator.gameObject : null; var root = model ? model.transform.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "root") : null;
        if (root) foreach (var clip in AssetDatabase.LoadAllAssetsAtPath(MonsterModelSetup.ModelPath(monster)).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview__")))
            {
                var rest = root.localPosition;
                for (int f = 0; f <= Mathf.RoundToInt(clip.length * clip.frameRate); f += 4) { clip.SampleAnimation(model, f / clip.frameRate); drift = Mathf.Max(drift, Vector3.Distance(rest, root.localPosition)); }
            }
        return monster + " motion node '" + importer.motionNodeName + "', apply root motion off, root bone drift " + drift.ToString("F3") + " m";
    }

    static string Window(WindowMonsterEncounter window)
    {
        if (!window.clipAnchor)
        {
            var anchor = new GameObject("ClipAnchor").transform; anchor.SetParent(window.hiddenPosition ? window.hiddenPosition.parent : window.transform, false);
            Undo.RegisterCreatedObjectUndo(anchor.gameObject, "Clip anchor"); window.clipAnchor = anchor;
        }
        window.clipAnchor.SetPositionAndRotation(EyesAnchor, Quaternion.Euler(0, EyesYaw, 0)); window.clipAnchor.localScale = Vector3.one;
        window.visual.SetPositionAndRotation(window.clipAnchor.position, window.clipAnchor.rotation);
        var model = window.anim.animator.gameObject;
        // Torch target: on the eyes in the first stare frame, carried by the head bone.
        Clip("Eyes", "Eyes_Stare").SampleAnimation(model, 0);
        var face = window.faceTarget.transform; var eyes = model.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.name.StartsWith("Eye_")).ToArray();
        var center = eyes.Aggregate(Vector3.zero, (s, r) => s + r.bounds.center) / eyes.Length; float radius = Mathf.Max(.13f, eyes.Max(r => Vector3.Distance(center, r.bounds.center)) + .03f);
        face.SetParent(window.head, true); face.position = center; face.localScale = Vector3.one; face.rotation = window.head.rotation;
        var sphere = window.faceTarget as SphereCollider; if (sphere) { sphere.center = Vector3.zero; sphere.radius = radius / Mathf.Max(.0001f, face.lossyScale.x); }
        var head = window.head.position;
        Clip("Eyes", "Eyes_Emerge").SampleAnimation(model, 0);
        EditorUtility.SetDirty(window); EditorUtility.SetDirty(face); EditorUtility.SetDirty(window.clipAnchor); EditorUtility.SetDirty(window.visual);
        return "window: clipAnchor " + EyesAnchor + ", head at Stare frame 1 " + head.ToString("F2") + " (" + Mathf.RoundToInt(Vector3.Distance(head, StareHead) * 100) + " cm from target), face target " + center.ToString("F2") + " r " + radius.ToString("F2");
    }

    static string UnderBed(UnderBedMonsterAI ai, BedroomPhaseController phases)
    {
        var root = ai.visualRoot; root.SetPositionAndRotation(ai.hiddenPosition.position, ai.hiddenPosition.rotation); root.localScale = Vector3.one;
        var model = ai.anim.animator.gameObject;
        Clip("Mouth", "Mouth_Exposed").SampleAnimation(model, 0); var exposed = ai.head.position;
        Clip("Mouth", "Mouth_Attack").SampleAnimation(model, ai.biteSeconds); var bite = ai.head.position;
        var cam = phases.nightCameraAnchor.position;
        Clip("Mouth", "Mouth_Emerge").SampleAnimation(model, 0);
        EditorUtility.SetDirty(root); EditorUtility.SetDirty(ai);
        return "under bed: anchor " + ai.hiddenPosition.position.ToString("F2") + " yaw " + ai.hiddenPosition.eulerAngles.y.ToString("F0") + ", head at Exposed frame 1 " + exposed.ToString("F2") + " (" + Mathf.RoundToInt(Vector3.Distance(exposed, ExposedHead) * 100) + " cm from target), head at bite frame 11 is " + Vector3.Distance(bite, cam).ToString("F2") + " m from the bed camera";
    }

    // The T9 moon beam (aimed at the old exposed spot) still reaches the Mouth's new exposed head: report the angle only.
    static string Moonlight(BedroomPhaseController phases)
    {
        var moon = Object.FindObjectsByType<Light>(FindObjectsInactive.Include).FirstOrDefault(l => l.name == "Window: moonlight"); if (!moon) return "moonlight: not found";
        return "moonlight: Mouth exposed head " + Vector3.Angle(moon.transform.forward, ExposedHead - moon.transform.position).ToString("F1") + " deg off the beam centre (half angle " + (moon.spotAngle * .5f).ToString("F0") + ")";
    }

    static string Credits()
    {
        var ui = LocalizationEditorSettings.GetStringTableCollection(GameText.GameUI); int added = 0;
        foreach (var code in new[] { "en", "vi" })
        {
            var table = (StringTable)ui.GetTable(code); var entry = table.GetEntry("credits.audioLines"); if (entry == null) continue;
            var text = entry.Value;
            foreach (var line in CreditLines) if (!text.Contains(line)) { text = text.TrimEnd('\n') + "\n" + line; added++; }
            entry.Value = text; EditorUtility.SetDirty(table);
        }
        return "credits: " + added + " lines added (EN+VI)";
    }
}
