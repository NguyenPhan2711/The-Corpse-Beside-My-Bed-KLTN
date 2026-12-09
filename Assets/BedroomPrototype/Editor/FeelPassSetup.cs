using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization.Tables;
using UnityEngine.UI;

// T12 feel pass. Tools > Bedroom Prototype > Feel Pass (door, window, light slider). Safe to run again.
// - Story/Door_Bang.wav: the single loudest hit of AgressiveKnocking.mp3, pitched down to 0.8 (Make Door Bang).
// - Door configs: the door swings into the bedroom (openingAngle -95) and thuds with Door_Bang on the bang and the slam.
// - Window panel: UI_Toggle as the latch click (0.5) after the slam.
// - GameUI key settings.lightIntensity (EN/VI) and the main menu "Light intensity" row.
public static class FeelPassSetup
{
    const string Knocking = "Assets/BedroomPrototype/Audios/MainDoorMonster/AgressiveKnocking.mp3";
    const string Bang = "Assets/BedroomPrototype/Audios/Story/Door_Bang.wav";
    const string Toggle = "Assets/BedroomPrototype/Audios/UI/UI_Toggle.wav";
    const string Bedroom = "Assets/Scenes/BedroomPrototype_PlayerFigure.unity";

    [MenuItem("Tools/Bedroom Prototype/Feel Pass (door, window, light slider)")]
    public static void Run() => Debug.Log("Feel pass: " + Apply());

