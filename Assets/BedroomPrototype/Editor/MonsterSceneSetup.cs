using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

// "Monsters: real models + animations" (T10), scene half: the placeholder figures under the three encounter visuals are
// replaced by Monster_Ears / Monster_Eyes / Monster_Mouth with a MonsterAnimation each. The visual roots, their audio
// children and the encounter anchors stay; anchors move only where the real models need it. Safe to run again.
public static class MonsterSceneSetup
{
    // Ears: same anchors as the placeholder (hallway -> doorway); the right hand reaches the door edge as it starts to open.
    // Eyes: the face looks in through the open window. From the pillow the headboard hides the window below about 1.65 m,
    // so the face sits near 1.9 m (hands at 1.72 m, about at that line) and crosses the window plane (z < 2.8).
    static readonly Vector3 EyesHead = new Vector3(-.55f, .40f, 2.60f + .46f), EyesBack = new Vector3(0, -.14f, .30f), EyesHidden = new Vector3(-.55f, -.9f, 4.3f);
    // Mouth: crawls out at the bed edge on the player's side and stops in the moonlight patch, facing the bed camera.
    // The mattress hides the floor next to the bed from the pillow; at x 0 the head shows over it from ~20% of Emerging.
    static readonly (Vector3 at, float yaw) MouthHidden = (new Vector3(-1.0f, .03f, -.55f), 60), MouthEmerging = (new Vector3(0f, .03f, -.55f), 60), MouthExposed = (new Vector3(.6f, .03f, -.7f), 320);
    // Door and window attacks bring the head to an anchor; it rides with the bed camera so the face fills the view.
    static readonly Vector3 AttackAnchorLocal = new Vector3(0, -.06f, .5f);
    const float UnderBedAttackSeconds = .75f;

    [MenuItem("Tools/Bedroom Prototype/Monsters: Place In Scene")]
    public static string Apply()
    {
        var phases = Object.FindAnyObjectByType<BedroomPhaseController>(FindObjectsInactive.Include); var d = phases.corpse.director;
        var log = new[] { Door(d.door, phases), Window(d.window, phases), UnderBed(d.underBed) };
        foreach (var c in d.underBed.nightConfigs) { c.attackDuration = UnderBedAttackSeconds; EditorUtility.SetDirty(c); }
        AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(phases.gameObject.scene); EditorSceneManager.SaveScene(phases.gameObject.scene);
        var text = string.Join("; ", log); Debug.Log("[MonsterSceneSetup] " + text); return text;
    }

    static Transform Bone(Transform root, string name) => root.GetComponentsInChildren<Transform>(true).First(t => t.name == name);

