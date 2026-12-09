using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization.Tables;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

// "Night lighting: readable monsters": the threat lights, glowing eyes for the window monster and teeth for the under-bed
// one, a slightly stronger torch, the night ambient, the Brightness setting (bedroom and main menu). Safe to run again.
public static class NightLightingSetup
{
    const string Materials = "Assets/BedroomPrototype/Gameplay/Lighting/";
    static readonly Color NightAmbient = new Color(.055f, .063f, .102f); // was .040 .050 .085

    [MenuItem("Tools/Bedroom Prototype/Set Up Night Lighting")]
    public static string Apply()
    {
        var phases = Object.FindAnyObjectByType<BedroomPhaseController>(); var d = phases.corpse.director;
        if (!AssetDatabase.IsValidFolder(Materials.TrimEnd('/'))) AssetDatabase.CreateFolder("Assets/BedroomPrototype/Gameplay", "Lighting");
        var lights = phases.GetComponent<NightThreatLights>(); if (!lights) lights = phases.gameObject.AddComponent<NightThreatLights>(); lights.director = d;
        var old = phases.transform.Find("Night threat lights"); if (old) Object.DestroyImmediate(old.gameObject);
        var rig = new GameObject("Night threat lights").transform; rig.SetParent(phases.transform, false);
        Color warm = new Color(1, .72f, .45f), cold = new Color(.62f, .74f, 1);
        lights.doorHallway.light = Make(rig, "Door: hallway light", LightType.Point, new Vector3(.15f, 2.1f, -4.3f), null, warm, 4.5f);
        lights.doorRim.light = Make(rig, "Door: rim on the head", LightType.Spot, new Vector3(.55f, 2.3f, -3.35f), new Vector3(.15f, 1.55f, -2.66f), warm, 2.2f, 34);
        Moonlight(lights, rig);
        lights.corpseFace.light = Make(rig, "Corpse: face fill", LightType.Point, new Vector3(-1.72f, .98f, .58f), null, new Color(.78f, .8f, .88f), .45f); lights.corpseFace.intensity = .45f; // the face only (it follows the head)

        // Eyes for the window monster: copies of the under-bed creature's eyes, on the same bone of the same rig.
        var eyesFrom = d.underBed.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.name == "Creature eye").ToArray(); var winHead = Bone(d.window.visual, "B-head");
        foreach (var o in winHead.Cast<Transform>().Where(t => t.name == "Glowing eye").ToArray()) Object.DestroyImmediate(o.gameObject);
        var eyeMat = Emissive("WindowMonsterEyes", new Color(.80f, .88f, 1), 2.6f);
        foreach (var eye in eyesFrom)
        {
            var copy = Object.Instantiate(eye.gameObject, winHead); copy.name = "Glowing eye"; var src = eye.transform;
            // The creature's eyes are discs lying flat (it looks up from under the bed); these face forward, out of the window.
            copy.transform.localPosition = src.localPosition + new Vector3(0, 0, .006f); copy.transform.localRotation = Quaternion.Euler(90, 0, 0) * src.localRotation; copy.transform.localScale = src.localScale;
            var r = copy.GetComponent<MeshRenderer>(); r.enabled = true; r.sharedMaterial = eyeMat; r.shadowCastingMode = ShadowCastingMode.Off; // the source is switched off while its creature hides
        }
        // Teeth for the under-bed monster: a row of small pale boxes under its eyes.
        var bedHead = Bone(d.underBed.visualRoot, "B-head"); foreach (var o in bedHead.Cast<Transform>().Where(t => t.name == "Teeth").ToArray()) Object.DestroyImmediate(o.gameObject);
        var teeth = new GameObject("Teeth").transform; teeth.SetParent(bedHead, false); var toothMat = Emissive("UnderBedTeeth", new Color(.86f, .82f, .70f), .55f);
        // Measured on the head bone while the creature stands out of the bed: face forward is +z, the eyes sit at y .058 z .143.
        teeth.localPosition = new Vector3(0, -.004f, .139f); teeth.localRotation = Quaternion.identity; teeth.localScale = Vector3.one;
        for (int i = 0; i < 6; i++)
        {
            var t = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.DestroyImmediate(t.GetComponent<Collider>()); t.name = "Tooth " + i; t.transform.SetParent(teeth, false);
            t.transform.localPosition = new Vector3((i - 2.5f) * .0095f, (i % 2) * -.002f, 0); t.transform.localScale = new Vector3(.0068f, i % 2 == 0 ? .0145f : .011f, .005f);
            var r = t.GetComponent<MeshRenderer>(); r.sharedMaterial = toothMat; r.shadowCastingMode = ShadowCastingMode.Off;
        }

        // Torch a bit stronger and wider; detection keeps its own narrow cone.
        var torch = d.window.flashlight; torch.intensity = 3; torch.spotAngle = 46; EditorUtility.SetDirty(torch);
        var time = phases.timeOfDayLighting; time.night.ambient = NightAmbient; EditorUtility.SetDirty(time);
        var brightness = phases.GetComponent<ScreenBrightness>(); if (!brightness) brightness = phases.gameObject.AddComponent<ScreenBrightness>(); brightness.view = phases.view;

        var settings = LocalizationEditorSettings.GetStringTableCollection(GameText.Settings);
        if (settings.SharedData.GetEntry("brightness") == null) settings.SharedData.AddKey("brightness");
        ((StringTable)settings.GetTable("en")).AddEntry("brightness", "Brightness"); ((StringTable)settings.GetTable("vi")).AddEntry("brightness", "Độ sáng");
        foreach (var t in settings.StringTables) EditorUtility.SetDirty(t); EditorUtility.SetDirty(settings.SharedData);