    public static string Apply()
    {
        string bang = MakeDoorBang();
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Bang);
        foreach (var guid in AssetDatabase.FindAssets("t:DoorEncounterConfig"))
        {
            var config = AssetDatabase.LoadAssetAtPath<DoorEncounterConfig>(AssetDatabase.GUIDToAssetPath(guid));
            config.openingAngle = -Mathf.Abs(config.openingAngle); config.doorBang = clip; EditorUtility.SetDirty(config);
        }
        var scene = EditorSceneManager.GetActiveScene().path == Bedroom ? EditorSceneManager.GetActiveScene() : EditorSceneManager.OpenScene(Bedroom);
        var panel = Object.FindAnyObjectByType<BedroomWindowPanel>(FindObjectsInactive.Include);
        panel.latchClick = AssetDatabase.LoadAssetAtPath<AudioClip>(Toggle); panel.latchClickVolume = .5f; EditorUtility.SetDirty(panel);
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);

        var ui = LocalizationEditorSettings.GetStringTableCollection(GameText.GameUI);
        if (ui.SharedData.GetEntry("settings.lightIntensity") == null) ui.SharedData.AddKey("settings.lightIntensity");
        ((StringTable)ui.GetTable("en")).AddEntry("settings.lightIntensity", "Light intensity");
        ((StringTable)ui.GetTable("vi")).AddEntry("settings.lightIntensity", "Cường độ ánh sáng");
        foreach (var t in ui.StringTables) EditorUtility.SetDirty(t); EditorUtility.SetDirty(ui.SharedData);
        AssetDatabase.SaveAssets();
        return bang + "; door configs inward with Door_Bang; window latch click; " + MainMenuRow();
    }

    // The loudest hit of the aggressive knocking, from just before its onset until it has died away (or the next hit
    // starts), resampled to 0.8 pitch (longer and lower), short fades, peak 0.95. 16-bit PCM WAV, same channels and rate.
    [MenuItem("Tools/Bedroom Prototype/Audio: Make Door Bang")]
    public static string MakeDoorBang()
    {
        var importer = (AudioImporter)AssetImporter.GetAtPath(Knocking); var settings = importer.defaultSampleSettings; var before = settings.loadType;
        if (before != AudioClipLoadType.DecompressOnLoad) { settings.loadType = AudioClipLoadType.DecompressOnLoad; importer.defaultSampleSettings = settings; importer.SaveAndReimport(); }
        try
        {
            var source = AssetDatabase.LoadAssetAtPath<AudioClip>(Knocking); source.LoadAudioData();
            int channels = source.channels, rate = source.frequency, frames = source.samples; var data = new float[frames * channels]; source.GetData(data, 0);
            float Mono(int f) { float m = 0; for (int c = 0; c < channels; c++) m = Mathf.Max(m, Mathf.Abs(data[f * channels + c])); return m; }
            int peak = 0; float top = 0; for (int f = 0; f < frames; f++) { float v = Mono(f); if (v > top) { top = v; peak = f; } }
            // Envelope in 5 ms windows.
            int win = Mathf.Max(1, rate / 200); float Env(int f) { float m = 0; for (int i = Mathf.Max(0, f - win / 2); i < Mathf.Min(frames, f + win / 2); i++) m = Mathf.Max(m, Mono(i)); return m; }
            int start = peak; while (start > 0 && peak - start < rate / 10 && Env(start) > top * .08f) start -= win / 2;
            start = Mathf.Max(0, start - rate / 200);
            int end = peak; bool quiet = false;
            while (end < frames - 1 && end - peak < rate * 9 / 10)
            {
                float e = Env(end); if (e < top * .15f) quiet = true; if (quiet && e > top * .5f) break; // the next hit
                if (e < top * .02f) break; end += win / 2;
            }
            end = Mathf.Min(end, frames - 1);
            // Resample to pitch 0.8: the output is 1 / 0.8 times as long; linear interpolation.
            const float pitch = .8f; int inLength = end - start, outLength = Mathf.CeilToInt(inLength / pitch); var output = new float[outLength * channels]; float outTop = 0;
            for (int o = 0; o < outLength; o++)
            {
                float at = start + o * pitch; int i0 = Mathf.Min((int)at, frames - 1), i1 = Mathf.Min(i0 + 1, frames - 1); float k = at - i0;
                float fade = Mathf.Min(1, o / (rate * .003f)) * Mathf.Min(1, (outLength - o) / (rate * .04f));
                for (int c = 0; c < channels; c++) { float v = Mathf.Lerp(data[i0 * channels + c], data[i1 * channels + c], k) * fade; output[o * channels + c] = v; outTop = Mathf.Max(outTop, Mathf.Abs(v)); }
            }
            float gain = outTop > 0 ? .95f / outTop : 1; for (int i = 0; i < output.Length; i++) output[i] *= gain;
            WriteWav(Bang, output, channels, rate);
            AssetDatabase.ImportAsset(Bang, ImportAssetOptions.ForceUpdate);
            // Same import as the other Story clips.
            var reference = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/BedroomPrototype/Audios/Story" }).Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(p => p != Bang);
            var bangImporter = (AudioImporter)AssetImporter.GetAtPath(Bang);
            if (reference != null) { var r = (AudioImporter)AssetImporter.GetAtPath(reference); bangImporter.defaultSampleSettings = r.defaultSampleSettings; bangImporter.forceToMono = r.forceToMono; bangImporter.loadInBackground = r.loadInBackground; bangImporter.SaveAndReimport(); }
            return "Door_Bang " + (outLength / (float)rate).ToString("F2") + " s from " + (start / (float)rate).ToString("F2") + "-" + (end / (float)rate).ToString("F2") + " s of the knocking (peak " + top.ToString("F2") + ")";
        }
        finally
        {
            if (before != AudioClipLoadType.DecompressOnLoad) { settings.loadType = before; importer.defaultSampleSettings = settings; importer.SaveAndReimport(); }
        }
    }

    static void WriteWav(string path, float[] samples, int channels, int rate)
    {
        using (var w = new BinaryWriter(File.Create(path)))
        {
            int bytes = samples.Length * 2;
            w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + bytes); w.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
            w.Write(System.Text.Encoding.ASCII.GetBytes("fmt ")); w.Write(16); w.Write((short)1); w.Write((short)channels); w.Write(rate); w.Write(rate * channels * 2); w.Write((short)(channels * 2)); w.Write((short)16);
            w.Write(System.Text.Encoding.ASCII.GetBytes("data")); w.Write(bytes);
            foreach (var s in samples) w.Write((short)Mathf.RoundToInt(Mathf.Clamp(s, -1, 1) * 32767));
        }
    }

    // Main menu: a "Light intensity" row after Brightness (same < > buttons). Six rows need 434 px: the title and Back
    // move out a little so nothing overlaps.
    static string MainMenuRow()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", OpenSceneMode.Additive);
        try
        {
            var panel = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<SettingsPanel>(true)).First(); var rows = (RectTransform)panel.rowsRoot;
            var existing = rows.Find("Row_LightIntensity"); if (existing) Object.DestroyImmediate(existing.gameObject);
            var brightness = rows.Find("Row_Brightness"); var row = Object.Instantiate(brightness.gameObject, rows); row.name = "Row_LightIntensity"; row.transform.SetSiblingIndex(brightness.GetSiblingIndex() + 1);
            Object.DestroyImmediate(row.GetComponent<BrightnessSelector>()); var selector = row.AddComponent<LightIntensitySelector>();
            var lower = row.transform.Find("Control/Darker"); var higher = row.transform.Find("Control/Brighter"); lower.name = "Lower"; higher.name = "Higher";
            selector.lower = lower.GetComponent<Button>(); selector.higher = higher.GetComponent<Button>(); selector.rowLabel = row.transform.Find("Label").GetComponent<TMP_Text>();
            selector.lowerLabel = lower.Find("Label").GetComponent<TMP_Text>(); selector.higherLabel = higher.Find("Label").GetComponent<TMP_Text>();
            var layout = rows.GetComponent<VerticalLayoutGroup>(); float spacing = layout ? layout.spacing : 10, height = 0; foreach (RectTransform r in rows) height += r.sizeDelta.y; height += spacing * (rows.childCount - 1);
            rows.sizeDelta = new Vector2(rows.sizeDelta.x, height);
            var title = (RectTransform)panel.transform.Find("Title"); var back = (RectTransform)panel.transform.Find("BackButton");
            float top = rows.anchoredPosition.y + height / 2, bottom = rows.anchoredPosition.y - height / 2;
            if (title) title.anchoredPosition = new Vector2(title.anchoredPosition.x, Mathf.Max(title.anchoredPosition.y, top + 8 + title.sizeDelta.y / 2));
            if (back) back.anchoredPosition = new Vector2(back.anchoredPosition.x, Mathf.Min(back.anchoredPosition.y, bottom - 16 - back.sizeDelta.y / 2));
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            return "main menu row added (" + rows.childCount + " rows, " + height + " px; title y " + (title ? title.anchoredPosition.y : 0) + ", back y " + (back ? back.anchoredPosition.y : 0) + ")";
        }
        finally { EditorSceneManager.CloseScene(scene, true); }
    }
}
