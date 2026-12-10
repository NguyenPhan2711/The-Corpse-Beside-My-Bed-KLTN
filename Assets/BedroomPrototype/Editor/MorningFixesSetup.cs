using System.Linq;
using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization.Tables;

// T19 morning fixes in the open bedroom scene (safe to run again; nothing is rebuilt):
// - the desk seat only reacts to the chair seat and a thin trigger on the desk's front edge, within 0.9 m (flat);
// - the Day 3 face-glass spot moves from the bed onto the corpse ([E] Lean over him), and the close-up becomes a standing
//   view from the head of the bed, looking down at the face;
// - the GameUI table: the new drag help line (prompt.pry) and prompt.leanOver.
public static class MorningFixesSetup
{
    const float SeatReach = .9f;
    [MenuItem("Tools/Bedroom Prototype/T19 Morning Fixes")]
    public static string Apply()
    {
        var phases = Object.FindAnyObjectByType<BedroomPhaseController>(); var activity = phases.facePry; var glass = phases.corpse.reveal;
        var seats = Object.FindObjectsByType<BedroomInteractable>(FindObjectsInactive.Include).Where(b => b.action == BedroomInteractable.Action.SitAtDesk).ToArray();
        var chair = seats.First(b => b.name == "Chair"); var desk = seats.First(b => b.name == "Study desk");

        // Chair: the seat only.
        var seat = chair.GetComponentsInChildren<Collider>(true).First(c => c.name == "Seat");
        Undo.RecordObject(chair, "T19 desk seat"); chair.onlyColliders = new[] { seat }; chair.maxDistance = SeatReach; EditorUtility.SetDirty(chair);

        // Desk: a thin trigger along the front edge (the side facing the chair), the desktop itself no longer counts.
        var top = desk.GetComponentsInChildren<Collider>(true).First(c => c.name == "Desktop").bounds;
        var edge = desk.transform.Find("Desk sit zone (front edge)"); if (!edge) { edge = new GameObject("Desk sit zone (front edge)").transform; edge.SetParent(desk.transform, false); }
        edge.position = new Vector3(seat.bounds.center.x, top.center.y, top.min.z - .01f); edge.rotation = Quaternion.identity;
        var box = edge.GetComponent<BoxCollider>(); if (!box) box = edge.gameObject.AddComponent<BoxCollider>(); box.isTrigger = true; box.center = Vector3.zero;
        var s = edge.lossyScale; box.size = new Vector3(.80f / s.x, (top.size.y + .06f) / s.y, .08f / s.z);
        Undo.RecordObject(desk, "T19 desk seat"); desk.onlyColliders = new Collider[] { box }; desk.maxDistance = SeatReach; EditorUtility.SetDirty(desk);

        // Day 3: [E] at the corpse (head and chest), then stand at the head of the bed looking down at the face.
        var spot = activity.transform.GetComponentsInChildren<FacePryInteractable>(true).First(i => i.kind == FacePryInteractable.Kind.Bed);
        spot.name = "Lean over the corpse (face glass)";
        var head = glass.fragments.Aggregate(Vector3.zero, (sum, f) => sum + f.bounds.center) / glass.fragments.Length;
        spot.transform.position = new Vector3(head.x, .86f, head.z - .38f); var spotBox = spot.GetComponent<BoxCollider>(); spotBox.center = Vector3.zero; spotBox.size = new Vector3(.6f, .34f, .95f);
        EditorUtility.SetDirty(spot.transform); EditorUtility.SetDirty(spotBox);
        var shot = activity.closeUp; shot.name = "Close-up from the head of the bed";
        shot.position = new Vector3(head.x, 1.65f, head.z + .45f);
        var down = head - shot.position; shot.rotation = Quaternion.LookRotation(down, Vector3.up); // no roll; seen from behind the head the forehead is at the bottom of the view
        EditorUtility.SetDirty(shot); activity.closeUpFov = 28; activity.lookRange = 7; EditorUtility.SetDirty(activity);
        float angle = Vector3.Angle(down, Vector3.ProjectOnPlane(down, Vector3.up));

        // Text.
        var ui = LocalizationEditorSettings.GetStringTableCollection("GameUI");
        Set(ui, "prompt.pry", "Hold left mouse on a glass piece and drag it away from his face.", "Giữ chuột trái lên một mảnh kính rồi kéo nó ra khỏi mặt anh ấy.");
        Set(ui, "prompt.leanOver", "[E] Lean over him", "[E] Cúi xuống bên hắn");

        EditorSceneManager.MarkSceneDirty(phases.gameObject.scene); EditorSceneManager.SaveScene(phases.gameObject.scene); AssetDatabase.SaveAssets();
        return "seat " + seat.bounds.center.ToString("F2") + ", desk edge " + box.bounds.center.ToString("F2") + " size " + box.bounds.size.ToString("F2") + ", face " + head.ToString("F2") + ", close-up " + shot.position.ToString("F2") + " looking " + angle.ToString("F0") + " deg down, distance " + down.magnitude.ToString("F2") + ", spot " + spotBox.bounds.center.ToString("F2");
    }
    static void Set(StringTableCollection collection, string key, string en, string vi)
    {
        foreach (var (code, value) in new[] { ("en", en), ("vi", vi) })
        {
            var table = (StringTable)collection.GetTable(code); var entry = table.GetEntry(key);
            if (entry == null) table.AddEntry(key, value); else entry.Value = value;
            EditorUtility.SetDirty(table);
        }
        EditorUtility.SetDirty(collection.SharedData);
    }
}