        foreach (var o in new Object[] { lights, phases, brightness }) EditorUtility.SetDirty(o);
        AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(phases.gameObject.scene); EditorSceneManager.SaveScene(phases.gameObject.scene);
        return "lights 4, window eyes " + eyesFrom.Length + ", teeth 6, " + MainMenuRow();
    }

    // T9: one permanent cold moonlight outside the window instead of the under-bed light and the window monster's backlight.
    // Far behind the window and low enough that the beam passes under the wall above the window and left of the drawn right
    // curtain: the window frame throws a patch on the floor beside the bed, where the under-bed monster stands up, and lights
    // it to the head. On its way in it backlights the window monster. Its range ends before the door wall.
    public static readonly Vector3 MoonFrom = new Vector3(-1.2f, 3.4f, 7.5f), MoonAt = new Vector3(.45f, .6f, -.4f);
    public static readonly Color MoonColor = new Color(157 / 255f, 180 / 255f, 1); // #9DB4FF
    public const float MoonIntensity = 90, MoonRange = 11, MoonAngle = 16;

    [MenuItem("Tools/Bedroom Prototype/Set Up Moonlight")]
    public static string Moonlight()
    {
        var phases = Object.FindAnyObjectByType<BedroomPhaseController>(); var lights = phases.GetComponent<NightThreatLights>();
        var rig = phases.transform.Find("Night threat lights"); var result = Moonlight(lights, rig);
        EditorUtility.SetDirty(lights); EditorSceneManager.MarkSceneDirty(phases.gameObject.scene); EditorSceneManager.SaveScene(phases.gameObject.scene);
        return result;
    }
    static string Moonlight(NightThreatLights lights, Transform rig)
    {
        int removed = 0;
        foreach (var name in new[] { "Under bed: low light at the bed edge", "Window: moonlight behind" }) { var old = rig.Find(name); if (old) { Object.DestroyImmediate(old.gameObject); removed++; } }
        var existing = rig.Find("Window: moonlight"); if (existing) Object.DestroyImmediate(existing.gameObject);
        var moon = Make(rig, "Window: moonlight", LightType.Spot, MoonFrom, MoonAt, MoonColor, MoonRange, MoonAngle);
        moon.innerSpotAngle = MoonAngle * .4f; moon.shadows = LightShadows.Soft; moon.shadowStrength = 1;
        lights.moonlight.light = moon; lights.moonlight.intensity = MoonIntensity;
        return "moonlight at " + MoonFrom + " -> " + MoonAt + ", intensity " + MoonIntensity + ", old lights removed " + removed;
    }

    // Main menu: a Brightness row like the Retro one, with < and > buttons.
    static string MainMenuRow()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", OpenSceneMode.Additive);
        try
        {
            var panel = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<SettingsPanel>(true)).First(); var rows = (RectTransform)panel.rowsRoot;
            var existing = rows.Find("Row_Brightness"); if (existing) Object.DestroyImmediate(existing.gameObject);
            var retro = rows.Find("Row_Retro"); var row = Object.Instantiate(retro.gameObject, rows); row.name = "Row_Brightness"; row.transform.SetSiblingIndex(retro.GetSiblingIndex() + 1);
            Object.DestroyImmediate(row.GetComponent<RetroSelector>()); var selector = row.AddComponent<BrightnessSelector>();
            var darker = row.transform.Find("Control/On"); var brighter = row.transform.Find("Control/Off"); darker.name = "Darker"; brighter.name = "Brighter";
            foreach (var b in new[] { darker, brighter }) { var le = b.GetComponent<LayoutElement>(); le.preferredWidth = le.minWidth = 72; ((RectTransform)b).sizeDelta = new Vector2(72, 56); }
            selector.darker = darker.GetComponent<Button>(); selector.brighter = brighter.GetComponent<Button>(); selector.rowLabel = row.transform.Find("Label").GetComponent<TMP_Text>();
            selector.darkerLabel = darker.Find("Label").GetComponent<TMP_Text>(); selector.brighterLabel = brighter.Find("Label").GetComponent<TMP_Text>();
            var label = row.transform.Find("Label").GetComponent<LayoutElement>(); label.preferredWidth = Mathf.Max(label.preferredWidth, 360);
            rows.sizeDelta = new Vector2(rows.sizeDelta.x, 320); rows.anchoredPosition = new Vector2(rows.anchoredPosition.x, -10); // four rows (was 240 at y 30): clear of the title and Back EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            return "main menu row added (" + rows.childCount + " rows)";
        }
        finally { EditorSceneManager.CloseScene(scene, true); }
    }

    static Light Make(Transform parent, string name, LightType type, Vector3 at, Vector3? lookAt, Color color, float range, float angle = 30)
    {
        var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.position = at; if (lookAt.HasValue) go.transform.rotation = Quaternion.LookRotation(lookAt.Value - at);
        var l = go.AddComponent<Light>(); go.AddComponent<UniversalAdditionalLightData>(); l.type = type; l.color = color; l.range = range; l.spotAngle = angle; l.innerSpotAngle = angle * .6f; l.shadows = LightShadows.None; l.intensity = 0; l.enabled = false; return l;
    }
    static Material Emissive(string name, Color color, float glow)
    {
        string path = Materials + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        m.SetColor("_BaseColor", color); m.SetFloat("_Smoothness", .2f); m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", color * glow); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive; EditorUtility.SetDirty(m); return m;
    }
    static Transform Bone(Transform root, string name) => root.GetComponentsInChildren<Transform>(true).First(t => t.name == name);
}
