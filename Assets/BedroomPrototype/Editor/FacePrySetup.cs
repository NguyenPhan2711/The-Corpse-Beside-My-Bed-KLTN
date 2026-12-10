using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Builds the Day 3 face-glass activity in the open bedroom scene: the metal ruler (a thin box, there is no ruler prop),
// the spot on the bed, the close-up over the face, a trigger collider on each face piece and the developer button.
// Safe to run again; the rig is rebuilt.
public static class FacePrySetup
{
    [MenuItem("Tools/Bedroom Prototype/Set Up Face Glass Activity")]
    public static string Apply()
    {
        var phases = Object.FindAnyObjectByType<BedroomPhaseController>(); var glass = phases.corpse.reveal;
        var activity = phases.GetComponent<FacePryActivity>(); if (!activity) activity = phases.gameObject.AddComponent<FacePryActivity>();
        activity.phases = phases; activity.glass = glass; activity.font = phases.ui.nightScreens.font; phases.facePry = activity;
        var old = phases.transform.Find("Face glass rig"); if (old) Object.DestroyImmediate(old.gameObject);
        var rig = new GameObject("Face glass rig").transform; rig.SetParent(phases.transform, false);

        string matPath = "Assets/BedroomPrototype/Gameplay/Lighting/MetalRuler.mat"; var metal = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (!metal) { metal = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(metal, matPath); }
        metal.SetColor("_BaseColor", new Color(.62f, .64f, .66f)); metal.SetFloat("_Metallic", .85f); metal.SetFloat("_Smoothness", .55f); EditorUtility.SetDirty(metal);
        var desk = Ruler(rig, "Metal ruler (desk)", metal); desk.transform.position = new Vector3(.72f, .838f, 2.0f); desk.transform.rotation = Quaternion.Euler(0, 22, 0);
        var take = desk.AddComponent<FacePryInteractable>(); take.activity = activity; take.kind = FacePryInteractable.Kind.Ruler;
        var reach = desk.AddComponent<BoxCollider>(); reach.isTrigger = true; reach.size = new Vector3(1.2f, 40, 5); reach.center = new Vector3(0, 18, 0); // in the ruler's scaled space: about 36 x 12 x 15 cm
        activity.rulerOnDesk = desk;
        var hand = Ruler(rig, "Metal ruler (in hand)", metal); hand.transform.localScale = new Vector3(.03f, .003f, .30f); hand.SetActive(false); activity.rulerInHand = hand.transform;

        var bed = new GameObject("Sit on the bed (next to the corpse)"); bed.transform.SetParent(rig, false); bed.transform.position = new Vector3(-1.15f, .78f, .35f);
        var sit = bed.AddComponent<FacePryInteractable>(); sit.activity = activity; sit.kind = FacePryInteractable.Kind.Bed; var box = bed.AddComponent<BoxCollider>(); box.isTrigger = true; box.size = new Vector3(.7f, .35f, 1.1f);

        // Close-up: from the player's side of the bed, a little above, looking down at the face.
        var head = glass.fragments.Aggregate(Vector3.zero, (sum, f) => sum + f.bounds.center) / glass.fragments.Length; var shot = new GameObject("Close-up over the face").transform; shot.SetParent(rig, false);
        shot.position = head + new Vector3(.13f, .27f, -.07f); shot.rotation = Quaternion.LookRotation(head - shot.position, Vector3.forward); /* head at the top of the view */ activity.closeUp = shot;

        foreach (var f in glass.fragments)
        {
            var c = f.GetComponent<MeshCollider>(); if (!c) c = f.gameObject.AddComponent<MeshCollider>();
            c.sharedMesh = f.GetComponent<MeshFilter>().sharedMesh; c.convex = true; c.isTrigger = true; EditorUtility.SetDirty(c);
        }
        var hud = Object.FindAnyObjectByType<NarrativeDebugHUD>(FindObjectsInactive.Include); const string name = "Day 3: remove all face glass";
        if (!hud.panel.transform.Find(name))
        {
            var template = hud.panel.GetComponentsInChildren<UnityEngine.UI.Button>(true).Last(); var b = Object.Instantiate(template, template.transform.parent); b.name = name; b.GetComponentInChildren<TMP_Text>(true).text = name;
            while (b.onClick.GetPersistentEventCount() > 0) UnityEventTools.RemovePersistentListener(b.onClick, 0); UnityEventTools.AddPersistentListener(b.onClick, hud.Day3RemoveGlass);
            ((RectTransform)hud.panel.transform).sizeDelta += new Vector2(0, 50);
        }
        foreach (var o in new Object[] { activity, phases }) EditorUtility.SetDirty(o);
        AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(phases.gameObject.scene); EditorSceneManager.SaveScene(phases.gameObject.scene);
        return "face pieces with colliders " + glass.fragments.Count(f => f.GetComponent<MeshCollider>()) + ", head " + head.ToString("F2") + " | T19: " + MorningFixesSetup.Apply(); // the T19 spot, close-up and texts on top of the rebuilt rig
    }
    static GameObject Ruler(Transform parent, string name, Material metal)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube); go.name = name; Object.DestroyImmediate(go.GetComponent<Collider>()); go.transform.SetParent(parent, false);
        go.transform.localScale = new Vector3(.30f, .003f, .03f); var r = go.GetComponent<MeshRenderer>(); r.sharedMaterial = metal; r.shadowCastingMode = ShadowCastingMode.Off; return go;
    }
}
