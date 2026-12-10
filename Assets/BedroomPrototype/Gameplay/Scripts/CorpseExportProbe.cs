#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Editor-only: exports the corpse rig for Blender (Tools > Bedroom Prototype > Export Corpse Rig For Blender runs it like a check suite).
// Play mode, Night 1 (bone pose snapshot for comparison), then Night 3 with the corpse Dormant (the pose players see): every Transform
// from StainedGlassFigurePlaceholder down, the model asset, renderers, the encounter's references and the bed camera of the T17
// recordings (no drop and full drop). Writes Art/Environment/BedroomExport/Bedroom_Corpse.json and Bedroom_Corpse_Pose.obj/.mtl.
// Same Blender rule as T11 (RoomExportProbe): bx = -ux, by = -uz, bz = uy; the OBJ has reversed winding. Files only.
public sealed class CorpseExportProbe : MonoBehaviour
{
    [Serializable] public class Report { public bool finished, passed; public string error; public List<string> checks = new List<string>(); }
    public Report report = new Report();
    const string Folder = RoomExportProbe.ExportFolder, Fbx = "Assets/BedroomPrototype/Characters/Corpse/CorpseGlass.fbx";
    BedroomPhaseController phase; BedroomEncounterDirector director; NightIntroductionController intro; CorpseEncounterController corpse; CorpseGlassReveal reveal;
    Quaternion anchorRotation; bool skipWas;
    readonly List<string> skipped = new List<string>();

    IEnumerator Start()
    {
        phase = FindAnyObjectByType<BedroomPhaseController>(); director = phase.corpse.director; intro = phase.introductions; corpse = phase.corpse; reveal = corpse.reveal;
        var opening = FindAnyObjectByType<MorningOpeningController>(); if (opening) opening.DebugSkipOpening();
        skipWas = intro.debugAutoSkipAllIntroductions; intro.debugAutoSkipAllIntroductions = true; anchorRotation = phase.nightCameraAnchor.rotation;
        director.disableFakeOuts = true; director.automaticScheduling = false; Directory.CreateDirectory(Folder);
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
    }
    void Check(bool ok, string label) { report.checks.Add((ok ? "PASS: " : "FAIL: ") + label); if (!ok && string.IsNullOrEmpty(report.error)) report.error = "Failed: " + label; }
    IEnumerator Wait(Func<bool> condition, float timeout) { float end = Time.realtimeSinceStartup + timeout; while (!condition() && Time.realtimeSinceStartup < end) yield return null; }
    IEnumerator Seconds(float s) { float end = Time.realtimeSinceStartup + s; while (Time.realtimeSinceStartup < end) yield return null; }
    IEnumerator Night(int n)
    {
        director.door.SetEncountersEnabled(false); director.window.SetEncountersEnabled(false); director.underBed.SetEncountersEnabled(false);
        phase.nightCameraAnchor.rotation = anchorRotation; intro.DebugStartNight(n);
        yield return Wait(() => phase.State == BedroomPhase.NightGameplay && phase.CanUseNightDefenses && reveal.Ready && (n < 3 || reveal.Finished), 30);
        director.automaticScheduling = false; director.window.panel.SetOpenAmount(0); yield return Seconds(.5f);
    }

