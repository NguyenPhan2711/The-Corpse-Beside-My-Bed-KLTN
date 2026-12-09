#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Editor-only: exports the night bedroom for Blender (Tools > Bedroom Prototype > Export Room For Blender runs it like a check suite).
// Night 1 from the bed camera: the static room (door and window closed, monsters hidden), the three monsters at their main
// pose as reference meshes, every monster/camera/light anchor, and matching screenshots (retro off, hints off).
// Output: Art/Environment/BedroomExport/ (outside Assets) and Development/Export/.
// Blender coordinates: bx = -ux, by = -uz, bz = uy (metres). That mirrors one axis, so every triangle's winding is reversed.
public sealed class RoomExportProbe : MonoBehaviour
{
    [Serializable] public class Report { public bool finished, passed; public string error; public List<string> checks = new List<string>(); }
    public Report report = new Report();
    public const string ExportFolder = "Art/Environment/BedroomExport/", ShotFolder = "Development/Export/";
    BedroomPhaseController phase; BedroomEncounterDirector director; NightIntroductionController intro; SchedulingTestOverride scheduling;
    Quaternion anchorRotation; bool skipWas, retroWas, hintsWas; bool settingsSaved;
    readonly List<string> skipped = new List<string>();
    readonly List<ShotInfo> shots = new List<ShotInfo>();
    readonly ObjWriter refs = new ObjWriter("Bedroom_Refs");
    Bounds faceBounds; bool faceCaptured;

    IEnumerator Start()
    {
        phase = FindAnyObjectByType<BedroomPhaseController>(); director = phase.corpse.director; intro = phase.introductions;
        var opening = FindAnyObjectByType<MorningOpeningController>(); if (opening) opening.DebugSkipOpening();
        skipWas = intro.debugAutoSkipAllIntroductions; intro.debugAutoSkipAllIntroductions = true; anchorRotation = phase.nightCameraAnchor.rotation;
        retroWas = GameSettings.RetroOn; hintsWas = GameSettings.HintsOn; settingsSaved = true; GameSettings.SetRetro(false); GameSettings.SetHints(false);
        scheduling = SchedulingTestOverride.Configure(director, .35f); director.disableFakeOuts = true;
        Directory.CreateDirectory(ExportFolder); Directory.CreateDirectory(ShotFolder);
        var runner = Run();
        while (true)
        {
            bool more = false; object next = null;
            try { more = runner.MoveNext(); if (more) next = runner.Current; } catch (Exception ex) { report.error = ex.ToString(); break; }
            if (!more) break; yield return next;
        }
        Restore(); report.finished = true; report.passed = string.IsNullOrEmpty(report.error);
    }
    void OnDestroy() => Restore();
    void Restore()
    {
        if (intro) intro.debugAutoSkipAllIntroductions = skipWas;
        if (phase) phase.nightCameraAnchor.rotation = anchorRotation;
        if (settingsSaved) { GameSettings.SetRetro(retroWas); GameSettings.SetHints(hintsWas); settingsSaved = false; }
        if (scheduling) Destroy(scheduling.gameObject); scheduling = null;
    }

    IEnumerator Night(MonoBehaviour only)
    {
        director.door.SetEncountersEnabled(false); director.window.SetEncountersEnabled(false); director.underBed.SetEncountersEnabled(false);
        phase.nightCameraAnchor.rotation = anchorRotation; intro.DebugStartNight(1);
        yield return Wait(() => phase.State == BedroomPhase.NightGameplay, 10);
        director.window.panel.SetOpenAmount(0);
        if (only is DoorMonsterEncounter d) d.SetEncountersEnabled(true); if (only is WindowMonsterEncounter w) w.SetEncountersEnabled(true); if (only is UnderBedMonsterAI u) u.SetEncountersEnabled(true);
    }
    void Aim(Vector3 target) { var a = phase.nightCameraAnchor; a.rotation = Quaternion.LookRotation(target - a.position); }
    IEnumerator Wait(Func<bool> condition, float timeout) { float end = Time.realtimeSinceStartup + timeout; while (!condition() && Time.realtimeSinceStartup < end) yield return null; }
    IEnumerator Seconds(float s) { float end = Time.realtimeSinceStartup + s; while (Time.realtimeSinceStartup < end) yield return null; }

