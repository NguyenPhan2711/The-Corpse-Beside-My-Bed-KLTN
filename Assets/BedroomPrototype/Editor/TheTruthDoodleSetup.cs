using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Puts the paper-doodle Truth (Art/Characters/TheTruth.blend -> TheTruthDoodle.fbx) into TheTruthDesk.prefab in place of
// the grey mannequin visual. Keeps the root, BedroomInteractable, TruthInteractionVolume and FutureLookTarget as they
// are. Safe to run again.
public static class TheTruthDoodleSetup
{
    const string Folder = "Assets/BedroomPrototype/Characters/TheTruth/";
    const string Model = Folder + "TheTruthDoodle.fbx", Prefab = Folder + "TheTruthDesk.prefab";
    const string BodyTex = Folder + "TheTruth_Body.png", FaceTex = Folder + "TheTruth_Faces.png";
    // Desk top is at y 0.82 and its front edge at world z 1.92; the prefab root sits at y 0, rotated 180 so local +z is
    // world -z. The body's front face goes just behind the edge so the legs hang over it.
    static readonly Vector3 SeatLocal = new Vector3(0, .82f, .025f);

    [MenuItem("Tools/Bedroom Prototype/Set Up Truth Doodle")]
    public static string Apply()
    {
        var log = new System.Text.StringBuilder();
        var mi = (ModelImporter)AssetImporter.GetAtPath(Model);
        if (mi.materialImportMode != ModelImporterMaterialImportMode.None || mi.importAnimation || mi.animationType != ModelImporterAnimationType.None || !mi.bakeAxisConversion)
        {
            mi.materialImportMode = ModelImporterMaterialImportMode.None; mi.importAnimation = false; mi.animationType = ModelImporterAnimationType.None;
            mi.bakeAxisConversion = true; mi.importCameras = false; mi.importLights = false; mi.isReadable = false; mi.importBlendShapes = false;
            mi.SaveAndReimport(); log.AppendLine("model import settings");
        }
        foreach (var (path, alpha) in new[] { (BodyTex, false), (FaceTex, true) })
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            ti.textureType = TextureImporterType.Default; ti.sRGBTexture = true; ti.mipmapEnabled = false; ti.filterMode = FilterMode.Point;
            ti.wrapMode = TextureWrapMode.Clamp; ti.textureCompression = TextureImporterCompression.Uncompressed; ti.alphaIsTransparency = alpha;
            ti.alphaSource = alpha ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None; ti.npotScale = TextureImporterNPOTScale.None;
            ti.SaveAndReimport();
        }
        var bodyTex = AssetDatabase.LoadAssetAtPath<Texture2D>(BodyTex); var faceTex = AssetDatabase.LoadAssetAtPath<Texture2D>(FaceTex);

        // Nearly unlit paper: lit (so the flashlight and morning light touch it) but matte, no reflections, and a weak
        // emission copy of its own texture so it stays faintly readable in the dark.
        var paper = Material(Folder + "TheTruth_Paper.mat", "Universal Render Pipeline/Lit", m =>
        {
            m.SetTexture("_BaseMap", bodyTex); m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Smoothness", 0); m.SetFloat("_SpecularHighlights", 0); m.SetFloat("_EnvironmentReflections", 0);
            m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF"); m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            m.SetTexture("_EmissionMap", bodyTex); m.SetColor("_EmissionColor", new Color(.2f, .2f, .2f)); m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        });
        var outline = Material(Folder + "TheTruth_Outline.mat", "Universal Render Pipeline/Unlit", m => m.SetColor("_BaseColor", new Color(.02f, .02f, .025f)));
        var face = Material(Folder + "TheTruth_Face.mat", "Universal Render Pipeline/Unlit", m =>
        {
            m.SetTexture("_BaseMap", faceTex); m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_AlphaClip", 1); m.SetFloat("_Cutoff", .5f); m.EnableKeyword("_ALPHATEST_ON"); m.renderQueue = (int)RenderQueue.AlphaTest;
        });

        var root = PrefabUtility.LoadPrefabContents(Prefab);
        try
        {
            var old = root.transform.Find("TruthBody");
            if (old) { Object.DestroyImmediate(old.gameObject); log.AppendLine("removed TruthBody (mannequin)"); }
            var existing = root.transform.Find("TheTruthDoodle"); if (existing) Object.DestroyImmediate(existing.gameObject);
            var doodle = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Model), root.transform);
            var modelRotation = AssetDatabase.LoadAssetAtPath<GameObject>(Model).transform.localRotation; // the importer's axis fix lives on the model root
            doodle.name = "TheTruthDoodle"; doodle.transform.localPosition = SeatLocal; doodle.transform.localRotation = modelRotation;
            Transform Find(string n) => doodle.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == n);
            // Face the player: the face quad must be in front (local +z of the prefab root) of the body.
            var bodyR = Find("Body").GetComponent<Renderer>(); var faceR = Find("Face").GetComponent<Renderer>();
            if (root.transform.InverseTransformPoint(faceR.bounds.center).z < root.transform.InverseTransformPoint(bodyR.bounds.center).z) doodle.transform.localRotation = Quaternion.Euler(0, 180, 0) * modelRotation;
            bodyR.sharedMaterials = new[] { paper, outline };
            faceR.sharedMaterial = face; faceR.shadowCastingMode = ShadowCastingMode.Off;
            foreach (var n in new[] { "Arm_L", "Arm_R", "Leg_L", "Leg_R" }) { var r = Find(n).GetComponent<Renderer>(); r.sharedMaterial = paper; }
            foreach (var r in doodle.GetComponentsInChildren<Renderer>(true)) { r.lightProbeUsage = LightProbeUsage.BlendProbes; r.reflectionProbeUsage = ReflectionProbeUsage.Off; }
            var anim = doodle.GetComponent<TheTruthDoodleAnimator>(); if (!anim) anim = doodle.AddComponent<TheTruthDoodleAnimator>();
            anim.body = Find("body"); anim.armL = Find("arm_L"); anim.armR = Find("arm_R"); anim.legL = Find("leg_L"); anim.legR = Find("leg_R"); anim.face = faceR;
            var b = new Bounds(bodyR.bounds.center, Vector3.zero); foreach (var r in doodle.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
            log.AppendLine($"doodle rot={doodle.transform.localEulerAngles.y:F0} bounds(local to root) min={root.transform.InverseTransformPoint(b.min):F3} max={root.transform.InverseTransformPoint(b.max):F3} size={b.size:F3}");
            log.AppendLine($"bones: body={anim.body != null} arms={anim.armL != null}/{anim.armR != null} legs={anim.legL != null}/{anim.legR != null}");
            PrefabUtility.SaveAsPrefabAsset(root, Prefab);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        return log.ToString();
    }

    static Material Material(string path, string shader, System.Action<Material> setup)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, path); }
        else if (m.shader.name != shader) m.shader = Shader.Find(shader);
        setup(m); EditorUtility.SetDirty(m); AssetDatabase.SaveAssets(); return m;
    }
}