    IEnumerator Run()
    {
        yield return null; yield return null;
        var root = corpse.transform;

        // Night 1: bone pose only, to compare with Night 3.
        yield return Night(1);
        var night1 = new Dictionary<string, (Vector3 localPosition, Quaternion localRotation, Vector3 localScale)>();
        foreach (var t in root.GetComponentsInChildren<Transform>(true)) night1[RoomPath(t)] = (t.localPosition, t.localRotation, t.localScale);
        var night1Enabled = root.GetComponentsInChildren<Renderer>(true).Where(Rendered).Select(r => RoomPath(r.transform)).ToArray();

        // Night 3, Dormant: the export pose.
        yield return Night(3);
        Check(phase.tasks.CurrentDay == 3 && corpse.State == CorpseEncounterState.Dormant && reveal.FaceBare, "Night 3, corpse Dormant, face bare (day " + phase.tasks.CurrentDay + ", " + corpse.State + ")");
        var data = new Root
        {
            unityVersion = Application.unityVersion, exportedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm"),
            coordinateRule = "Blender = (-unity.x, -unity.z, unity.y), metres. Directions use the same mapping (blenderForward = Unity +Z, blenderUp = Unity +Y, blenderRight = Unity +X). It mirrors one axis, so the three Blender axes form a left-handed set and the OBJ winding is reversed, as in T11.",
            captured = "Play mode, Night 3 gameplay, corpse Dormant (no encounter), day " + phase.tasks.CurrentDay + ", face glass off (FaceBare " + reveal.FaceBare + "), body glass stage for day 3. No Animator on the corpse: the pose is the bone transforms saved in the scene.",
        };
        var all = root.GetComponentsInChildren<Transform>(true);
        var bones = new HashSet<Transform>(root.GetComponentsInChildren<SkinnedMeshRenderer>(true).SelectMany(s => s.bones).Where(b => b));
        data.transforms = all.Select(t => Info(t, bones.Contains(t))).ToArray();
        data.model = Model(root);
        data.renderers = root.GetComponentsInChildren<Renderer>(true).Select(RendererOf).ToArray();
        data.encounterReferences = new[] { Ref("bodyRoot", corpse.bodyRoot), Ref("head", corpse.head), Ref("reachingArm", corpse.reachingArm), Ref("mattress", corpse.mattress) };
        data.head = HeadOf(corpse.head);

        // Night 1 vs Night 3: bone pose and which renderers draw.
        var differences = new List<string>();
        foreach (var t in all)
        {
            if (!night1.TryGetValue(RoomPath(t), out var a)) continue;
            float move = Vector3.Distance(a.localPosition, t.localPosition), turn = Quaternion.Angle(a.localRotation, t.localRotation), scale = Vector3.Distance(a.localScale, t.localScale);
            if (move > 1e-4f || turn > .01f || scale > 1e-4f) differences.Add(RoomPath(t) + ": moved " + move.ToString("F4") + " m, turned " + turn.ToString("F2") + " deg, scale " + scale.ToString("F4"));
        }
        var night3Enabled = root.GetComponentsInChildren<Renderer>(true).Where(Rendered).Select(r => RoomPath(r.transform)).ToArray();
        data.night1 = new Night1Info
        {
            transformsThatDiffer = differences.ToArray(),
            renderersOnlyOnNight1 = night1Enabled.Except(night3Enabled).ToArray(), renderersOnlyOnNight3 = night3Enabled.Except(night1Enabled).ToArray(),
            note = differences.Count == 0 ? "No Transform under the corpse differs between Night 1 and Night 3 (local position/rotation/scale): the glass stages only switch renderers on and off, so the Night 3 transforms above are also the Night 1 pose." : "Listed transforms differ between Night 1 and Night 3; transforms[] is Night 3."
        };
        report.checks.Add("NIGHT1 vs NIGHT3: " + differences.Count + " transforms differ; renderers only on Night 1: " + data.night1.renderersOnlyOnNight1.Length + ", only on Night 3: " + data.night1.renderersOnlyOnNight3.Length);

        // The corpse as rendered now.
        var obj = new RoomExportProbe.ObjWriter("Bedroom_Corpse_Pose"); int objects = 0;
        foreach (var r in root.GetComponentsInChildren<Renderer>(false).Where(Rendered))
            if (obj.AddObject(RoomPath(r.transform).Replace(' ', '_'), Parts(r), skipped)) objects++;
        obj.Save(Folder, skipped);
        report.checks.Add("OBJ: " + objects + " objects, " + obj.VertexCount + " vertices");

        // Bed camera as in the T17 recordings: at rest, aimed at the head (no drop), and at full drop at the end of Reaching.
        var cams = new List<CameraInfo> { CameraOf("bedCameraAtRest", "nightCameraAnchor at its default rotation, Dormant, no drop (the default bed view, looking toward the door).") };
        phase.nightCameraAnchor.rotation = Quaternion.LookRotation(corpse.head.position - phase.nightCameraAnchor.position); yield return null; yield return null;
        cams.Add(CameraOf("t17FacingHeadNoDrop", "Aimed at the head as in the T17 recordings (Reaching on), corpse Dormant, no drop."));
        bool started = false; float end = Time.realtimeSinceStartup + 5;
        while (!(started = corpse.ForceStartEncounter()) && Time.realtimeSinceStartup < end) yield return null;
        Check(started, "corpse encounter starts for the full-drop camera");
        Func<Quaternion> onHead = () => Quaternion.LookRotation(corpse.head.position - phase.nightCameraAnchor.position);
        end = Time.realtimeSinceStartup + 20;
        while (Time.realtimeSinceStartup < end && !(corpse.State == CorpseEncounterState.Reaching && corpse.CameraDrop >= corpse.config.maximumCameraDrop - 1e-4f)) { phase.nightCameraAnchor.rotation = onHead(); yield return null; }
        phase.nightCameraAnchor.rotation = onHead(); yield return new WaitForEndOfFrame();
        Check(corpse.State == CorpseEncounterState.Reaching && corpse.CameraDrop >= corpse.config.maximumCameraDrop - 1e-4f, "full camera drop reached during Reaching (drop " + corpse.CameraDrop.ToString("F3") + ", pull " + corpse.PullProgress.ToString("F2") + ")");
        var full = CameraOf("t17FacingHeadFullDrop", "Aimed at the head, end of Reaching, CameraDrop at its maximum (" + corpse.config.maximumCameraDrop + " m, clamped above the player's pillow). Head and arm are posed by the encounter here, not the rest pose.");
        cams.Add(full); corpse.ResetEncounter(); phase.nightCameraAnchor.rotation = anchorRotation;
        float dropped = cams[1].transform.unityPosition[1] - full.transform.unityPosition[1];
        full.note += " Actual drop from the no-drop pose: " + dropped.ToString("F3") + " m.";
        data.cameras = cams.ToArray();
        data.notes = new[]
        {
            "The model has no Animator in the scene and CorpseGlass.fbx imports no clips; CorpseBody.controller ('Temporary lying pose') is used only by the old StainedGlassCorpse.prefab.",
            "Head/Neck/Torso/... and 'Glass panel N' directly under StainedGlassFigurePlaceholder are the old placeholder; all their renderers are off (stage 'legacy placeholder').",
            "CorpseEncounterController.LateUpdate turns the head bone with LookRotation(camera - head, world up); head.faceDirection* shows which local axis the face really uses (from the face glass pieces).",
            "The mattress reference is outside the corpse hierarchy (encounterReferences lists it with its own transform).",
        };
        File.WriteAllText(Folder + "Bedroom_Corpse.json", JsonUtility.ToJson(data, true));
        report.checks.Add("WROTE: " + string.Join(", ", new[] { "Bedroom_Corpse.json", "Bedroom_Corpse_Pose.obj", "Bedroom_Corpse_Pose.mtl" }.Select(f => f + " " + (new FileInfo(Folder + f).Length / 1024) + " KB")));
        report.checks.Add("TRANSFORMS: " + data.transforms.Length + " (" + data.transforms.Count(t => t.isBone) + " bones) | RENDERERS: " + data.renderers.Length + " (" + data.renderers.Count(r => r.renderedAtExport) + " drawn)");
        report.checks.Add("HEAD: face axis (local) " + string.Join(" ", data.head.faceDirectionLocal.Select(f => f.ToString("F2"))) + " | " + data.head.note);
        foreach (var s in skipped) report.checks.Add("SKIPPED: " + s);
    }

