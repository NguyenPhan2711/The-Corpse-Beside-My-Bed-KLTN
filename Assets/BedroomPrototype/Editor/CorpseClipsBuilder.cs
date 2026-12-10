using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

// T20: Tools > Bedroom Prototype > Build Corpse Clips.
// Imports Corpse_Anim.fbx (Generic, no avatar, no compression, Struggle loops), bakes each take onto CorpseGlass's hierarchy
// (CorpseRig/root/...) and builds Corpse_Night3.controller + a disabled Animator on CorpseGlass.
// Blender's rig sits at the world origin and its armature object is scaled 100 (centimetres), so each bone gets
// T = sceneLocal x clipLocal(0)^-1 (position + rotation) after the clip's positions are scaled by the armature scale;
// every key becomes T x clipLocal(t). Only position and rotation curves are written.
public static class CorpseClipsBuilder
{
    const string Fbx = "Assets/BedroomPrototype/Characters/Corpse/Corpse_Anim.fbx";
    const string Folder = "Assets/BedroomPrototype/Characters/Corpse/Clips";
    const string ControllerPath = Folder + "/Corpse_Night3.controller";
    const string ReportPath = "Development/Corpse/clip_bake.txt";
    public static readonly string[] Clips = { "Corpse_Beckon", "Corpse_Reach", "Corpse_Struggle", "Corpse_Retreat", "Corpse_Jumpscare" };
    const float Rate = 24;

    [MenuItem("Tools/Bedroom Prototype/Build Corpse Clips")]
    public static void BuildMenu() { Debug.Log(Build()); }