    // Captures the frame, then (same frame, same pose) bakes the reference monster.
    IEnumerator Shot(string file, string state, bool reached, Transform monsterRoot, string refName)
    {
        yield return new WaitForEndOfFrame(); var image = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(ShotFolder + file, image.EncodeToPNG()); Destroy(image);
        shots.Add(new ShotInfo { file = ShotFolder + file, state = state, camera = CameraOf(phase.view) });
        if (monsterRoot) { refs.AddObject(refName, Parts(monsterRoot, null), skipped); if (monsterRoot == director.window.visual) { faceBounds = director.window.faceTarget.bounds; faceCaptured = true; } }
        report.checks.Add((reached ? "SHOT: " : "SHOT (state not reached): ") + file + " | " + state + (refName != null ? " | ref " + refName : ""));
    }

    IEnumerator Run()
    {
        yield return null; yield return null;
        var door = director.door; var win = director.window; var bed = director.underBed;

        // 1. Empty room: the default bed camera, then the static export from this exact state.
        yield return Night(null); yield return Seconds(2.5f);
        yield return Shot("empty_room.png", "Night 1, door and window closed, no monster", phase.State == BedroomPhase.NightGameplay, null, null);
        var bedCamera = CameraOf(phase.view); var lightsInfo = Lights();
        ExportStatic(door, win, bed);

        // 2. Ears listening in the doorway.
        yield return Night(door); yield return Seconds(1);
        yield return Wait(() => door.State == DoorMonsterState.Listening, 60); yield return Seconds(.1f);
        Aim(door.head.position + Vector3.down * .3f); yield return null;
        yield return Shot("ears_listening.png", "door " + door.State, door.State == DoorMonsterState.Listening, door.visual, "REF_Ears_Listening");

        // 3. Eyes staring at headPosition.
        yield return Night(win); yield return Seconds(1);
        yield return Wait(() => win.State == WindowMonsterState.AttackWarning, 60); yield return Seconds(.4f);
        Aim(win.faceTarget.bounds.center + Vector3.down * .3f); yield return null;
        yield return Shot("eyes_stare.png", "window " + win.State, win.State == WindowMonsterState.AttackWarning, win.visual, "REF_Eyes_Stare");

        // 4. Mouth exposed at exposedPosition.
        yield return Night(bed); yield return Seconds(.5f); bed.ForceStartEncounter();
        yield return Wait(() => bed.State == UnderBedState.FullyExposed, 40); yield return Seconds(.3f);
        Aim(bed.head.position); yield return null;
        yield return Shot("mouth_exposed.png", "under bed " + bed.State, bed.State == UnderBedState.FullyExposed, bed.visualRoot, "REF_Mouth_Exposed");
        phase.nightCameraAnchor.rotation = anchorRotation;

        refs.Save(ExportFolder, skipped);
        ExportAnchors(door, win, bed, bedCamera, lightsInfo);
        WriteReadMe();
        report.checks.Add("WROTE: " + string.Join(", ", Directory.GetFiles(ExportFolder).Select(f => Path.GetFileName(f) + " " + (new FileInfo(f).Length / 1024) + " KB")));
        foreach (var s in skipped) report.checks.Add("SKIPPED: " + s);
    }