    static bool Rendered(Renderer r) => (r is MeshRenderer || r is SkinnedMeshRenderer) && r.enabled && r.gameObject.activeInHierarchy && !r.forceRenderingOff;
    List<RoomExportProbe.Part> Parts(Renderer r)
    {
        var parts = new List<RoomExportProbe.Part>();
        if (r is SkinnedMeshRenderer s)
        {
            if (!s.sharedMesh) { skipped.Add(RoomPath(s.transform) + ": no mesh"); return parts; }
            var baked = new Mesh(); s.BakeMesh(baked, true);
            parts.Add(new RoomExportProbe.Part { mesh = baked, owned = true, matrix = Matrix4x4.TRS(s.transform.position, s.transform.rotation, Vector3.one), materials = s.sharedMaterials, label = RoomPath(s.transform) });
        }
        else if (r is MeshRenderer m)
        {
            var filter = m.GetComponent<MeshFilter>(); if (!filter || !filter.sharedMesh) { skipped.Add(RoomPath(m.transform) + ": no mesh"); return parts; }
            parts.Add(new RoomExportProbe.Part { mesh = filter.sharedMesh, matrix = m.transform.localToWorldMatrix, materials = m.sharedMaterials, label = RoomPath(m.transform) });
        }
        return parts;
    }

