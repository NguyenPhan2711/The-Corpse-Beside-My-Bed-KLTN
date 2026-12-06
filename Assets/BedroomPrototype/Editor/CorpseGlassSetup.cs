using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Re-wires the corpse on the bed after CorpseGlass.fbx (Art/Characters/Corpse.blend) is re-exported: which material goes on
// which part, the glass stages by day and the face pieces. It only assigns: the materials, textures, pose, position and
// flies are left as they are. Safe to run again.
public static class CorpseGlassSetup
{
    const string Folder = "Assets/BedroomPrototype/Characters/Corpse/";

    [MenuItem("Tools/Bedroom Prototype/Re-wire Stained-Glass Corpse")]
    public static string Apply()
    {
        var c = Object.FindAnyObjectByType<CorpseEncounterController>();
        if (!c) return "no CorpseEncounterController in the open scene";
        var model = c.bodyRoot.Find("CorpseGlass"); var reveal = c.reveal;
        var renderers = model.GetComponentsInChildren<Renderer>(true);
        Renderer Part(string name) => renderers.First(r => r.name == name);
        Material Mat(string name) => AssetDatabase.LoadAssetAtPath<Material>(Folder + name + ".mat");

        // The FBX now carries its own body; the earlier stand-in (the player's mesh on the corpse's bones) would overlap it.
        var standIn = model.Find("CorpseFace (protagonist mesh)"); if (standIn) Object.DestroyImmediate(standIn.gameObject);

        var skin = (SkinnedMeshRenderer)Part("CorpseSkin"); var day1 = Part("Glass_Day1"); var day2 = Part("Glass_Day2");
        var face = model.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.name.StartsWith("FaceGlass_")).OrderBy(r => r.name).ToArray();
        Assign(skin, Mat("Corpse_SkinGrey")); Assign(day1, Mat("Corpse_Glass")); Assign(day2, Mat("Corpse_Glass"));
        foreach (var piece in face) Assign(piece, Mat("Corpse_FaceGlass"));

        var bones = model.GetComponentsInChildren<Transform>(true);
        c.head = bones.First(b => b.name == "head"); c.reachingArm = bones.First(b => b.name == "upperarm_R");
        reveal.sourceGlass = new SkinnedMeshRenderer[0]; reveal.fragments = face; reveal.face = reveal.fragmentRoot = c.head; reveal.corpseIdentity = skin;
        reveal.day1Glass = new[] { day1 }; reveal.day2Glass = new[] { day2 };
        reveal.crackedMaterial = Mat("Corpse_FaceGlassCracked"); reveal.fadeMaterial = Mat("Corpse_FaceGlassFade");
        EditorUtility.SetDirty(c); EditorUtility.SetDirty(reveal);
        EditorSceneManager.MarkSceneDirty(c.gameObject.scene); EditorSceneManager.SaveScene(c.gameObject.scene);
        return $"skin={skin.sharedMaterial.name} day1={day1.sharedMaterial.name} day2={day2.sharedMaterial.name} face pieces={face.Length} ({face[0].sharedMaterial.name}) cracked={reveal.crackedMaterial.name} fade={reveal.fadeMaterial.name}";
    }

    static void Assign(Renderer r, Material m)
    {
        var mats = r.sharedMaterials; for (int i = 0; i < mats.Length; i++) mats[i] = m;
        r.sharedMaterials = mats; EditorUtility.SetDirty(r); PrefabUtility.RecordPrefabInstancePropertyModifications(r);
    }
}