    // ---------- static room ----------
    void ExportStatic(DoorMonsterEncounter door, WindowMonsterEncounter win, UnderBedMonsterAI bed)
    {
        var excluded = new[] { door.visual, win.visual, bed.visualRoot, phase.bodyModel }.Where(t => t).ToArray();
        var obj = new ObjWriter("Bedroom_Static"); var used = new Dictionary<string, int>(); int count = 0;
        foreach (var r in FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
        {
            if (!(r is MeshRenderer || r is SkinnedMeshRenderer)) continue;
            if (!r.enabled || !r.gameObject.activeInHierarchy || r.forceRenderingOff || r.shadowCastingMode == ShadowCastingMode.ShadowsOnly) continue;
            if (r.gameObject.layer == 5 || r.GetComponentInParent<Canvas>() || r.GetComponent<TMPro.TMP_Text>()) continue;
            if (excluded.Any(t => r.transform.IsChildOf(t))) continue;
            string name = HierarchyPath(r.transform).Replace(' ', '_');
            used.TryGetValue(name, out int n); used[name] = n + 1; if (n > 0) name += "#" + (n + 1);
            if (obj.AddObject(name, Parts(r.transform, r), skipped)) count++;
        }
        obj.Save(ExportFolder, skipped);
        report.checks.Add("STATIC: " + count + " objects, " + obj.VertexCount + " vertices");
    }

    // One part per renderer: skinned meshes baked in their current pose; with only set, just that renderer.
    List<Part> Parts(Transform root, Renderer only)
    {
        var parts = new List<Part>();
        foreach (var r in only ? new[] { only } : root.GetComponentsInChildren<Renderer>(false))
        {
            if (!r.enabled || r.forceRenderingOff) continue;
            if (r is SkinnedMeshRenderer s)
            {
                if (!s.sharedMesh) continue; var baked = new Mesh(); s.BakeMesh(baked, true);
                parts.Add(new Part { mesh = baked, owned = true, matrix = Matrix4x4.TRS(s.transform.position, s.transform.rotation, Vector3.one), materials = s.sharedMaterials, label = HierarchyPath(s.transform) });
            }
            else if (r is MeshRenderer m)
            {
                var filter = m.GetComponent<MeshFilter>(); if (!filter || !filter.sharedMesh) { skipped.Add(HierarchyPath(m.transform) + ": no mesh"); continue; }
                parts.Add(new Part { mesh = filter.sharedMesh, matrix = m.transform.localToWorldMatrix, materials = m.sharedMaterials, label = HierarchyPath(m.transform) });
            }
        }
        return parts;
    }

    // ---------- anchors ----------
    void ExportAnchors(DoorMonsterEncounter door, WindowMonsterEncounter win, UnderBedMonsterAI bed, CameraInfo bedCamera, LightInfo[] lights)
    {
        var root = new Root
        {
            unityVersion = Application.unityVersion, exportedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm"),
            coordinateRule = "Blender = (-unity.x, -unity.z, unity.y), metres. Mirrors one axis: triangle winding reversed in the OBJ files. Directions use the same mapping.",
            bedCamera = bedCamera,
            blanketCamera = new CameraInfo { transform = bedCamera.transform, verticalFov = bedCamera.verticalFov, nearClip = bedCamera.nearClip, farClip = bedCamera.farClip, renderAspect = bedCamera.renderAspect, renderWidth = bedCamera.renderWidth, renderHeight = bedCamera.renderHeight, note = "Same pose as the bed camera: the blanket is a screen overlay, the camera does not move." },
            screenshots = shots.ToArray(), lights = lights
        };
        bedCamera.note = "Bed camera at rest (nightCameraAnchor, no look offset). Each screenshot lists the exact camera it used.";
        // Door: swing direction measured by turning the hinge half way, then restoring it.
        var cfg = door.nightConfigs[0]; var hinge = door.hinge; var closed = hinge.localRotation; var handleClosed = door.handle.position;
        hinge.localRotation = closed * Quaternion.Euler(0, cfg.openingAngle * .5f, 0); var handleOpen = door.handle.position; hinge.localRotation = closed;
        var swing = (handleOpen - handleClosed).normalized;
        root.door = new DoorInfo
        {
            transforms = Xfs(("hinge", door.hinge), ("handle", door.handle), ("visual", door.visual), ("head", door.head), ("distantAnchor", door.distantAnchor), ("outsideAnchor", door.outsideAnchor), ("doorwayAnchor", door.doorwayAnchor), ("attackAnchor", door.attackAnchor)),
            openingAngleByNight = door.nightConfigs.Select(c => c.openingAngle).ToArray(), swingSign = Mathf.Sign(cfg.openingAngle),
            handleSwingDirectionUnity = V(swing), handleSwingDirectionBlender = V(B(swing)),
            note = "Open = hinge.localRotation = closed * Euler(0, openingAngle * SmoothStep(amount), 0) about the hinge's local Y. The handle moves along handleSwingDirection when it opens (" + (swing.z < 0 ? "out into the hallway, -Z in Unity" : "into the room, +Z in Unity") + "). attackAnchor is a child of the camera."
        };
        var face = faceCaptured ? faceBounds : win.faceTarget.bounds; var sphere = win.faceTarget as SphereCollider;
        root.window = new WindowInfo
        {
            transforms = Xfs(("visual", win.visual), ("head", win.head), ("hiddenPosition", win.hiddenPosition), ("approachPosition", win.approachPosition), ("headPosition", win.headPosition), ("attackPosition", win.attackPosition), ("retreatPosition", win.retreatPosition), ("panelHinge", win.panel.hinge), ("faceTarget", win.faceTarget.transform)),
            openingAngle = win.panel.openingAngle,
            faceTargetBoundsCenterUnity = V(face.center), faceTargetBoundsSizeUnity = V(face.size), faceTargetBoundsCenterBlender = V(B(face.center)), faceTargetBoundsSizeBlender = V(new Vector3(face.size.x, face.size.z, face.size.y)),
            faceTargetSphereRadiusWorld = sphere ? sphere.radius * sphere.transform.lossyScale.x : 0,
            note = "upperChest is no longer used (the clips pose the body). faceTarget rides on the head bone; its bounds are taken in the eyes_stare.png frame (staring pose). Panel open = closed * Euler(0, openingAngle * SmoothStep(amount), 0)."
        };
        root.underBed = new UnderBedInfo
        {
            transforms = Xfs(("visualRoot", bed.visualRoot), ("head", bed.head), ("hiddenPosition", bed.hiddenPosition), ("emergingPosition", bed.emergingPosition), ("exposedPosition", bed.exposedPosition), ("attackPosition", bed.attackPosition)),
            biteMouthOffset = V(bed.biteMouthOffset), biteSeconds = bed.biteSeconds, biteDistance = bed.biteDistance,
            note = "attackPosition is unused since T10: at the bite the root snaps to face the camera with the mouth biteDistance in front of it (biteMouthOffset is the mouth in visualRoot space at frame 11)."
        };
        root.monsterModels = new[] { Model("Ears", door.visual), Model("Eyes", win.visual), Model("Mouth", bed.visualRoot) };
        File.WriteAllText(ExportFolder + "Bedroom_Anchors.json", JsonUtility.ToJson(root, true));
    }
    ModelInfo Model(string monster, Transform visual)
    {
        var animator = visual.GetComponentInChildren<Animator>(true); var t = animator ? animator.transform : visual;
        string fbx = "Assets/BedroomPrototype/Characters/Monsters/Monster_" + monster + ".fbx"; var importer = AssetImporter.GetAtPath(fbx) as ModelImporter;
        return new ModelInfo
        {
            monster = monster, path = HierarchyPath(t), parentPath = t.parent ? HierarchyPath(t.parent) : "", fbx = fbx,
            localPosition = V(t.localPosition), localRotationXYZW = Q(t.localRotation), localScale = V(t.localScale),
            fbxGlobalScale = importer ? importer.globalScale : 0, fbxUseFileScale = importer && importer.useFileScale, fbxFileScale = importer ? importer.fileScale : 0
        };
    }
    LightInfo[] Lights()
    {
        var list = new List<LightInfo>();
        var threat = FindAnyObjectByType<NightThreatLights>(); if (threat && threat.moonlight.light) list.Add(LightOf("moonlight", threat.moonlight.light));
        var torch = FindAnyObjectByType<NightFlashlightController>(); if (torch && torch.lamp) list.Add(LightOf("torch", torch.lamp));
        return list.ToArray();
    }
    LightInfo LightOf(string role, Light l) => new LightInfo { role = role, transform = Xf(role, l.transform), type = l.type.ToString(), intensity = l.intensity, range = l.range, spotAngle = l.spotAngle, innerSpotAngle = l.innerSpotAngle, colorRGB = new[] { l.color.r, l.color.g, l.color.b }, enabledAtExport = l.isActiveAndEnabled };
    CameraInfo CameraOf(Camera c) => new CameraInfo { transform = Xf("view", c.transform), verticalFov = c.fieldOfView, nearClip = c.nearClipPlane, farClip = c.farClipPlane, renderAspect = (float)Screen.width / Screen.height, renderWidth = Screen.width, renderHeight = Screen.height };

    void WriteReadMe()
    {
        var sb = new StringBuilder();
        sb.AppendLine("Bedroom export for Blender (from Unity " + Application.unityVersion + ", " + DateTime.Now.ToString("yyyy-MM-dd HH:mm") + ")");
        sb.AppendLine("Made by Tools > Bedroom Prototype > Export Room For Blender (RoomExportProbe, Night 1 in play mode).");
        sb.AppendLine();
        sb.AppendLine("Coordinates: Blender (x, y, z) = (-unity.x, -unity.z, unity.y), metres. Vertices and normals are already converted.");
        sb.AppendLine("This mirrors one axis, so every triangle's winding is reversed. Import with Forward = Y, Up = Z (no extra rotation), scale 1.");
        sb.AppendLine("Unity +Z (forward) becomes Blender -Y; Unity +Y (up) becomes Blender +Z.");
        sb.AppendLine();
        sb.AppendLine("Bedroom_Static.obj/.mtl  every visible mesh of the night bedroom (door and window closed, corpse in its Night 1 pose, skinned meshes baked).");
        sb.AppendLine("                         One object per GameObject, named by hierarchy path (spaces -> _, repeats get #2). Kd = base color, map_Kd = absolute texture path.");
        sb.AppendLine("                         Left out: monsters, the player body, UI/canvas and TextMeshPro text, particles, lights.");
        sb.AppendLine("Bedroom_Refs.obj/.mtl    REF_Ears_Listening, REF_Eyes_Stare, REF_Mouth_Exposed baked in game at those states, the same frame as their screenshot.");
        sb.AppendLine("Bedroom_Anchors.json     cameras (bed, blanket, and the exact camera of every screenshot), door/window/under-bed anchors, monster model instances, lights.");
        sb.AppendLine("Screenshots              Development/Export/*.png, retro OFF, hints OFF, " + Screen.width + "x" + Screen.height + ".");
        sb.AppendLine("                         empty_room.png uses the bed camera at rest; the monster shots aim at the monster (see screenshots[] in the JSON).");
        sb.AppendLine();
        sb.AppendLine("Notes:");
        sb.AppendLine("- In ears_listening.png the door is open and in eyes_stare.png the window is open; the static OBJ has both closed (open angles are in the JSON).");
        sb.AppendLine("- The window faceTarget bounds in the JSON are from the eyes_stare.png frame; the faceTarget transform entry is read at the end of the run (hidden pose).");
        sb.AppendLine("- Live transforms (door visual/head, window visual/head/faceTarget, under-bed visualRoot/head) are where each monster was at the end of the run; use the anchors, the REFs and the screenshot cameras to line things up.");
        sb.AppendLine("- Kd is the material color as Unity stores it (sRGB); textures keep their own colour space.");
        sb.AppendLine();
        sb.AppendLine("Skipped: " + (skipped.Count == 0 ? "nothing" : ""));
        foreach (var s in skipped) sb.AppendLine("- " + s);
        File.WriteAllText(ExportFolder + "ReadMe.txt", sb.ToString());
    }

    // ---------- helpers ----------
    static string HierarchyPath(Transform t) { var names = new List<string>(); for (var c = t; c; c = c.parent) names.Insert(0, c.name); return string.Join("/", names); }
    public static Vector3 B(Vector3 u) => new Vector3(-u.x, -u.z, u.y);
    static float[] V(Vector3 v) => new[] { v.x, v.y, v.z };
    static float[] Q(Quaternion q) => new[] { q.x, q.y, q.z, q.w };
    static XfInfo Xf(string name, Transform t) => t ? new XfInfo
    {
        name = name, path = HierarchyPath(t), unityPosition = V(t.position), unityRotationXYZW = Q(t.rotation), unityLossyScale = V(t.lossyScale),
        blenderPosition = V(B(t.position)), blenderForward = V(B(t.forward)), blenderUp = V(B(t.up))
    } : new XfInfo { name = name, path = "(none)" };
    static XfInfo[] Xfs(params (string name, Transform t)[] list) => list.Select(e => Xf(e.name, e.t)).ToArray();

    [Serializable] public class XfInfo { public string name, path; public float[] unityPosition, unityRotationXYZW, unityLossyScale, blenderPosition, blenderForward, blenderUp; }
    [Serializable] public class CameraInfo { public XfInfo transform; public float verticalFov, nearClip, farClip, renderAspect; public int renderWidth, renderHeight; public string note; }
    [Serializable] public class ShotInfo { public string file, state; public CameraInfo camera; }
    [Serializable] public class DoorInfo { public XfInfo[] transforms; public float[] openingAngleByNight; public float swingSign; public float[] handleSwingDirectionUnity, handleSwingDirectionBlender; public string note; }
    [Serializable] public class WindowInfo { public XfInfo[] transforms; public float openingAngle; public float[] faceTargetBoundsCenterUnity, faceTargetBoundsSizeUnity, faceTargetBoundsCenterBlender, faceTargetBoundsSizeBlender; public float faceTargetSphereRadiusWorld; public string note; }
    [Serializable] public class UnderBedInfo { public XfInfo[] transforms; public float[] biteMouthOffset; public float biteSeconds, biteDistance; public string note; }
    [Serializable] public class ModelInfo { public string monster, path, parentPath, fbx; public float[] localPosition, localRotationXYZW, localScale; public float fbxGlobalScale, fbxFileScale; public bool fbxUseFileScale; }
    [Serializable] public class LightInfo { public string role; public XfInfo transform; public string type; public float intensity, range, spotAngle, innerSpotAngle; public float[] colorRGB; public bool enabledAtExport; }
    [Serializable] public class Root { public string unityVersion, exportedAt, coordinateRule; public CameraInfo bedCamera, blanketCamera; public ShotInfo[] screenshots; public DoorInfo door; public WindowInfo window; public UnderBedInfo underBed; public ModelInfo[] monsterModels; public LightInfo[] lights; }

    public sealed class Part { public Mesh mesh; public bool owned; public Matrix4x4 matrix; public Material[] materials; public string label; }

    // Wavefront OBJ + MTL, written already in Blender coordinates with reversed winding.
    public sealed class ObjWriter
    {
        static readonly CultureInfo C = CultureInfo.InvariantCulture;
        readonly string fileName; readonly StringBuilder sb = new StringBuilder(); readonly Dictionary<Material, string> materials = new Dictionary<Material, string>();
        int vBase = 1, tBase = 1, nBase = 1; public int VertexCount => vBase - 1;
        public ObjWriter(string fileName) { this.fileName = fileName; sb.AppendLine("# " + fileName + " - exported from Unity. Blender coords: (-x, -z, y), winding reversed."); sb.AppendLine("mtllib " + fileName + ".mtl"); }
        static string F(float f) => f.ToString("0.######", C);

        public bool AddObject(string name, List<Part> parts, List<string> skipped = null)
        {
            bool any = false; var body = new StringBuilder();
            foreach (var p in parts)
            {
                try { if (Write(body, p)) any = true; else skipped?.Add(p.label + ": no triangles"); }
                catch (Exception ex) { skipped?.Add(p.label + ": " + ex.Message); }
                finally { if (p.owned) UnityEngine.Object.Destroy(p.mesh); }
            }
            if (any) { sb.AppendLine("o " + name); sb.Append(body); }
            return any;
        }

        bool Write(StringBuilder o, Part p)
        {
            if (!Read(p.mesh, out var verts, out var normals, out var uvs, out var subs)) return false;
            var m = p.matrix; var nm = m.inverse.transpose; bool hasN = normals != null && normals.Length == verts.Length, hasT = uvs != null && uvs.Length == verts.Length;
            foreach (var v in verts) { var b = B(m.MultiplyPoint3x4(v)); o.Append("v ").Append(F(b.x)).Append(' ').Append(F(b.y)).Append(' ').Append(F(b.z)).Append('\n'); }
            if (hasT) foreach (var t in uvs) o.Append("vt ").Append(F(t.x)).Append(' ').Append(F(t.y)).Append('\n');
            if (hasN) foreach (var n in normals) { var b = B(nm.MultiplyVector(n).normalized); o.Append("vn ").Append(F(b.x)).Append(' ').Append(F(b.y)).Append(' ').Append(F(b.z)).Append('\n'); }
            bool any = false;
            for (int s = 0; s < subs.Count; s++)
            {
                var tris = subs[s]; if (tris == null || tris.Length < 3) continue; any = true;
                var mat = p.materials != null && p.materials.Length > 0 ? p.materials[Mathf.Min(s, p.materials.Length - 1)] : null;
                o.Append("usemtl ").Append(MaterialName(mat)).Append('\n');
                for (int i = 0; i + 2 < tris.Length; i += 3)
                {
                    o.Append('f'); // reversed winding: a, c, b
                    foreach (int k in new[] { tris[i], tris[i + 2], tris[i + 1] })
                    {
                        o.Append(' ').Append(vBase + k);
                        if (hasT || hasN) { o.Append('/'); if (hasT) o.Append(tBase + k); if (hasN) o.Append('/').Append(nBase + k); }
                    }
                    o.Append('\n');
                }
            }
            vBase += verts.Length; if (hasT) tBase += verts.Length; if (hasN) nBase += verts.Length;
            return any;
        }

        // Readable meshes directly; others through the read-only mesh data (works for non-readable meshes in the Editor).
        static bool Read(Mesh mesh, out Vector3[] verts, out Vector3[] normals, out Vector2[] uvs, out List<int[]> subs)
        {
            subs = new List<int[]>();
            if (mesh.isReadable)
            {
                verts = mesh.vertices; normals = mesh.normals; uvs = mesh.uv;
                for (int s = 0; s < mesh.subMeshCount; s++) subs.Add(mesh.GetTopology(s) == MeshTopology.Triangles ? mesh.GetTriangles(s) : null);
                return verts.Length > 0;
            }
            using (var all = Mesh.AcquireReadOnlyMeshData(mesh))
            {
                var d = all[0];
                using (var v = new NativeArray<Vector3>(d.vertexCount, Allocator.Temp)) { d.GetVertices(v); verts = v.ToArray(); }
                normals = null; uvs = null;
                if (d.HasVertexAttribute(VertexAttribute.Normal)) using (var n = new NativeArray<Vector3>(d.vertexCount, Allocator.Temp)) { d.GetNormals(n); normals = n.ToArray(); }
                if (d.HasVertexAttribute(VertexAttribute.TexCoord0)) using (var t = new NativeArray<Vector2>(d.vertexCount, Allocator.Temp)) { d.GetUVs(0, t); uvs = t.ToArray(); }
                for (int s = 0; s < d.subMeshCount; s++)
                {
                    var sm = d.GetSubMesh(s); if (sm.topology != MeshTopology.Triangles) { subs.Add(null); continue; }
                    using (var idx = new NativeArray<int>(sm.indexCount, Allocator.Temp)) { d.GetIndices(idx, s); subs.Add(idx.ToArray()); }
                }
            }
            return verts.Length > 0;
        }

        string MaterialName(Material mat)
        {
            if (!mat) return "None";
            if (materials.TryGetValue(mat, out var n)) return n;
            string baseName = new string(mat.name.Select(ch => char.IsLetterOrDigit(ch) || ch == '_' || ch == '-' || ch == '.' ? ch : '_').ToArray()); n = baseName; int i = 2;
            while (materials.ContainsValue(n)) n = baseName + "_" + i++;
            materials[mat] = n; return n;
        }

        public void Save(string folder, List<string> skipped)
        {
            File.WriteAllText(folder + fileName + ".obj", sb.ToString());
            var mtl = new StringBuilder(); mtl.AppendLine("# " + fileName + " materials (Kd = base color as stored in Unity, map_Kd = absolute path)");
            mtl.AppendLine("newmtl None").AppendLine("Kd 0.8 0.8 0.8");
            foreach (var kv in materials)
            {
                var mat = kv.Key; mtl.AppendLine().AppendLine("newmtl " + kv.Value);
                var color = mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor") : mat.HasProperty("_Color") ? mat.GetColor("_Color") : Color.white;
                mtl.AppendLine("Kd " + F(color.r) + " " + F(color.g) + " " + F(color.b));
                if (color.a < .999f) mtl.AppendLine("d " + F(color.a));
                var tex = mat.HasProperty("_BaseMap") ? mat.GetTexture("_BaseMap") : mat.HasProperty("_MainTex") ? mat.GetTexture("_MainTex") : null;
                if (tex)
                {
                    string asset = AssetDatabase.GetAssetPath(tex);
                    if (!string.IsNullOrEmpty(asset) && (asset.StartsWith("Assets/") || asset.StartsWith("Packages/")) && File.Exists(System.IO.Path.GetFullPath(asset))) mtl.AppendLine("map_Kd " + System.IO.Path.GetFullPath(asset).Replace('\\', '/'));
                    else skipped.Add(fileName + ".mtl " + kv.Value + ": texture '" + tex.name + "' is not a file (" + (string.IsNullOrEmpty(asset) ? "runtime" : asset) + "), Kd only");
                }
            }
            File.WriteAllText(folder + fileName + ".mtl", mtl.ToString());
        }
    }
}
#endif
