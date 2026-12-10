using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization.Tables;

// T14 out of bed. Tools > Bedroom Prototype > Night: Out Of Bed Setup. Safe to run again.
// - "OutOfBedWarning" under the bed (at the under-bed monster's hidden spot): two 3D sources set up like its scratching
//   source, Amb_FloorCreak_01 and Breath_Out at pitch 0.7, assigned to the director's 12 s warning.
// - The under-bed monster goes straight to the lose screen when it catches a standing player (decided from screenshots).
// - ThreatCues keys cue.getBackToBed and cue.outOfBedWarn (EN/VI).
public static class OutOfBedSetup
{
    const string Creak = "Assets/BedroomPrototype/Audios/Ambience/Amb_FloorCreak_01.wav";
    const string Breath = "Assets/BedroomPrototype/Audios/Player/Breath_Out.wav";
    const string Bedroom = "Assets/Scenes/BedroomPrototype_PlayerFigure.unity";

    [MenuItem("Tools/Bedroom Prototype/Night: Out Of Bed Setup")]
    public static void Run() => Debug.Log("Out of bed setup: " + Apply());

    public static string Apply()
    {
        var scene = EditorSceneManager.GetActiveScene().path == Bedroom ? EditorSceneManager.GetActiveScene() : EditorSceneManager.OpenScene(Bedroom);
        var director = Object.FindAnyObjectByType<BedroomEncounterDirector>(FindObjectsInactive.Include);
        var under = director.underBed; var template = under.scratchingSource;
        var holder = director.transform.Find("OutOfBedWarning");
        if (!holder) { holder = new GameObject("OutOfBedWarning").transform; holder.SetParent(director.transform, false); }
        holder.position = under.hiddenPosition.position;
        var sources = holder.GetComponents<AudioSource>();
        AudioSource Source(int i) => i < sources.Length ? sources[i] : holder.gameObject.AddComponent<AudioSource>();
        var creak = Source(0); var breath = Source(1);
        Copy(template, creak, AssetDatabase.LoadAssetAtPath<AudioClip>(Creak), 1, .8f);
        Copy(template, breath, AssetDatabase.LoadAssetAtPath<AudioClip>(Breath), .7f, .45f);
        director.outOfBedCreakSource = creak; director.outOfBedBreathSource = breath; EditorUtility.SetDirty(director);
        under.lungeWhenCaughtStanding = false; EditorUtility.SetDirty(under);
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);

        var cues = LocalizationEditorSettings.GetStringTableCollection(GameText.Cues);
        Add(cues, "cue.getBackToBed", "Get back in bed!", "Quay lại giường!");
        Add(cues, "cue.outOfBedWarn", "You shouldn't be out of bed.", "Không nên rời khỏi giường.");
        foreach (var t in cues.StringTables) EditorUtility.SetDirty(t); EditorUtility.SetDirty(cues.SharedData);
        AssetDatabase.SaveAssets();
        return "warning sources at " + holder.position + " (creak " + (creak.clip ? creak.clip.length.ToString("F2") : "missing") + " s, breath " + (breath.clip ? breath.clip.length.ToString("F2") : "missing") + " s); cue keys added";
    }

    static void Copy(AudioSource from, AudioSource to, AudioClip clip, float pitch, float volume)
    {
        to.clip = clip; to.pitch = pitch; to.volume = volume; to.loop = false; to.playOnAwake = false;
        to.outputAudioMixerGroup = from.outputAudioMixerGroup; to.spatialBlend = from.spatialBlend; to.rolloffMode = from.rolloffMode;
        to.minDistance = from.minDistance; to.maxDistance = from.maxDistance; to.dopplerLevel = from.dopplerLevel; to.spread = from.spread; to.priority = from.priority;
        if (from.rolloffMode == AudioRolloffMode.Custom) to.SetCustomCurve(AudioSourceCurveType.CustomRolloff, from.GetCustomCurve(AudioSourceCurveType.CustomRolloff));
        EditorUtility.SetDirty(to);
    }

    static void Add(StringTableCollection collection, string key, string en, string vi)
    {
        if (collection.SharedData.GetEntry(key) == null) collection.SharedData.AddKey(key);
        ((StringTable)collection.GetTable("en")).AddEntry(key, en); ((StringTable)collection.GetTable("vi")).AddEntry(key, vi);
    }
}