    string Stage(Renderer r)
    {
        if (reveal.fragments != null && r is MeshRenderer mr && reveal.fragments.Contains(mr)) return "face glass (on Days 1-3 until the Day 3 pry; off on Night 3)";
        if (reveal.day1Glass.Contains(r)) return "body glass, Day 1 only";
        if (reveal.day2Glass.Contains(r)) return "body glass, Days 1-2";
        if (r == reveal.corpseIdentity) return "body skin (every day)";
        if (r is ParticleSystemRenderer) return "flies (particles, not exported)";
        if (!r.transform.IsChildOf(corpse.bodyRoot)) return "legacy placeholder (unused)";
        return "other";
    }
    RendererInfo RendererOf(Renderer r)
    {
        var s = r as SkinnedMeshRenderer; var mesh = s ? s.sharedMesh : r.GetComponent<MeshFilter>() ? r.GetComponent<MeshFilter>().sharedMesh : null;
        var parentBone = r.transform.parent; bool onBone = !s && parentBone && corpse.transform.GetComponentsInChildren<SkinnedMeshRenderer>(true).Any(x => x.bones.Contains(parentBone));
        return new RendererInfo
        {
            name = r.name, path = RoomPath(r.transform), type = r.GetType().Name, stage = Stage(r), renderedAtExport = Rendered(r), enabled = r.enabled, activeInHierarchy = r.gameObject.activeInHierarchy,
            rootBone = s && s.rootBone ? RoomPath(s.rootBone) : "", boneCount = s ? s.bones.Length : 0, parentBone = onBone ? RoomPath(parentBone) : "",
            mesh = mesh ? mesh.name : "", meshAsset = mesh ? AssetDatabase.GetAssetPath(mesh) : "", vertexCount = mesh ? mesh.vertexCount : 0,
            materials = r.sharedMaterials.Select(m => m ? m.name : "(none)").ToArray()
        };
    }
    ModelInfo Model(Transform root)
    {
        var importer = AssetImporter.GetAtPath(Fbx) as ModelImporter; var instance = corpse.bodyRoot.Find("CorpseGlass");
        var animator = root.GetComponentInChildren<Animator>(true);
        string source = instance ? PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(instance.gameObject) : "";
        var skin = reveal.corpseIdentity; string meshAsset = skin && skin.sharedMesh ? AssetDatabase.GetAssetPath(skin.sharedMesh) : "";
        return new ModelInfo
        {
            instancePath = instance ? RoomPath(instance) : "(not found)", prefabSourceOfInstance = string.IsNullOrEmpty(source) ? "(not a prefab instance)" : source, meshesComeFrom = meshAsset,
            fbx = Fbx, rigType = importer ? importer.animationType.ToString() : "?", avatarSetup = importer ? importer.avatarSetup.ToString() : "?",
            avatarSource = importer && importer.sourceAvatar ? AssetDatabase.GetAssetPath(importer.sourceAvatar) : "(none)",
            globalScale = importer ? importer.globalScale : 0, useFileScale = importer && importer.useFileScale, fileScale = importer ? importer.fileScale : 0,
            importAnimation = importer && importer.importAnimation,
            clips = importer ? importer.clipAnimations.Select(c => c.name).Concat(importer.defaultClipAnimations.Select(c => c.name + " (default)")).ToArray() : new string[0],
            animator = animator ? RoomPath(animator.transform) : "(none)", animatorController = animator && animator.runtimeAnimatorController ? AssetDatabase.GetAssetPath(animator.runtimeAnimatorController) : "(none)",
            nightStateAndClip = animator ? "see controller" : "(none: no Animator, the bones keep the pose saved in the scene)", applyRootMotion = animator && animator.applyRootMotion,
            instanceLocalPosition = instance ? V(instance.localPosition) : null, instanceLocalRotationXYZW = instance ? Q(instance.localRotation) : null, instanceLocalScale = instance ? V(instance.localScale) : null
        };
    }
    HeadInfo HeadOf(Transform head)
    {
        var pieces = reveal.fragments != null ? reveal.fragments.Where(f => f).ToArray() : new MeshRenderer[0];
        var info = new HeadInfo { path = RoomPath(head), facePieces = pieces.Length };
        if (pieces.Length == 0) { info.note = "no face glass pieces to find the face direction"; return info; }
        // The face pieces' mesh centres (local to the head, independent of whether they are drawn).
        var centre = Vector3.zero; foreach (var p in pieces) { var f = p.GetComponent<MeshFilter>(); centre += f && f.sharedMesh ? p.transform.TransformPoint(f.sharedMesh.bounds.center) : p.transform.position; }
        centre /= pieces.Length; var world = (centre - head.position).normalized; var local = head.InverseTransformDirection(world).normalized;
        info.faceCentreUnity = V(centre); info.faceDirectionWorldUnity = V(world); info.faceDirectionLocal = V(local); info.faceDirectionBlender = V(RoomExportProbe.B(world));
        info.headForwardBlender = V(RoomExportProbe.B(head.forward)); info.headUpBlender = V(RoomExportProbe.B(head.up)); info.headRightBlender = V(RoomExportProbe.B(head.right));
        string axis = Mathf.Abs(local.x) > Mathf.Abs(local.y) && Mathf.Abs(local.x) > Mathf.Abs(local.z) ? (local.x > 0 ? "+X" : "-X") : Mathf.Abs(local.y) > Mathf.Abs(local.z) ? (local.y > 0 ? "+Y" : "-Y") : (local.z > 0 ? "+Z" : "-Z");
        info.note = "The face points along the head bone's local " + axis + " (angle to local +Z " + Vector3.Angle(local, Vector3.forward).ToString("F0") + " deg); LookRotation aims +Z at the camera with +Y up.";
        return info;
    }
    CameraInfo CameraOf(string name, string note)
    {
        var c = phase.view; return new CameraInfo { name = name, note = note, transform = Info(c.transform, false), verticalFov = c.fieldOfView, nearClip = c.nearClipPlane, farClip = c.farClipPlane, cameraDrop = corpse.CameraDrop, anchor = Info(phase.nightCameraAnchor, false) };
    }
    RefInfo Ref(string role, Transform t) => new RefInfo { role = role, path = t ? RoomPath(t) : "(none)", insideCorpse = t && t.IsChildOf(corpse.transform), transform = t ? Info(t, false) : null };

