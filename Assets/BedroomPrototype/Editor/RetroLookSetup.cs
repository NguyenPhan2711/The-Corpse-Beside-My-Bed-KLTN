using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// One-time setup of the retro look: the settings asset, the dither feature on the URP renderers and the RetroLook
// component in the open bedroom scene. Safe to run again.
public static class RetroLookSetup
{
    const string Folder = "Assets/BedroomPrototype/Rendering";
    const string SettingsPath = Folder + "/RetroLookSettings.asset", ShaderPath = Folder + "/RetroDither.shader";
    static readonly string[] Pipelines = { "Assets/Settings/PC_RPAsset.asset", "Assets/Settings/Mobile_RPAsset.asset" };

    [MenuItem("Tools/Bedroom Prototype/Set Up Retro Look")]
    public static string Apply()
    {
        var log = new System.Text.StringBuilder();
        var settings = AssetDatabase.LoadAssetAtPath<RetroLookSettings>(SettingsPath);
        if (!settings) { settings = ScriptableObject.CreateInstance<RetroLookSettings>(); AssetDatabase.CreateAsset(settings, SettingsPath); log.AppendLine("created settings"); }
        var shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);

        foreach (var path in Pipelines)
        {
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path); if (!pipeline) continue;
            var list = new SerializedObject(pipeline).FindProperty("m_RendererDataList");
            var main = list.arraySize > 0 ? list.GetArrayElementAtIndex(0).objectReferenceValue as ScriptableRendererData : null;
            if (!main) continue;
            var existing = main.rendererFeatures.OfType<RetroDitherFeature>().FirstOrDefault();
            if (existing) { if (existing.shader != shader) { existing.shader = shader; EditorUtility.SetDirty(existing); } continue; }
            var feature = ScriptableObject.CreateInstance<RetroDitherFeature>(); feature.name = "RetroDither"; feature.shader = shader;
            AssetDatabase.AddObjectToAsset(feature, main);
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out _, out long localId);
            var rso = new SerializedObject(main);
            var features = rso.FindProperty("m_RendererFeatures"); features.arraySize++; features.GetArrayElementAtIndex(features.arraySize - 1).objectReferenceValue = feature;
            var map = rso.FindProperty("m_RendererFeatureMap"); map.arraySize++; map.GetArrayElementAtIndex(map.arraySize - 1).longValue = localId;
            rso.ApplyModifiedPropertiesWithoutUndo(); main.SetDirty(); EditorUtility.SetDirty(main);
            log.AppendLine($"{main.name}: added RetroDither feature");
        }
        AssetDatabase.SaveAssets();

        var phases = Object.FindAnyObjectByType<BedroomPhaseController>();
        if (!phases) return log.Append("no BedroomPhaseController in the open scene").ToString();
        var look = phases.GetComponent<RetroLook>();
        if (!look) { look = phases.gameObject.AddComponent<RetroLook>(); log.AppendLine("added RetroLook to " + phases.name); }
        look.settings = settings; look.view = phases.view; look.laptop = phases.ui ? phases.ui.laptop : null;
        EditorUtility.SetDirty(look);
        EditorSceneManager.MarkSceneDirty(phases.gameObject.scene); EditorSceneManager.SaveScene(phases.gameObject.scene);
        return log.Append($"RetroLook: view={look.view?.name} laptop={(look.laptop ? look.laptop.name : "none")}").ToString();
    }
}
