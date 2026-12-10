using System.Collections.Generic;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Builds what the ending needs in the open bedroom scene: the three dialogue sequences, the glass shards on the bed, the
// ceiling light with the opening's cookie, the ringing phone and the EndingController. Safe to run again: existing
// dialogue assets are kept as they are; the shards, light and phone parts are rebuilt (moves made by hand are lost).
public static class EndingSetup
{
    const string Narrative = "Assets/BedroomPrototype/Gameplay/Narrative/", Folder = Narrative + "Ending/";
    const string GlassMaterial = "Assets/BedroomPrototype/Characters/Corpse/Corpse_Glass.mat";

    [MenuItem("Tools/Bedroom Prototype/Set Up Ending")]
    public static string Apply()
    {
        var log = new StringBuilder();
        var phases = Object.FindAnyObjectByType<BedroomPhaseController>(); if (!phases) return "no BedroomPhaseController in the open scene";
        if (!AssetDatabase.IsValidFolder(Folder.TrimEnd('/'))) AssetDatabase.CreateFolder(Narrative.TrimEnd('/'), "Ending");
        string[] who = { "Thought", "Thought", "Thought", "Thought", "Thought", "Thought", "TheTruth", "TheTruth", "Protagonist", "Protagonist", "TheTruth", "TheTruth", "Mom", "Mom", "Protagonist", "Protagonist", "Mom" };

        var ending = phases.GetComponent<EndingController>(); if (!ending) ending = phases.gameObject.AddComponent<EndingController>();
        ending.phases = phases; phases.ending = ending; ending.font = phases.ui.nightScreens.font;
        ending.wake = Sequence("Ending_Wake", "ending-wake", 0, 5, who, 3.5f, log);
        ending.truth = Sequence("Ending_Truth", "ending-truth", 6, 11, who, 0, log);
        ending.call = Sequence("Ending_Call", "ending-call", 12, 16, who, 0, log);

        var old = phases.transform.Find("Ending rig"); if (old) Object.DestroyImmediate(old.gameObject);
        var rig = new GameObject("Ending rig").transform; rig.SetParent(phases.transform, false);
        ending.shards = Shards(rig, log);
        ending.emptyBedFocus = Point(rig, "Empty half of the bed (first look)", new Vector3(-1.8f, .72f, .35f));
        ending.truthFocus = Point(rig, "The Truth's face (look target)", Object.FindAnyObjectByType<TheTruthDoodleAnimator>().face.bounds.center); log.AppendLine("truth focus " + ending.truthFocus.position);
        ending.ceilingSpots = CeilingSpots(rig, phases.opening.ceilingPatches);
        ending.phone = Phone(ending, log);
        DebugButton(log);

        EditorUtility.SetDirty(ending); EditorUtility.SetDirty(phases);
        AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(phases.gameObject.scene); EditorSceneManager.SaveScene(phases.gameObject.scene);
        return log.ToString();
    }

    // Lines point at their table keys, so edits in the Dialogue table show up without touching the assets.
    static DialogueSequence Sequence(string name, string id, int first, int last, string[] who, float autoAdvance, StringBuilder log)
    {
        string path = Narrative + "Dialogue/" + name + ".asset";
        var asset = AssetDatabase.LoadAssetAtPath<DialogueSequence>(path); if (asset) { log.AppendLine(name + ": kept"); return asset; }
        var table = LocalizationEditorSettings.GetStringTableCollection(GameText.Dialogue); var lines = new List<DialogueLine>();
        for (int i = first; i <= last; i++)
        {
            string key = "ending.line" + i.ToString("00");
            if (table.SharedData.GetEntry(key) == null) { log.AppendLine("MISSING KEY " + key); continue; }
            var line = new DialogueLine { speaker = who[i], text = "" }; line.localizedText.SetReference(GameText.Dialogue, key); lines.Add(line);
        }
        asset = ScriptableObject.CreateInstance<DialogueSequence>();
        asset.sequenceId = id; asset.blockMovement = true; asset.allowLook = true; asset.advanceWithInteract = true; asset.autoAdvanceSeconds = autoAdvance; asset.lines = lines.ToArray();
        AssetDatabase.CreateAsset(asset, path); log.AppendLine(name + ": " + lines.Count + " lines"); return asset;
    }