    static string RoomPath(Transform t) { var names = new List<string>(); for (var c = t; c; c = c.parent) names.Insert(0, c.name); return string.Join("/", names); }
    static float[] V(Vector3 v) => new[] { v.x, v.y, v.z };
    static float[] Q(Quaternion q) => new[] { q.x, q.y, q.z, q.w };
    static TransformInfo Info(Transform t, bool bone) => new TransformInfo
    {
        path = RoomPath(t), parent = t.parent ? t.parent.name : "", isBone = bone, activeSelf = t.gameObject.activeSelf, activeInHierarchy = t.gameObject.activeInHierarchy,
        unityPosition = V(t.position), unityRotationXYZW = Q(t.rotation), unityLossyScale = V(t.lossyScale),
        localPosition = V(t.localPosition), localRotationXYZW = Q(t.localRotation), localScale = V(t.localScale),
        blenderPosition = V(RoomExportProbe.B(t.position)), blenderForward = V(RoomExportProbe.B(t.forward)), blenderUp = V(RoomExportProbe.B(t.up)), blenderRight = V(RoomExportProbe.B(t.right))
    };

    [Serializable] public class TransformInfo { public string path, parent; public bool isBone, activeSelf, activeInHierarchy; public float[] unityPosition, unityRotationXYZW, unityLossyScale, localPosition, localRotationXYZW, localScale, blenderPosition, blenderForward, blenderUp, blenderRight; }
    [Serializable] public class ModelInfo { public string instancePath, prefabSourceOfInstance, meshesComeFrom, fbx, rigType, avatarSetup, avatarSource; public float globalScale, fileScale; public bool useFileScale, importAnimation; public string[] clips; public string animator, animatorController, nightStateAndClip; public bool applyRootMotion; public float[] instanceLocalPosition, instanceLocalRotationXYZW, instanceLocalScale; }
    [Serializable] public class RendererInfo { public string name, path, type, stage; public bool renderedAtExport, enabled, activeInHierarchy; public string rootBone; public int boneCount; public string parentBone, mesh, meshAsset; public int vertexCount; public string[] materials; }
    [Serializable] public class RefInfo { public string role, path; public bool insideCorpse; public TransformInfo transform; }
    [Serializable] public class HeadInfo { public string path; public int facePieces; public float[] faceCentreUnity, faceDirectionWorldUnity, faceDirectionLocal, faceDirectionBlender, headForwardBlender, headUpBlender, headRightBlender; public string note; }
    [Serializable] public class CameraInfo { public string name, note; public TransformInfo transform, anchor; public float verticalFov, nearClip, farClip, cameraDrop; }
    [Serializable] public class Night1Info { public string[] transformsThatDiffer, renderersOnlyOnNight1, renderersOnlyOnNight3; public string note; }
    [Serializable] public class Root { public string unityVersion, exportedAt, coordinateRule, captured; public ModelInfo model; public RefInfo[] encounterReferences; public HeadInfo head; public CameraInfo[] cameras; public Night1Info night1; public RendererInfo[] renderers; public TransformInfo[] transforms; public string[] notes; }
}
#endif