    public static string Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Leave play mode first: the scene pose is read from the saved scene.");
        var corpse = GameObject.Find("CorpseGlass"); if (!corpse) throw new InvalidOperationException("CorpseGlass is not in the open scene.");
        ConfigureImporter();
        Directory.CreateDirectory(Folder); Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));
        var source = AssetDatabase.LoadAllAssetsAtPath(Fbx).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview")).ToDictionary(c => c.name);
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(Fbx);
        var instance = UnityEngine.Object.Instantiate(model); instance.hideFlags = HideFlags.HideAndDontSave;
        var report = new StringBuilder(); var worst = new Dictionary<string, (float angle, float offset)>(); var problems = new List<string>(); var built = new Dictionary<string, AnimationClip>();
        try
        {
            var bones = instance.GetComponentsInChildren<Transform>(true).Where(t => t != instance.transform).ToArray();
            float unit = instance.transform.localScale.x; // armature object scale (Blender cm -> m)
            var paths = bones.Select(b => AnimationUtility.CalculateTransformPath(b, instance.transform)).ToArray();
            var scene = paths.Select(p => corpse.transform.Find("CorpseRig/" + p)).ToArray();
            var missing = paths.Where((p, i) => !scene[i]).ToArray();
            if (missing.Length > 0) throw new InvalidOperationException("Bones missing under CorpseGlass/CorpseRig: " + string.Join(", ", missing));
            // One T per bone, from Beckon's first frame (the scene's resting pose): the same rig in the same Blender scene for every take.
            if (!source.TryGetValue(Clips[0], out var restClip)) throw new InvalidOperationException("Take " + Clips[0] + " not found in " + Fbx);
            restClip.SampleAnimation(instance, 0);
            var trs = new Quaternion[bones.Length]; var tps = new Vector3[bones.Length];
            for (int b = 0; b < bones.Length; b++)
            {
                // T = sceneLocal x clipLocal(0)^-1
                trs[b] = scene[b].localRotation * Quaternion.Inverse(bones[b].localRotation);
                tps[b] = scene[b].localPosition - trs[b] * (bones[b].localPosition * unit);
                worst[paths[b]] = (Quaternion.Angle(Quaternion.identity, trs[b]), tps[b].magnitude);
            }
            foreach (var name in Clips)
            {
                if (!source.TryGetValue(name, out var clip)) throw new InvalidOperationException("Take " + name + " not found in " + Fbx);
                int frames = Mathf.RoundToInt(clip.length * Rate);
                var pos = new Vector3[bones.Length, frames + 1]; var rot = new Quaternion[bones.Length, frames + 1];
                for (int f = 0; f <= frames; f++)
                {
                    clip.SampleAnimation(instance, f / Rate);
                    for (int b = 0; b < bones.Length; b++) { pos[b, f] = bones[b].localPosition * unit; rot[b, f] = bones[b].localRotation; }
                }
                var baked = new AnimationClip { name = name, frameRate = Rate };
                float firstAngle = 0, firstOffset = 0, lastAngle = 0, lastOffset = 0; string firstBone = "", lastBone = "";
                for (int b = 0; b < bones.Length; b++)
                {
                    var tr = trs[b]; var tp = tps[b];
                    for (int end = 0; end < 2; end++)
                    {
                        int f = end == 0 ? 0 : frames; var q = tr * rot[b, f]; var p = tp + tr * pos[b, f];
                        float a = Quaternion.Angle(q, scene[b].localRotation), o = Vector3.Distance(p, scene[b].localPosition);
                        if (end == 0 && a + o * 100 > firstAngle + firstOffset * 100) { firstAngle = a; firstOffset = o; firstBone = paths[b]; }
                        if (end == 1 && a + o * 100 > lastAngle + lastOffset * 100) { lastAngle = a; lastOffset = o; lastBone = paths[b]; }
                    }
                    var curves = new AnimationCurve[7]; for (int c = 0; c < 7; c++) curves[c] = new AnimationCurve();
                    Quaternion previous = Quaternion.identity;
                    for (int f = 0; f <= frames; f++)
                    {
                        var q = tr * rot[b, f]; var p = tp + tr * pos[b, f];
                        if (Quaternion.Dot(q, f == 0 ? scene[b].localRotation : previous) < 0) q = new Quaternion(-q.x, -q.y, -q.z, -q.w); // first key in the scene pose's hemisphere (so clips blend), then continuous
                        previous = q; float t = f / Rate;
                        curves[0].AddKey(t, p.x); curves[1].AddKey(t, p.y); curves[2].AddKey(t, p.z);
                        curves[3].AddKey(t, q.x); curves[4].AddKey(t, q.y); curves[5].AddKey(t, q.z); curves[6].AddKey(t, q.w);
                    }
                    string path = "CorpseRig/" + paths[b];
                    string[] props = { "m_LocalPosition.x", "m_LocalPosition.y", "m_LocalPosition.z", "m_LocalRotation.x", "m_LocalRotation.y", "m_LocalRotation.z", "m_LocalRotation.w" };
                    for (int c = 0; c < 7; c++)
                    {
                        for (int k = 0; k < curves[c].length; k++) { AnimationUtility.SetKeyLeftTangentMode(curves[c], k, AnimationUtility.TangentMode.Linear); AnimationUtility.SetKeyRightTangentMode(curves[c], k, AnimationUtility.TangentMode.Linear); }
                        AnimationUtility.SetEditorCurve(baked, EditorCurveBinding.FloatCurve(path, typeof(Transform), props[c]), curves[c]);
                    }
                }
                var settings = AnimationUtility.GetAnimationClipSettings(baked); settings.loopTime = name == "Corpse_Struggle"; AnimationUtility.SetAnimationClipSettings(baked, settings);
                baked.EnsureQuaternionContinuity();
                built[name] = baked;
                report.AppendLine(name + ": " + frames + " frames (" + clip.length.ToString("F3") + " s), " + bones.Length + " bones; first frame vs scene pose: worst " + firstAngle.ToString("F2") + " deg / " + (firstOffset * 1000).ToString("F1") + " mm (" + firstBone + "); last frame: " + lastAngle.ToString("F2") + " deg / " + (lastOffset * 1000).ToString("F1") + " mm (" + lastBone + ")");
            }
            report.AppendLine("Armature unit scale applied to clip positions: x" + unit);
            report.AppendLine("T per bone (from Corpse_Beckon frame 0): angle deg, offset mm");
            foreach (var path in paths)
            {
                var w = worst[path]; string leaf = path.Substring(path.LastIndexOf('/') + 1);
                bool rootish = leaf == "root" || leaf == "pelvis";
                string flag = !rootish && w.angle > 2 ? "  <-- OVER 2 deg" : !rootish && (w.angle > .5f || w.offset > .001f) ? "  <-- over 0.5 deg / 1 mm" : "";
                if (!rootish && w.angle > 2) problems.Add(path + " " + w.angle.ToString("F2") + " deg");
                report.AppendLine("  " + path + ": " + w.angle.ToString("F3") + " deg, " + (w.offset * 1000).ToString("F2") + " mm" + flag);
            }
        }
        finally { UnityEngine.Object.DestroyImmediate(instance); }
        File.WriteAllText(ReportPath, report.ToString());
        if (problems.Count > 0) return "STOPPED: bone-axis mismatch on " + string.Join(", ", problems) + " (nothing written; see " + ReportPath + ")";
        var assets = new Dictionary<string, AnimationClip>();
        foreach (var pair in built)
        {
            string path = Folder + "/" + pair.Key + ".anim"; var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (existing) { EditorUtility.CopySerialized(pair.Value, existing); existing.name = pair.Key; EditorUtility.SetDirty(existing); assets[pair.Key] = existing; }
            else { AssetDatabase.CreateAsset(pair.Value, path); assets[pair.Key] = pair.Value; }
        }
        AssetDatabase.SaveAssets();
        var controller = BuildController(assets);
        AttachAnimator(corpse, controller);
        return "Built " + assets.Count + " corpse clips, " + ControllerPath + "; report " + ReportPath;
    }

    static void ConfigureImporter()
    {
        var importer = (ModelImporter)AssetImporter.GetAtPath(Fbx);
        importer.animationType = ModelImporterAnimationType.Generic; importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
        importer.importAnimation = true; importer.animationCompression = ModelImporterAnimationCompression.Off;
        importer.clipAnimations = importer.importedTakeInfos.Select(take =>
        {
            string name = take.name.Substring(take.name.LastIndexOf('|') + 1);
            return new ModelImporterClipAnimation { name = name, takeName = take.name, firstFrame = take.startTime * take.sampleRate, lastFrame = take.stopTime * take.sampleRate, loopTime = name == "Corpse_Struggle" };
        }).ToArray();
        importer.SaveAndReimport();
    }

    static AnimatorController BuildController(Dictionary<string, AnimationClip> clips)
    {
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath); if (!controller) controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        var machine = controller.layers[0].stateMachine;
        foreach (var child in machine.states.ToArray()) machine.RemoveState(child.state);
        for (int i = 0; i < Clips.Length; i++)
        {
            string stateName = Clips[i].Substring("Corpse_".Length);
            var state = machine.AddState(stateName, new Vector3(260, 60 * i)); state.motion = clips[Clips[i]]; state.writeDefaultValues = false;
            if (i == 0) machine.defaultState = state;
        }
        EditorUtility.SetDirty(controller); AssetDatabase.SaveAssets();
        return controller;
    }

    static void AttachAnimator(GameObject corpse, RuntimeAnimatorController controller)
    {
        var animator = corpse.GetComponent<Animator>(); if (!animator) animator = corpse.AddComponent<Animator>(); // no ?? on Unity objects
        animator.runtimeAnimatorController = controller; animator.avatar = null; animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate; animator.enabled = false; // only the Night 3 encounter turns it on
        var encounter = UnityEngine.Object.FindAnyObjectByType<CorpseEncounterController>();
        if (encounter)
        {
            encounter.animator = animator; encounter.hand = corpse.GetComponentsInChildren<Transform>(true).First(t => t.name == "hand_R");
            AudioClip Clip(string path) { var clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/BedroomPrototype/Audios/" + path); if (!clip) throw new InvalidOperationException("Missing audio " + path); return clip; }
            encounter.jumpscareSting = Clip("Story/Corpse_Jumpscare.wav"); encounter.tugClip = Clip("Story/Corpse_Tug.wav");
            encounter.breathIn = Clip("Player/Breath_In.wav"); encounter.breathOut = Clip("Player/Breath_Out.wav"); encounter.gasp = Clip("Player/Breath_Gasp.wav");
            encounter.heartbeatFast = Clip("Player/Heartbeat_Fast_Loop.wav"); encounter.heartbeatCalm = Clip("Player/Heartbeat_Calm_Loop.wav");
            EditorUtility.SetDirty(encounter);
        }
        EditorUtility.SetDirty(animator); EditorSceneManager.MarkSceneDirty(corpse.scene); EditorSceneManager.SaveScene(corpse.scene);
    }
}
