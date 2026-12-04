using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Puts the stained-glass corpse (Art/Characters/Corpse.blend -> CorpseGlass.fbx) on the bed in place of the old corpse
// visuals and wires it into CorpseEncounterController and CorpseGlassReveal. Safe to run again.
// - CorpseGlass.fbx: the protagonist's rig (lying, hands on the chest), a stained-glass shell with the face cut out and
//   12 face-mask pieces parented to the head bone.
// - "CorpseFace": a SkinnedMeshRenderer using the PLAYER's own Protagonist mesh on the corpse's bones, in grey skin. It is
//   what shows once the mask breaks, and it keeps CorpseGlassReveal.SharedFacialIdentity true (same mesh as the player).
public static class CorpseGlassSetup
{
    const string Folder = "Assets/BedroomPrototype/Characters/Corpse/";
    const string Model = Folder + "CorpseGlass.fbx", ProtagonistModel = "Assets/BedroomPrototype/Characters/Protagonist/Protagonist.fbx";
    // Where the old corpse lay: pelvis above this point, head towards +z, face up; its back rests on the blanket.
    static readonly Vector3 PelvisTarget = new Vector3(-1.825f, 0, .262f);
    const float BackRestY = .70f;

    [MenuItem("Tools/Bedroom Prototype/Set Up Stained-Glass Corpse")]
    public static string Apply()
    {
        var log = new System.Text.StringBuilder();
        Import(log);
        var glass = Lit("Corpse_Glass", "CorpseGlass_Albedo", "CorpseGlass_MetalSmooth", "CorpseGlass_Emission", .3f, false);
        var rot = Lit("Corpse_GlassRot", "CorpseGlassRot_Albedo", "CorpseGlassRot_MetalSmooth", "CorpseGlassRot_Emission", .3f, false);
        var mask = Lit("Corpse_FaceGlass", "CorpseGlass_Albedo", "CorpseGlass_MetalSmooth", "CorpseGlass_Emission", .3f, false);
        var cracked = Lit("Corpse_FaceGlassCracked", "CorpseGlassCracked_Albedo", "CorpseGlass_MetalSmooth", "CorpseGlass_Emission", .3f, false);
        var fade = Lit("Corpse_FaceGlassFade", "CorpseGlassCracked_Albedo", "CorpseGlass_MetalSmooth", "CorpseGlass_Emission", .3f, true);
        var skin = Lit("Corpse_SkinGrey", "Corpse_SkinGrey", null, null, 0, false); skin.SetFloat("_Smoothness", .25f);
        var flyMat = FlyMaterial();
        AssetDatabase.SaveAssets();

        var c = Object.FindAnyObjectByType<CorpseEncounterController>();
        if (!c) return log.Append("no CorpseEncounterController in the open scene").ToString();
        var body = c.bodyRoot; var reveal = c.reveal;
        var outer = PrefabUtility.GetOutermostPrefabInstanceRoot(body.gameObject);
        if (outer) { PrefabUtility.UnpackPrefabInstance(outer, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction); log.AppendLine("unpacked " + outer.name); }

        // Old visuals out (the controller, the reveal, the fill light and the look-closer focus stay).
        foreach (var path in new[] { "MaleModel", "VisualModel", "CorpseGlass" }) { var t = body.Find(path); if (t) { Object.DestroyImmediate(t.gameObject); log.AppendLine("removed CorpseBody/" + path); } }
        foreach (var path in new[] { "StainedGlassShell", "GlassFragments" }) { var t = c.transform.Find(path); if (t) { Object.DestroyImmediate(t.gameObject); log.AppendLine("removed " + path); } }
        var blanket = body.Find("Blanket over legs (Visual)"); if (blanket && blanket.gameObject.activeSelf) { blanket.gameObject.SetActive(false); log.AppendLine("hid the blanket over the legs (the rotting legs and flies show)"); }
        var oldFlies = body.Find("Flies"); if (oldFlies) Object.DestroyImmediate(oldFlies.gameObject);

        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Model), body);
        model.name = "CorpseGlass";
        var bones = new Dictionary<string, Transform>(); foreach (var t in model.GetComponentsInChildren<Transform>(true)) if (!bones.ContainsKey(t.name)) bones[t.name] = t;
        var shell = model.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(s => s.name == "GlassShell");

        // Orient: pelvis -> head along +z, chest (where the hands lie) facing up.
        Vector3 Along() => (bones["head"].position - bones["pelvis"].position).normalized;
        Vector3 Up() => Vector3.ProjectOnPlane((bones["hand_R"].position + bones["hand_L"].position) * .5f - bones["spine03"].position, Along()).normalized;
        var fix = Quaternion.LookRotation(Vector3.forward, Vector3.up) * Quaternion.Inverse(Quaternion.LookRotation(Along(), Up()));
        model.transform.rotation = fix * model.transform.rotation;
        // Position: pelvis over the old spot, the back of the glass resting on the blanket.
        model.transform.position += new Vector3(PelvisTarget.x - bones["pelvis"].position.x, 0, PelvisTarget.z - bones["pelvis"].position.z);
        float lowest = BakedBounds(shell).min.y; model.transform.position += Vector3.up * (BackRestY - lowest);

        shell.sharedMaterials = new[] { glass, rot }; shell.updateWhenOffscreen = false;
        var pieces = model.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.name.StartsWith("FaceGlass_")).OrderBy(r => r.name).ToArray();
        foreach (var p in pieces) { p.sharedMaterial = mask; p.shadowCastingMode = ShadowCastingMode.Off; }

        // The grey face: the player's own mesh on the corpse's bones.
        var protagonist = AssetDatabase.LoadAssetAtPath<GameObject>(ProtagonistModel).GetComponentsInChildren<SkinnedMeshRenderer>(true).First(s => s.name == "Protagonist");
        var faceGo = new GameObject("CorpseFace (protagonist mesh)"); faceGo.transform.SetParent(model.transform, false);
        var identity = faceGo.AddComponent<SkinnedMeshRenderer>();
        identity.sharedMesh = protagonist.sharedMesh; identity.bones = protagonist.bones.Select(b => bones[b.name]).ToArray(); identity.rootBone = bones[protagonist.rootBone.name];
        identity.sharedMaterials = Enumerable.Repeat(skin, protagonist.sharedMesh.subMeshCount).ToArray(); identity.shadowCastingMode = ShadowCastingMode.Off;
        var shellB = BakedBounds(shell); var faceB = BakedBounds(identity);
        log.AppendLine($"shell bounds {shellB.min:F3}..{shellB.max:F3}; protagonist-mesh face bounds {faceB.min:F3}..{faceB.max:F3} (should sit just inside the shell)");

        // Wire the existing scripts.
        Undo.RecordObject(c, "corpse"); c.head = bones["head"]; c.reachingArm = bones["upperarm_R"];
        Undo.RecordObject(reveal, "reveal");
        reveal.sourceGlass = new SkinnedMeshRenderer[0]; reveal.fragmentRoot = bones["head"]; reveal.face = bones["head"]; reveal.fragments = pieces;
        reveal.corpseIdentity = identity; reveal.crackedMaterial = cracked; reveal.fadeMaterial = fade;
        reveal.night2RemovedPieces = 0; reveal.night3RemovedPieces = 0; reveal.piecesLostOnFracture = 0;
        var player = Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsInactive.Include).FirstOrDefault(s => s.name == "Protagonist" && s.sharedMesh == protagonist.sharedMesh && !s.transform.IsChildOf(c.transform));
        if (player) reveal.playerIdentity = player;
        EditorUtility.SetDirty(c); EditorUtility.SetDirty(reveal);
        log.AppendLine($"head={c.head.name} arm={c.reachingArm.name} fragments={pieces.Length} identity shared={reveal.SharedFacialIdentity} player={(player ? AnimationUtility.CalculateTransformPath(player.transform, null) : "none")}");

        // Flies circling the lower legs.
        var legs = (bones["calf_L"].position + bones["calf_R"].position + bones["foot_L"].position + bones["foot_R"].position) * .25f + Vector3.up * .06f;
        var flies = new GameObject("Flies"); flies.transform.SetParent(body, false); flies.transform.position = legs; flies.transform.rotation = Quaternion.identity;
        BuildFlies(flies, flyMat);
        log.AppendLine($"flies at {legs:F3}");

        EditorSceneManager.MarkSceneDirty(c.gameObject.scene); EditorSceneManager.SaveScene(c.gameObject.scene);
        return log.ToString();
    }

    static Bounds BakedBounds(SkinnedMeshRenderer r)
    {
        var mesh = new Mesh(); r.BakeMesh(mesh, true); var m = r.transform.localToWorldMatrix;
        var b = new Bounds(m.MultiplyPoint3x4(mesh.vertices[0]), Vector3.zero); foreach (var v in mesh.vertices) b.Encapsulate(m.MultiplyPoint3x4(v));
        Object.DestroyImmediate(mesh); return b;
    }

    static void Import(System.Text.StringBuilder log)
    {
        var mi = (ModelImporter)AssetImporter.GetAtPath(Model);
        // Same axis handling as Protagonist.fbx, so the player mesh's bind poses match the corpse bones exactly.
        if (mi.animationType != ModelImporterAnimationType.Generic || mi.bakeAxisConversion || mi.materialImportMode != ModelImporterMaterialImportMode.None || mi.importAnimation)
        {
            mi.animationType = ModelImporterAnimationType.Generic; mi.avatarSetup = ModelImporterAvatarSetup.NoAvatar; mi.bakeAxisConversion = false;
            mi.materialImportMode = ModelImporterMaterialImportMode.None; mi.importAnimation = false; mi.importBlendShapes = false; mi.importCameras = false; mi.importLights = false;
            mi.SaveAndReimport(); log.AppendLine("model import settings (Generic: the lying rest pose is not a T-pose, so no Humanoid avatar)");
        }
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Folder.TrimEnd('/') }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid); var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            bool data = path.Contains("MetalSmooth");
            ti.textureType = TextureImporterType.Default; ti.sRGBTexture = !data; ti.filterMode = FilterMode.Point; ti.mipmapEnabled = true; ti.anisoLevel = 0;
            ti.textureCompression = TextureImporterCompression.CompressedHQ; ti.alphaSource = data ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            ti.SaveAndReimport();
        }
    }

    static Texture2D Tex(string name) => string.IsNullOrEmpty(name) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + name + ".png");

    // URP Lit glass: glossy (smoothness from the map's alpha: glass high, lead low), a faint self-glow that does not
    // feed GI, so it shows in the dark without lighting the room.
    static Material Lit(string name, string albedo, string metalSmooth, string emission, float glow, bool transparent)
    {
        string path = Folder + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        m.SetTexture("_BaseMap", Tex(albedo)); m.SetColor("_BaseColor", Color.white); m.SetFloat("_Metallic", 0);
        var ms = Tex(metalSmooth);
        if (ms) { m.SetTexture("_MetallicGlossMap", ms); m.EnableKeyword("_METALLICSPECGLOSSMAP"); m.SetFloat("_Smoothness", 1); m.SetFloat("_SmoothnessTextureChannel", 0); }
        else { m.SetTexture("_MetallicGlossMap", null); m.DisableKeyword("_METALLICSPECGLOSSMAP"); }
        var em = Tex(emission);
        if (em && glow > 0) { m.SetTexture("_EmissionMap", em); m.SetColor("_EmissionColor", Color.white * glow); m.EnableKeyword("_EMISSION"); }
        else { m.SetColor("_EmissionColor", Color.black); m.DisableKeyword("_EMISSION"); }
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
        if (transparent)
        {
            m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0); m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One); m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha); m.SetFloat("_ZWrite", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = (int)RenderQueue.Transparent;
        }
        EditorUtility.SetDirty(m); return m;
    }

    static Material FlyMaterial()
    {
        string path = Folder + "Corpse_Fly.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")); AssetDatabase.CreateAsset(m, path); }
        m.SetColor("_BaseColor", new Color(.02f, .02f, .02f, 1)); EditorUtility.SetDirty(m); return m;
    }

    // A few tiny black specks orbiting the lower legs, jittering like flies (PS1 style: hard square specks).
    static void BuildFlies(GameObject go, Material material)
    {
        var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main; main.duration = 5; main.loop = true; main.prewarm = true; main.startLifetime = new ParticleSystem.MinMaxCurve(4, 7);
        main.startSpeed = 0; main.startSize = new ParticleSystem.MinMaxCurve(.006f, .011f); main.startColor = Color.black; main.maxParticles = 9;
        main.simulationSpace = ParticleSystemSimulationSpace.Local; main.scalingMode = ParticleSystemScalingMode.Hierarchy; main.playOnAwake = true;
        var emission = ps.emission; emission.rateOverTime = 1.6f;
        var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = .16f; shape.radiusThickness = .3f;
        var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.Local;
        // Each group of curves must share one mode (here: random between two constants).
        vel.orbitalX = new ParticleSystem.MinMaxCurve(0, 0); vel.orbitalY = new ParticleSystem.MinMaxCurve(1.2f, 2.4f); vel.orbitalZ = new ParticleSystem.MinMaxCurve(0, 0);
        vel.x = new ParticleSystem.MinMaxCurve(0, 0); vel.y = new ParticleSystem.MinMaxCurve(-.02f, .02f); vel.z = new ParticleSystem.MinMaxCurve(0, 0);
        vel.radial = new ParticleSystem.MinMaxCurve(-.02f, .02f);
        var noise = ps.noise; noise.enabled = true; noise.strength = .25f; noise.frequency = 2.5f; noise.scrollSpeed = 1.5f; noise.quality = ParticleSystemNoiseQuality.Low;
        var col = ps.colorOverLifetime; col.enabled = true;
        var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.black, 0), new GradientColorKey(Color.black, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .1f), new GradientAlphaKey(1, .9f), new GradientAlphaKey(0, 1) });
        col.color = g;
        var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = material; r.renderMode = ParticleSystemRenderMode.Billboard; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
        ps.Play();
    }
}
