using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Builds the Day 2 torn-drawing puzzle in the open bedroom scene: art import settings, the six scraps in the room, the pile
// on the desk, the assembly view, the Day 2 wake-up and the developer buttons. Safe to run again; the scraps are rebuilt
// (moves made by hand are lost).
public static class TornDrawingSetup
{
    const string Art = "Assets/BedroomPrototype/Gameplay/Puzzles/Art/", Materials = "Assets/BedroomPrototype/Gameplay/Puzzles/Materials/";
    const float MetresPerPixel = .00034f; // the whole sheet would be about 41 x 31 cm

    // piece, thought (Morning table), position of the paper, turn, tilt, trigger size
    static readonly (int piece, string key, Vector3 at, float turn, Vector3 trigger)[] Spots =
    {
        (0, "", new Vector3(.26f, .012f, 1.02f), 25, new Vector3(.34f, .16f, .34f)),               // floor by the bed
        (1, "d2.find.bed", new Vector3(-.20f, .012f, -.42f), 100, new Vector3(.34f, .16f, .36f)),   // half under the bed's edge
        (2, "d2.find.bin", new Vector3(1.88f, .012f, -1.92f), -35, new Vector3(.34f, .16f, .34f)),  // in front of the trash bag
        (3, "d2.find.drawer", new Vector3(.62f, .972f, 2.36f), 12, new Vector3(.26f, .12f, .26f)),  // on the textbooks on the desk
        (4, "d2.find.laptop", new Vector3(.89f, .828f, 2.51f), 60, new Vector3(.22f, .14f, .20f)),  // sticking out behind the laptop
        (5, "d2.find.window", new Vector3(-.28f, 1.046f, 2.67f), 8, new Vector3(.26f, .14f, .20f)), // windowsill
    };

    [MenuItem("Tools/Bedroom Prototype/Set Up Torn Drawing")]
    public static string Apply()
    {
        var log = new StringBuilder(); var phases = Object.FindAnyObjectByType<BedroomPhaseController>(); if (!phases) return "no BedroomPhaseController in the open scene";
        ImportArt(log);
        var puzzle = phases.GetComponent<TornDrawingPuzzle>(); if (!puzzle) puzzle = phases.gameObject.AddComponent<TornDrawingPuzzle>();
        var view = phases.GetComponent<TornDrawingView>(); if (!view) view = phases.gameObject.AddComponent<TornDrawingView>();
        puzzle.phases = phases; puzzle.view = view; phases.tornDrawing = puzzle;
        view.fullDrawing = Load<Sprite>("ChildDrawing.png"); view.pieceSprites = Enumerable.Range(0, 6).Select(i => Load<Sprite>("ChildDrawing_Piece" + i + ".png")).ToArray(); view.layoutFile = Load<TextAsset>("ChildDrawing_Pieces.json"); view.font = phases.ui.nightScreens.font;

        if (!AssetDatabase.IsValidFolder(Materials.TrimEnd('/'))) AssetDatabase.CreateFolder("Assets/BedroomPrototype/Gameplay/Puzzles", "Materials");
        var old = phases.transform.Find("Torn drawing rig"); if (old) Object.DestroyImmediate(old.gameObject);
        var rig = new GameObject("Torn drawing rig").transform; rig.SetParent(phases.transform, false); puzzle.scraps = new TornPaperScrap[6];
        foreach (var spot in Spots)
        {
            var go = new GameObject("Torn piece " + spot.piece); go.transform.SetParent(rig, false); go.transform.position = spot.at;
            var scrap = go.AddComponent<TornPaperScrap>(); scrap.puzzle = puzzle; scrap.piece = spot.piece; scrap.lineKey = spot.key; scrap.paper = Paper(go.transform, spot.piece, Vector3.zero, spot.turn); scrap.paper.enabled = false;
            var box = go.AddComponent<BoxCollider>(); box.isTrigger = true; box.size = spot.trigger; box.center = new Vector3(0, spot.trigger.y / 2 - .01f, 0); box.enabled = false; scrap.trigger = box;
            puzzle.scraps[spot.piece] = scrap;
        }
        var pile = new GameObject("Collected pieces (desk)"); pile.transform.SetParent(rig, false); pile.transform.position = new Vector3(.74f, .842f, 2.08f);
        var desk = pile.AddComponent<TornDrawingDesk>(); desk.puzzle = puzzle; var reach = pile.AddComponent<BoxCollider>(); reach.isTrigger = true; reach.size = new Vector3(.40f, .12f, .32f); reach.center = new Vector3(0, .05f, 0);
        for (int i = 0; i < 6; i++) Paper(pile.transform, i, new Vector3((i % 3 - 1) * .045f, i * .0015f, (i % 2) * .05f - .025f), i * 67);
        pile.SetActive(false); puzzle.deskPile = pile;

        var focus = new GameObject("The Truth (look target)").transform; focus.SetParent(rig, false); focus.position = Object.FindAnyObjectByType<TheTruthDoodleAnimator>().face.bounds.center; puzzle.truthFocus = focus;

        // Day 2 wakes up in bed like Day 1, with [E] Get up from the start. Messages are a Day 1 thing.
        var two = phases.opening.days[1]; two.enabled = true; two.blinkIntro = false; two.requireLookCloser = false; two.thoughts = null; two.deskObjective = false;
        foreach (var d in phases.opening.days.Skip(1)) { d.wakeThought = null; d.messagesObjective = false; }
        var light = phases.timeOfDayLighting; var stones = light.milestones.ToList(); foreach (var m in stones.Where(m => m.kind == TimeOfDayLightingController.MilestoneKind.LaptopReply)) m.day = 1;
        if (!stones.Any(m => m.id == "drawing")) stones.Add(new TimeOfDayLightingController.StoryMilestone { id = "drawing", day = 2, kind = TimeOfDayLightingController.MilestoneKind.ObjectiveComplete, messageOrObjectiveId = puzzle.objectiveId, weight = 2 });
        light.milestones = stones.ToArray();

        var hud = Object.FindAnyObjectByType<NarrativeDebugHUD>(FindObjectsInactive.Include); Button(hud, "Day 2: give all pieces", hud.Day2GiveAllPieces); Button(hud, "Day 2: complete puzzle", hud.Day2CompletePuzzle);
        foreach (var o in new Object[] { puzzle, view, phases, phases.opening, light }) EditorUtility.SetDirty(o);
        AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(phases.gameObject.scene); EditorSceneManager.SaveScene(phases.gameObject.scene);
        log.AppendLine("scraps " + puzzle.scraps.Count(s => s) + ", sprites " + view.pieceSprites.Count(s => s) + ", layout " + view.layoutFile + ", full " + view.fullDrawing); return log.ToString();
    }