    // Nine thin shards where the corpse lay: one mesh each, its UVs all on one colour cell of Corpse_GlassPalette (8x8
    // cells; the bottom two rows are clear glass and lead). Dropped onto the visible bedding.
    static GameObject Shards(Transform rig, StringBuilder log)
    {
        // x, z, size (m), turn, column, row from the top
        float[][] plan =
        {
            new[] { -1.66f, .64f, .060f, 20f, 0, 0 }, new[] { -1.93f, .56f, .050f, 130f, 1, 0 }, new[] { -1.60f, .36f, .052f, 75f, 2, 0 },
            new[] { -1.82f, .30f, .068f, 210f, 3, 0 }, new[] { -2.05f, .14f, .050f, 300f, 4, 0 }, new[] { -1.64f, .02f, .058f, 160f, 5, 0 },
            new[] { -1.90f, -.16f, .062f, 40f, 6, 0 }, new[] { -1.70f, -.36f, .054f, 250f, 7, 0 }, new[] { -1.74f, .94f, .046f, 100f, 2, 1 },
        };
        var material = AssetDatabase.LoadAssetAtPath<Material>(GlassMaterial);
        var root = new GameObject("Glass shards (ending)"); root.transform.SetParent(rig, false);
        var bed = GameObject.Find("Bed"); var colliders = new List<MeshCollider>();
        foreach (var f in bed.GetComponentsInChildren<MeshFilter>()) { var r = f.GetComponent<Renderer>(); if (!r || !r.enabled || !f.sharedMesh || r.bounds.size.y < .02f) continue; var c = f.gameObject.AddComponent<MeshCollider>(); c.sharedMesh = f.sharedMesh; colliders.Add(c); }
        Physics.SyncTransforms();
        string meshPath = Folder + "EndingShards.asset"; AssetDatabase.DeleteAsset(meshPath); Mesh container = null;
        var random = new System.Random(7);
        for (int i = 0; i < plan.Length; i++)
        {
            var s = plan[i]; var mesh = ShardMesh(random, s[2], new Vector2((s[4] + .5f) / 8, 1 - (s[5] + .5f) / 8)); mesh.name = "Shard " + i;
            if (!container) { container = mesh; AssetDatabase.CreateAsset(mesh, meshPath); } else AssetDatabase.AddObjectToAsset(mesh, meshPath);
            var ray = new Ray(new Vector3(s[0], 1.6f, s[1]), Vector3.down); float best = float.MaxValue; var point = new Vector3(s[0], .66f, s[1]); var normal = Vector3.up; string on = "nothing";
            foreach (var c in colliders) if (c.Raycast(ray, out var hit, 2) && hit.distance < best) { best = hit.distance; point = hit.point; normal = hit.normal; on = c.name + "/" + c.transform.parent.name; }
            var go = new GameObject("Shard " + i, typeof(MeshFilter), typeof(MeshRenderer)); go.transform.SetParent(root.transform, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh; var mr = go.GetComponent<MeshRenderer>(); mr.sharedMaterial = material; mr.shadowCastingMode = ShadowCastingMode.On;
            // Lies on the cloth, propped up a little toward the pillow the player wakes on, so it is not seen edge-on.
            var toEye = Vector3.ProjectOnPlane(new Vector3(-.78f, 0, .9f) - point, Vector3.up).normalized; float prop = 8 + (float)random.NextDouble() * 14;
            var up = Vector3.Slerp(normal, toEye, prop / 90f).normalized;
            go.transform.SetPositionAndRotation(point + normal * (.003f + Mathf.Sin(prop * Mathf.Deg2Rad) * s[2] * .6f), Quaternion.FromToRotation(Vector3.up, up) * Quaternion.Euler(0, s[3], 0));
            log.AppendLine("shard " + i + " on " + on + " y=" + point.y.ToString("F3"));
        }
        foreach (var c in colliders) Object.DestroyImmediate(c);
        root.SetActive(false); return root;
    }
    // An irregular 3- to 5-sided flat prism, 4 mm thick, hard edges.
    static Mesh ShardMesh(System.Random random, float radius, Vector2 uv)
    {
        int n = 3 + random.Next(3); var ring = new Vector3[n];
        for (int i = 0; i < n; i++) { float a = (i + (float)random.NextDouble() * .55f) / n * Mathf.PI * 2, r = radius * (.65f + (float)random.NextDouble() * .55f); ring[i] = new Vector3(Mathf.Cos(a) * r * 1.25f, 0, Mathf.Sin(a) * r * .8f); }
        var v = new List<Vector3>(); var t = new List<int>(); var top = Vector3.up * .002f;
        void Tri(Vector3 a, Vector3 b, Vector3 c) { t.Add(v.Count); v.Add(a); t.Add(v.Count); v.Add(b); t.Add(v.Count); v.Add(c); }
        for (int i = 1; i < n - 1; i++) { Tri(ring[0] + top, ring[i + 1] + top, ring[i] + top); Tri(ring[0] - top, ring[i] - top, ring[i + 1] - top); }
        for (int i = 0; i < n; i++) { var a = ring[i]; var b = ring[(i + 1) % n]; Tri(a + top, b + top, b - top); Tri(a + top, b - top, a - top); }
        var mesh = new Mesh(); mesh.SetVertices(v); mesh.SetTriangles(t, 0); mesh.SetUVs(0, v.Select(_ => uv).ToList()); mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds(); return mesh;
    }

    // Sunlight thrown up by the shards: the opening's cookie, from the bed onto the ceiling and down the wall beside the
    // bed. The wall part is what the player sees on waking; the ceiling comes into view when they look up or stand.
    static Light CeilingSpots(Transform rig, Light source)
    {
        var go = new GameObject("Stained-glass spots on the ceiling"); go.transform.SetParent(rig, false);
        go.transform.position = new Vector3(-1.35f, .85f, .35f); go.transform.rotation = Quaternion.LookRotation(new Vector3(-2.45f, 2.5f, .1f) - go.transform.position, Vector3.forward);
        var light = go.AddComponent<Light>(); go.AddComponent<UniversalAdditionalLightData>();
        light.type = LightType.Spot; light.cookie = source.cookie; light.color = source.color; light.spotAngle = 105; light.innerSpotAngle = 80; light.range = 4.5f; light.shadows = LightShadows.None; light.intensity = 0; light.enabled = false;
        return light;
    }

    static EndingPhone Phone(EndingController ending, StringBuilder log)
    {
        var model = GameObject.Find("Phone_Floor"); if (!model) { log.AppendLine("Phone_Floor not found"); return null; }
        var old = model.transform.Find("Ringing phone (ending)"); if (old) Object.DestroyImmediate(old.gameObject);
        var go = new GameObject("Ringing phone (ending)"); go.transform.SetParent(model.transform, false);
        // The model has no rotation of its own: its long side runs along (.066, .140) on the floor.
        go.transform.localRotation = Quaternion.LookRotation(new Vector3(.066f, 0, .140f)); go.transform.localPosition = new Vector3(0, .0095f, 0);
        var phone = go.AddComponent<EndingPhone>(); phone.ending = ending; phone.phone = model.transform;
        var box = go.AddComponent<BoxCollider>(); box.isTrigger = true; box.center = new Vector3(0, .08f, 0); box.size = new Vector3(.34f, .18f, .40f); box.enabled = false; phone.trigger = box;

        string path = Folder + "EndingPhoneScreen.mat"; var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material) { material = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(material, path); material.SetColor("_BaseColor", new Color(1.1f, 1.45f, 1.6f)); }
        var screen = GameObject.CreatePrimitive(PrimitiveType.Quad); screen.name = "Lit screen"; Object.DestroyImmediate(screen.GetComponent<Collider>());
        screen.transform.SetParent(go.transform, false); screen.transform.localPosition = new Vector3(0, .0005f, 0); screen.transform.localRotation = Quaternion.Euler(90, 0, 0); screen.transform.localScale = new Vector3(.066f, .140f, 1);
        var quad = screen.GetComponent<MeshRenderer>(); quad.sharedMaterial = material; quad.shadowCastingMode = ShadowCastingMode.Off;
        var holder = new GameObject("Caller", typeof(RectTransform)); holder.transform.SetParent(screen.transform, false); holder.transform.localPosition = new Vector3(0, 0, -.001f); holder.transform.localScale = new Vector3(1 / .066f, 1 / .140f, 1);
        var text = holder.AddComponent<TextMeshPro>(); text.rectTransform.sizeDelta = new Vector2(.062f, .12f); text.font = ending.font; text.fontSize = .12f; text.color = PixelUi.Hex(0x14202A); text.alignment = TextAlignmentOptions.Center; text.textWrappingMode = TextWrappingModes.Normal; text.text = "";
        phone.screen = screen; phone.screenText = text;
        var glow = new GameObject("Screen glow").AddComponent<Light>(); glow.gameObject.AddComponent<UniversalAdditionalLightData>(); glow.transform.SetParent(go.transform, false); glow.transform.localPosition = new Vector3(0, .12f, 0);
        glow.type = LightType.Point; glow.range = 1; glow.color = PixelUi.Hex(0xA8CCE0); glow.intensity = phone.glowIntensity; glow.shadows = LightShadows.None; glow.enabled = false; phone.glow = glow;
        screen.SetActive(false); log.AppendLine("phone ready at " + model.transform.position); return phone;
    }

    static void DebugButton(StringBuilder log)
    {
        var hud = Object.FindAnyObjectByType<NarrativeDebugHUD>(FindObjectsInactive.Include); if (!hud) { log.AppendLine("no NarrativeDebugHUD"); return; }
        const string name = "Jump to ending"; if (hud.panel.transform.Find(name)) return;
        var template = hud.panel.GetComponentsInChildren<UnityEngine.UI.Button>(true).Last(); var copy = Object.Instantiate(template, template.transform.parent); copy.name = name;
        copy.GetComponentInChildren<TMP_Text>(true).text = name; while (copy.onClick.GetPersistentEventCount() > 0) UnityEventTools.RemovePersistentListener(copy.onClick, 0);
        UnityEventTools.AddPersistentListener(copy.onClick, hud.JumpToEnding);
        var panel = (RectTransform)hud.panel.transform; panel.sizeDelta += new Vector2(0, 50); EditorUtility.SetDirty(copy); log.AppendLine("debug button added");
    }

    static Transform Point(Transform parent, string name, Vector3 position) { var t = new GameObject(name).transform; t.SetParent(parent, false); t.position = position; return t; }
}
