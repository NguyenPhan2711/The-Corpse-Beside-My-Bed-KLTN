using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// "Under-bed standing catch" (T16). Re-imports Monster_Mouth with the T10 settings (Generic, compression Off), which picks
// up the new Mouth_AttackStanding clip, rebuilds the Mouth controller, gives the under-bed monster the bed's floor footprint
// (Bed frame) and the floor height, and measures the clip's head against the authoring notes: start 1.6 m on the root's
// -forward side, the bite (frame 15) about 0.4 m in front of a 1.65 m eye. Safe to run again.
public static class UnderBedStandingCatchSetup
{
    [MenuItem("Tools/Bedroom Prototype/Monsters: Under-Bed Standing Catch")]
    public static string Apply()
    {
        var log = new List<string> { MonsterModelSetup.Import("Mouth"), MonsterModelSetup.Controller("Mouth") };
        AssetDatabase.SaveAssets();
        var under = Object.FindAnyObjectByType<UnderBedMonsterAI>(FindObjectsInactive.Include);
        var frame = Object.FindObjectsByType<BoxCollider>(FindObjectsInactive.Include).FirstOrDefault(c => c.name == "Bed frame");
        var floor = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include).FirstOrDefault(r => r.name == "Floor");
        under.bedFootprint = frame; under.floorHeight = floor ? floor.bounds.max.y : 0; EditorUtility.SetDirty(under);
        log.Add("bed footprint " + (frame ? frame.bounds.min.ToString("F2") + ".." + frame.bounds.max.ToString("F2") : "MISSING") + ", floor y " + under.floorHeight.ToString("F2"));
        log.Add(Measure(under));
        EditorSceneManager.MarkSceneDirty(under.gameObject.scene); EditorSceneManager.SaveScene(under.gameObject.scene);
        var text = string.Join("; ", log); Debug.Log("[UnderBedStandingCatchSetup] " + text); return text;
    }

    // Samples the clip on a temporary copy of the model with its root at the origin facing +Z.
    static string Measure(UnderBedMonsterAI under)
    {
        var clip = AssetDatabase.LoadAllAssetsAtPath(MonsterModelSetup.ModelPath("Mouth")).OfType<AnimationClip>().FirstOrDefault(c => c.name == UnderBedMonsterAI.StandingClip);
        if (!clip) return "Mouth_AttackStanding MISSING";
        var animatorRoot = under.anim.animator.transform; var headPath = AnimationUtility.CalculateTransformPath(under.head, animatorRoot);
        var rootOffset = under.visualRoot.InverseTransformPoint(animatorRoot.position);
        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(MonsterModelSetup.ModelPath("Mouth")));
        var holder = new GameObject("TEMP standing catch measure"); model.transform.SetParent(holder.transform, false);
        model.transform.localPosition = rootOffset; model.transform.localRotation = Quaternion.Inverse(under.visualRoot.rotation) * animatorRoot.rotation;
        var head = model.transform.Find(headPath); var parts = new List<string> { clip.length.ToString("F3") + " s, " + Mathf.RoundToInt(clip.length * clip.frameRate) + " f, loop " + clip.isLooping };
        foreach (int f in new[] { 1, 8, 12, 15, 21 })
        {
            clip.SampleAnimation(model, (f - 1) / clip.frameRate);
            var h = head ? head.position : Vector3.zero;
            parts.Add("f" + f + " head (" + h.x.ToString("F2") + ", " + h.y.ToString("F2") + ", " + h.z.ToString("F2") + ")" + (f == 15 ? " = " + (-h.z).ToString("F2") + " m from the eye toward the bed, " + (h.y - 1.65f).ToString("F2") + " m vs eye height" : ""));
        }
        Object.DestroyImmediate(holder);
        return "clip " + string.Join(" | ", parts) + " (root at origin, forward +Z; z < 0 = toward the bed)";
    }
}