    // Removes the placeholder figure (everything under the root except audio sources and kept objects) and adds the model.
    static (GameObject model, MonsterAnimation anim) Swap(Transform root, string monster, params Transform[] keep)
    {
        foreach (var k in keep) if (k) k.SetParent(root, true);
        foreach (Transform child in root.Cast<Transform>().ToArray())
            if (!child.GetComponent<AudioSource>() && !keep.Contains(child)) Object.DestroyImmediate(child.gameObject);
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(MonsterModelSetup.ModelPath(monster));
        var model = (GameObject)PrefabUtility.InstantiatePrefab(asset, root); model.name = "Monster_" + monster;
        model.transform.localPosition = Vector3.zero; model.transform.localRotation = Quaternion.identity; model.transform.localScale = Vector3.one;
        var animator = model.GetComponent<Animator>(); if (!animator) animator = model.AddComponent<Animator>();
        animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<AnimatorController>(MonsterModelSetup.ControllerPath(monster));
        animator.applyRootMotion = false; animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        foreach (var r in model.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        foreach (var r in model.GetComponentsInChildren<SkinnedMeshRenderer>(true)) r.updateWhenOffscreen = true; // the clips move far from the bind pose
        var anim = root.GetComponent<MonsterAnimation>(); if (!anim) anim = root.gameObject.AddComponent<MonsterAnimation>(); anim.animator = animator;
        return (model, anim);
    }

    static void Anchor(Transform anchor, Vector3 position, float yaw) { anchor.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0)); EditorUtility.SetDirty(anchor); }
    static void CameraAnchor(Transform anchor, BedroomPhaseController phases) { anchor.SetParent(phases.view.transform, false); anchor.localPosition = AttackAnchorLocal; anchor.localRotation = Quaternion.identity; EditorUtility.SetDirty(anchor); }

    static string Door(DoorMonsterEncounter door, BedroomPhaseController phases)
    {
        var (model, anim) = Swap(door.visual, "Ears");
        door.anim = anim; door.head = Bone(model.transform, "head"); CameraAnchor(door.attackAnchor, phases);
        EditorUtility.SetDirty(door); return "door: Ears at " + door.visual.position;
    }

    static string Window(WindowMonsterEncounter window, BedroomPhaseController phases)
    {
        var face = window.faceTarget.transform;
        var (model, anim) = Swap(window.visual, "Eyes", face);
        window.anim = anim; window.head = Bone(model.transform, "head");
        Anchor(window.headPosition, EyesHead, 180); Anchor(window.approachPosition, EyesHead + EyesBack, 180);
        Anchor(window.hiddenPosition, EyesHidden, 180); Anchor(window.retreatPosition, EyesHidden, 180); CameraAnchor(window.attackPosition, phases);
        // The torch target sits on the eyes: placed in the staring pose at the head anchor, then carried by the head bone.
        window.visual.SetPositionAndRotation(window.headPosition.position, window.headPosition.rotation);
        Clip("Eyes", "Eyes_Stare").SampleAnimation(model, 0);
        var eyes = model.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.name.StartsWith("Eye_")).ToArray();
        var center = eyes.Aggregate(Vector3.zero, (s, r) => s + r.bounds.center) / eyes.Length;
        float radius = Mathf.Max(.13f, eyes.Max(r => Vector3.Distance(center, r.bounds.center)) + .03f);
        face.SetParent(window.head, true); face.position = center; face.localScale = Vector3.one; face.rotation = window.head.rotation;
        var sphere = window.faceTarget as SphereCollider; if (sphere) { sphere.center = Vector3.zero; sphere.radius = radius / Mathf.Max(.0001f, face.lossyScale.x); }
        window.visual.SetPositionAndRotation(window.hiddenPosition.position, window.hiddenPosition.rotation);
        EditorUtility.SetDirty(window); EditorUtility.SetDirty(face);
        return "window: Eyes, face target " + center.ToString("F2") + " r " + radius.ToString("F2");
    }

    static string UnderBed(UnderBedMonsterAI ai)
    {
        var root = ai.visualRoot;
        if (PrefabUtility.IsPartOfPrefabInstance(root)) PrefabUtility.UnpackPrefabInstance(PrefabUtility.GetOutermostPrefabInstanceRoot(root), PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        root.localScale = Vector3.one; // no more squash: the clips crawl and rise
        var (model, anim) = Swap(root, "Mouth");
        ai.anim = anim; ai.head = Bone(model.transform, "head");
        var skin = model.GetComponentInChildren<SkinnedMeshRenderer>(true);
        ai.handRenderers = new Renderer[] { skin }; ai.headRenderers = new Renderer[0]; ai.bodyRenderers = new Renderer[0]; ai.legRenderers = new Renderer[0];
        Anchor(ai.hiddenPosition, MouthHidden.at, MouthHidden.yaw); Anchor(ai.emergingPosition, MouthEmerging.at, MouthEmerging.yaw); Anchor(ai.exposedPosition, MouthExposed.at, MouthExposed.yaw);
        // Where the mouth is at the bite frame: the middle of the teeth, in the root's space.
        root.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        Clip("Mouth", "Mouth_Attack").SampleAnimation(model, ai.biteSeconds);
        var mesh = new Mesh(); skin.BakeMesh(mesh, true); int teeth = System.Array.FindIndex(skin.sharedMaterials, m => m && m.name == "Teeth"); if (teeth < 0) teeth = skin.sharedMesh.subMeshCount - 1;
        var verts = mesh.vertices; var idx = mesh.GetIndices(teeth).Distinct().ToArray();
        var mouth = idx.Aggregate(Vector3.zero, (s, i) => s + skin.transform.TransformPoint(verts[i])) / idx.Length; Object.DestroyImmediate(mesh);
        ai.biteMouthOffset = root.InverseTransformPoint(mouth);
        Clip("Mouth", "Mouth_Exposed").SampleAnimation(model, 0);
        root.SetPositionAndRotation(ai.hiddenPosition.position, ai.hiddenPosition.rotation); skin.enabled = false;
        EditorUtility.SetDirty(ai);
        return "under bed: Mouth, bite mouth offset " + ai.biteMouthOffset.ToString("F2") + ", attack " + UnderBedAttackSeconds + " s";
    }

    static AnimationClip Clip(string monster, string name) => AssetDatabase.LoadAllAssetsAtPath(MonsterModelSetup.ModelPath(monster)).OfType<AnimationClip>().First(c => c.name == name);
}
