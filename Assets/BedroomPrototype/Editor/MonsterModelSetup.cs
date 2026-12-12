using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// "Monsters: real models + animations" (T10), import half: the three rigged FBX files from Art/Monsters (exported by the
// Blender chat) get Generic rigs, uncompressed clips without the "X_Rig|" prefix, retro materials and one Animator
// controller each. Safe to run again. The scene half is MonsterSceneSetup.
public static class MonsterModelSetup
{
    public const string Folder = "Assets/BedroomPrototype/Characters/Monsters/";
    public const string Textures = Folder + "Textures/", Materials = Folder + "Materials/", Controllers = Folder + "Animation/";
    public static readonly string[] Monsters = { "Ears", "Eyes", "Mouth" };
    static readonly HashSet<string> Loops = new HashSet<string> { "Ears_Listen", "Eyes_Stare", "Mouth_Exposed" };
    // Small glows kept from T3: the eyeballs (pale blue, like the old glowing eyes) and the teeth.
    static readonly Dictionary<string, Color> Glow = new Dictionary<string, Color> { { "EyeBall", new Color(.80f, .88f, 1) * .9f }, { "Teeth", new Color(.86f, .82f, .70f) * .35f } };
    const float Smoothness = .12f;

    public static string ModelPath(string monster) => Folder + "Monster_" + monster + ".fbx";
    public static string ControllerPath(string monster) => Controllers + monster + "Monster.controller";

    [MenuItem("Tools/Bedroom Prototype/Monsters: Import Models")]
    public static string Apply()
    {
        var log = new List<string> { MoveTextures() };
        foreach (var m in Monsters) log.Add(Import(m));
        foreach (var m in Monsters) log.Add(Controller(m));
        AssetDatabase.SaveAssets();
        var text = string.Join("; ", log); Debug.Log("[MonsterModelSetup] " + text); return text;
    }

    static void EnsureFolder(string path)
    {
        path = path.TrimEnd('/'); if (AssetDatabase.IsValidFolder(path)) return;
        EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/')); AssetDatabase.CreateFolder(Path.GetDirectoryName(path).Replace('\\', '/'), Path.GetFileName(path));
    }

    // The textures Blender embedded land in Monster_*.fbm; they live in Textures/ instead (point filtered like the corpse).
    static string MoveTextures()
    {
        EnsureFolder(Textures); int moved = 0, folders = 0;
        foreach (var m in Monsters)
        {
            var fbm = Folder + "Monster_" + m + ".fbm"; if (!AssetDatabase.IsValidFolder(fbm)) continue;
            foreach (var guid in AssetDatabase.FindAssets("", new[] { fbm }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid); if (AssetDatabase.IsValidFolder(path)) continue;
                var target = Textures + Path.GetFileName(path);
                if (AssetDatabase.LoadMainAssetAtPath(target)) AssetDatabase.DeleteAsset(path); // a later re-export: keep the copy already in Textures/
                else { var error = AssetDatabase.MoveAsset(path, target); if (!string.IsNullOrEmpty(error)) throw new System.Exception(error); moved++; }
            }
            if (AssetDatabase.FindAssets("", new[] { fbm }).Length == 0) { AssetDatabase.DeleteAsset(fbm); folders++; }
        }
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Textures.TrimEnd('/') }))
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
            if (importer.filterMode == FilterMode.Point && importer.maxTextureSize == 1024) continue;
            importer.filterMode = FilterMode.Point; importer.maxTextureSize = 1024; importer.SaveAndReimport();
        }
        return "textures moved " + moved + ", .fbm folders removed " + folders;
    }

    public static string Import(string monster)
    {
        var path = ModelPath(monster); var importer = (ModelImporter)AssetImporter.GetAtPath(path);
        importer.animationType = ModelImporterAnimationType.Generic; importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.motionNodeName = monster + "_Rig/root"; // the rig's root bone
        importer.animationCompression = ModelImporterAnimationCompression.Off; // keyframe reduction would smooth the 2-3 frame snaps away
        importer.importAnimation = true; importer.resampleCurves = true;
        var clips = new List<ModelImporterClipAnimation>();
        foreach (var take in importer.importedTakeInfos)
        {
            var name = take.name.Substring(take.name.IndexOf('|') + 1);
            clips.Add(new ModelImporterClipAnimation
            {
                name = name, takeName = take.name, firstFrame = take.startTime * take.sampleRate, lastFrame = take.stopTime * take.sampleRate,
                loopTime = Loops.Contains(name), loopPose = false, wrapMode = Loops.Contains(name) ? WrapMode.Loop : WrapMode.ClampForever,
                // Root motion stays in the pose: the encounter scripts move the visual root themselves.
                lockRootRotation = true, lockRootHeightY = true, lockRootPositionXZ = true, keepOriginalOrientation = true, keepOriginalPositionY = true, keepOriginalPositionXZ = true,
            });
        }
        importer.clipAnimations = clips.ToArray();
        // One material per slot, made here and remapped onto the import.
        EnsureFolder(Materials); var slots = new List<string>();
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Renderer>()) foreach (var mat in o.sharedMaterials) if (mat && !slots.Contains(mat.name)) slots.Add(mat.name);
        foreach (var remap in importer.GetExternalObjectMap()) if (remap.Key.type == typeof(Material) && !slots.Contains(remap.Key.name)) slots.Add(remap.Key.name);
        foreach (var slot in slots) importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), slot), Material(slot));
        importer.SaveAndReimport();
        return monster + ": " + clips.Count + " clips (" + string.Join(", ", clips.Select(c => c.name + (c.loopTime ? " loop" : ""))) + "), materials " + string.Join("/", slots);
    }

    static Material Material(string slot)
    {
        var path = Materials + slot + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(Textures + slot + "_BaseColor_v2.png");
        m.SetTexture("_BaseMap", tex); m.SetTexture("_MainTex", tex); m.SetColor("_BaseColor", Color.white); m.SetColor("_Color", Color.white);
        m.SetFloat("_Smoothness", Smoothness); m.SetFloat("_Metallic", 0); m.SetFloat("_SpecularHighlights", 1);
        if (Glow.TryGetValue(slot, out var glow))
        {
            m.EnableKeyword("_EMISSION"); m.SetTexture("_EmissionMap", tex); m.SetColor("_EmissionColor", glow);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
        }
        else { m.DisableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.black); m.SetTexture("_EmissionMap", null); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack; }
        EditorUtility.SetDirty(m); return m;
    }

    // One state per clip, named like the clip; MonsterAnimation cross-fades between them by name.
    public static string Controller(string monster)
    {
        EnsureFolder(Controllers); var path = ControllerPath(monster);
        var clips = AssetDatabase.LoadAllAssetsAtPath(ModelPath(monster)).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview__")).OrderBy(c => c.name).ToArray();
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path); if (!controller) controller = AnimatorController.CreateAnimatorControllerAtPath(path);
        var machine = controller.layers[0].stateMachine;
        foreach (var s in machine.states.ToArray()) machine.RemoveState(s.state);
        foreach (var clip in clips) { var state = machine.AddState(clip.name); state.motion = clip; state.writeDefaultValues = true; }
        var first = machine.states.FirstOrDefault(s => Loops.Contains(s.state.name)); if (first.state) machine.defaultState = first.state;
        EditorUtility.SetDirty(controller);
        return monster + " controller " + string.Join("/", clips.Select(c => c.name + " " + Mathf.RoundToInt(c.length * c.frameRate) + "f"));
    }
}