    static void ImportArt(StringBuilder log)
    {
        foreach (var name in new[] { "ChildDrawing.png" }.Concat(Enumerable.Range(0, 6).Select(i => "ChildDrawing_Piece" + i + ".png")))
        {
            var t = (TextureImporter)AssetImporter.GetAtPath(Art + name); var platform = t.GetDefaultPlatformTextureSettings();
            if (t.textureType == TextureImporterType.Sprite && t.filterMode == FilterMode.Point && platform.textureCompression == TextureImporterCompression.Uncompressed && !t.mipmapEnabled) continue;
            t.textureType = TextureImporterType.Sprite; t.spriteImportMode = SpriteImportMode.Single; t.filterMode = FilterMode.Point; t.mipmapEnabled = false; t.alphaIsTransparency = true; t.wrapMode = TextureWrapMode.Clamp; t.npotScale = TextureImporterNPOTScale.None;
            var s = new TextureImporterSettings(); t.ReadTextureSettings(s); s.spriteMeshType = SpriteMeshType.FullRect; t.SetTextureSettings(s);
            platform.textureCompression = TextureImporterCompression.Uncompressed; platform.maxTextureSize = 2048; t.SetPlatformTextureSettings(platform); t.SaveAndReimport(); log.AppendLine("imported " + name);
        }
    }
    static Renderer Paper(Transform parent, int piece, Vector3 local, float turn)
    {
        var texture = Load<Texture2D>("ChildDrawing_Piece" + piece + ".png"); string path = Materials + "TornPiece" + piece + ".mat"; var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material) { material = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(material, path); }
        material.SetTexture("_BaseMap", texture); material.SetFloat("_AlphaClip", 1); material.SetFloat("_Cutoff", .5f); material.EnableKeyword("_ALPHATEST_ON"); material.SetFloat("_Cull", (float)CullMode.Off); material.SetFloat("_Smoothness", 0); material.renderQueue = (int)RenderQueue.AlphaTest; material.doubleSidedGI = true; EditorUtility.SetDirty(material);
        var quad = GameObject.CreatePrimitive(PrimitiveType.Quad); quad.name = "Paper " + piece; Object.DestroyImmediate(quad.GetComponent<Collider>()); quad.transform.SetParent(parent, false);
        quad.transform.localPosition = local; quad.transform.localRotation = Quaternion.Euler(90, turn, 0); quad.transform.localScale = new Vector3(texture.width, texture.height, 1) * MetresPerPixel; quad.transform.localScale = new Vector3(quad.transform.localScale.x, quad.transform.localScale.y, 1);
        var r = quad.GetComponent<MeshRenderer>(); r.sharedMaterial = material; r.shadowCastingMode = ShadowCastingMode.Off; return r;
    }
    static void Button(NarrativeDebugHUD hud, string name, UnityEngine.Events.UnityAction action)
    {
        if (hud.panel.transform.Find(name)) return;
        var template = hud.panel.GetComponentsInChildren<UnityEngine.UI.Button>(true).Last(); var copy = Object.Instantiate(template, template.transform.parent); copy.name = name; copy.GetComponentInChildren<TMP_Text>(true).text = name;
        while (copy.onClick.GetPersistentEventCount() > 0) UnityEventTools.RemovePersistentListener(copy.onClick, 0); UnityEventTools.AddPersistentListener(copy.onClick, action);
        ((RectTransform)hud.panel.transform).sizeDelta += new Vector2(0, 50); EditorUtility.SetDirty(copy);
    }
    static T Load<T>(string name) where T : Object => AssetDatabase.LoadAssetAtPath<T>(Art + name);
}
