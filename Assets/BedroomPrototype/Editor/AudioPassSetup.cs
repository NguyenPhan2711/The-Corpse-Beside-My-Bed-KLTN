using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Localization.Components;
using UnityEngine.Localization.Tables;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// "Audio: ambience + SFX pass": import settings for the WAVs in Audios/, the MainMixer (Ambience / SFX / UI under Master),
// Resources/GameAudio, the room ambience rig, every clip in the bedroom scene and the main menu Credits page.
// Safe to run again. The monster clips (the MP3s in the encounter configs) are left as they are.
public static class AudioPassSetup
{
    const string AudioRoot = "Assets/BedroomPrototype/Audios", MixerPath = "Assets/BedroomPrototype/Audio/MainMixer.mixer";
    const string SettingsPath = "Assets/BedroomPrototype/Gameplay/Resources/GameAudio.asset", MenuScene = "Assets/Scenes/MainMenu.unity";
    static readonly string[] Folders = { "Ambience", "Player", "Story", "UI" };

    static readonly (string key, string en, string vi)[] Keys =
    {
        ("credits.game", "A game by", "Một trò chơi của"),
        ("credits.gameLines", "Phan Trung Nguyên\nDuy Tân University", "Phan Trung Nguyên\nĐại học Duy Tân"),
        ("credits.advisor", "Advisor", "Giảng viên hướng dẫn"),
        ("credits.advisorLines", "ThS. Nguyễn Minh Đức", "ThS. Nguyễn Minh Đức"),
        ("credits.audio", "Audio", "Âm thanh"),
        ("credits.audioLines", AudioLines("All other sounds synthesised for this game by Phan Trung Nguyên."),
                               AudioLines("Các âm thanh còn lại do Phan Trung Nguyên tự tổng hợp cho trò chơi này.")),
        ("credits.art", "3D models", "Mô hình 3D"),
        ("credits.artLines", "MB-Lab - github.com/animate1978/MB-Lab\n\"Low Poly Male Base (Slender)\" - Sketchfab",
                             "MB-Lab - github.com/animate1978/MB-Lab\n\"Low Poly Male Base (Slender)\" - Sketchfab"),
        ("credits.font", "Font", "Phông chữ"),
        ("credits.fontLines", "Tiny5 - Copyright 2022-2024 The Tiny5 Project Authors\nSIL Open Font License 1.1 - Google Fonts",
                              "Tiny5 - Copyright 2022-2024 The Tiny5 Project Authors\nSIL Open Font License 1.1 - Google Fonts"),
    };
    // From Audios/CREDITS_Audio.md ("Credit lines"), with plain quotes and dashes for the pixel font.
    static string AudioLines(string last) => string.Join("\n", new[]
    {
        "\"raininwoods.aiff\" by klangfabrik (freesound.org) - CC0 - via ESC-50",
        "\"rain_session_27sec_2006.wav\" by vibe_crc (freesound.org) - CC0 - via ESC-50",
        "\"Wind and Sprinkling Rain\" by asbestos bill (freesound.org) - CC0 - via ESC-50",
        "\"medium heavey rain.wav\" by Walter_Odington (freesound.org) - CC0 - via ESC-50",
        "\"rain.wav\" by schafferdavid (freesound.org) - CC0 - via ESC-50",
        "Red Eclipse sounds/ambience/windy.ogg - Quinton \"quin\" Reeves, Alex \"blackshoe\" Anguix (Red Eclipse) - CC-BY-SA 4.0",
        "\"Old Scots Clock - Ticking.wav\" by fauxpress (freesound.org) - CC0 - via ESC-50",
        "Red Eclipse distant_cars.ogg (from Freesound) - fresco & WIM (Freesound 34522/34523/26173) - CC-BY",
        "\"Creaking Floorboard.wav\" by Benboncan (freesound.org) - CC-BY - via ESC-50",
        "\"CrDr_005.wav\" by tec studios (freesound.org) - CC0 - via ESC-50",
        "\"20120720Thunder.wav\" by daveincamas (freesound.org) - CC0 - via ESC-50",
        "\"Breath Human Sci.wav\" by cidchili (freesound.org) - CC0 - via ESC-50",
        "\"Breath human Sci2.wav\" by cidchili (freesound.org) - CC0 - via ESC-50",
        "Interface sounds by Kenney (kenney.nl) - CC0",
        "\"Computer Mouse Clicks\" by YOH (freesound.org) - CC0 - via ESC-50",
        "\"creaking door.wav\" by Bratok999 (freesound.org) - CC0 - via ESC-50",
        "\"Breaking Glass #3.wav\" by Agaxly (freesound.org) - CC0 - via ESC-50",
        "\"Breaking Glass #1.wav\" by Agaxly (freesound.org) - CC0 - via ESC-50",
        "\"Keyboard Typing.wav\" by jpkweli (freesound.org) - CC0 - via ESC-50",
        "\"Generic Alarm Clock\" by Yoyodaman234 (freesound.org) - CC0 - via ESC-50",
        "ESC-50 dataset: K. J. Piczak, 2015.",
        last,
    });

    [MenuItem("Tools/Bedroom Prototype/Audio Pass Setup")]
    public static string Apply()
    {
        var log = new StringBuilder();
        log.Append(ImportSettings()).Append("; ");
        var mixer = EnsureMixer(); log.Append("mixer groups ").Append(mixer.FindMatchingGroups("Master").Length).Append("; ");
        var settings = EnsureSettings(mixer);
        AddKeys(GameText.GameUI, Keys); AddKeys(GameText.Menu, new[] { ("credits", "Credits", "Ghi công") });
        log.Append(BedroomScene(settings)).Append("; ");
        log.Append(MainMenuCredits());
        AssetDatabase.SaveAssets();
        Debug.Log("[AudioPassSetup] " + log); return log.ToString();
    }

    static AudioClip Clip(string name)
    {
        foreach (var folder in Folders) { var c = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioRoot + "/" + folder + "/" + name + ".wav"); if (c) return c; }
        throw new Exception("No clip " + name);
    }

    // Loops over 10 s stream; everything else is decompressed into memory from Vorbis (quality 70). Looping is set on the sources.
    static string ImportSettings()
    {
        int streamed = 0, inMemory = 0;
        foreach (var folder in Folders)
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { AudioRoot + "/" + folder }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid); if (!path.EndsWith(".wav")) continue;
                var importer = (AudioImporter)AssetImporter.GetAtPath(path); var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                bool stream = Path.GetFileNameWithoutExtension(path).Contains("_Loop") && clip.length > 10;
                var s = importer.defaultSampleSettings;
                s.loadType = stream ? AudioClipLoadType.Streaming : AudioClipLoadType.CompressedInMemory;
                s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = .7f; s.preloadAudioData = !stream;
                importer.defaultSampleSettings = s; importer.loadInBackground = stream;
                if (stream) streamed++; else inMemory++;
                importer.SaveAndReimport();
            }
        return "import: " + streamed + " streamed, " + inMemory + " in memory";
    }

    // AudioMixerController is internal: it is created through reflection, once.
    static AudioMixer EnsureMixer()
    {
        var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath); if (mixer) return mixer;
        Directory.CreateDirectory(Path.GetDirectoryName(MixerPath));
        var type = typeof(AudioImporter).Assembly.GetType("UnityEditor.Audio.AudioMixerController");
        const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
        var controller = type.GetMethod("CreateMixerControllerAtPath", all).Invoke(null, new object[] { MixerPath });
        var master = type.GetProperty("masterGroup", all).GetValue(controller);
        foreach (var name in new[] { "Ambience", "SFX", "UI" })
        {
            var group = type.GetMethod("CreateNewGroup", all).Invoke(controller, new object[] { name, false });
            type.GetMethod("AddChildToParent", all).Invoke(controller, new[] { group, master });
            try { type.GetMethod("AddGroupToCurrentView", all).Invoke(controller, new[] { group }); } catch (TargetInvocationException) { } // a new mixer has no view yet; only the Mixer window cares
        }
        EditorUtility.SetDirty((Object)controller); AssetDatabase.SaveAssets();
        return AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
    }

    static GameAudio EnsureSettings(AudioMixer mixer)
    {
        var s = AssetDatabase.LoadAssetAtPath<GameAudio>(SettingsPath);
        if (!s) { s = ScriptableObject.CreateInstance<GameAudio>(); AssetDatabase.CreateAsset(s, SettingsPath); }
        s.mixer = mixer; s.ambience = mixer.FindMatchingGroups("Master/Ambience")[0]; s.sfx = mixer.FindMatchingGroups("Master/SFX")[0]; s.ui = mixer.FindMatchingGroups("Master/UI")[0];
        s.hover = Clip("UI_Hover"); s.click = Clip("UI_Click"); s.back = Clip("UI_Back"); s.toggle = Clip("UI_Toggle");
        s.pauseOpen = Clip("UI_Pause_Open"); s.pauseClose = Clip("UI_Pause_Close");
        EditorUtility.SetDirty(s); return s;
    }

    static void AddKeys(string tableName, IEnumerable<(string key, string en, string vi)> keys)
    {
        var table = LocalizationEditorSettings.GetStringTableCollection(tableName);
        foreach (var (key, en, vi) in keys)
        {
            if (table.SharedData.GetEntry(key) == null) table.SharedData.AddKey(key);
            ((StringTable)table.GetTable("en")).AddEntry(key, en); ((StringTable)table.GetTable("vi")).AddEntry(key, vi);
        }
        foreach (var t in table.StringTables) EditorUtility.SetDirty(t); EditorUtility.SetDirty(table.SharedData);
    }

    static T Find<T>() where T : Object => Object.FindAnyObjectByType<T>(FindObjectsInactive.Include);
    static void Dirty(Object o) { if (o) EditorUtility.SetDirty(o); }

    static string BedroomScene(GameAudio settings)
    {
        var phases = Find<BedroomPhaseController>(); var scene = phases.gameObject.scene;
        var rigSources = BuildAmbience(phases);

        // Player
        var feedback = Find<BreathFeedback>();
        feedback.heartbeat = Clip("Heartbeat_Calm_Loop"); feedback.heartbeatFast = Clip("Heartbeat_Fast_Loop");
        feedback.inhale = Clip("Breath_In"); feedback.exhale = Clip("Breath_Out"); feedback.gasp = null; // the gasp is HoldBreathController's
        feedback.heartbeatSlowPitch = 1; feedback.heartbeatFastPitch = 1.15f; // the fast loop already beats faster
        feedback.roomSounds = feedback.roomSounds.Where(s => s).Concat(rigSources).Distinct().ToArray(); Dirty(feedback);
        var hold = Find<HoldBreathController>(); hold.gasp = Clip("Breath_Gasp"); Dirty(hold);
        var blanket = Find<BlanketController>(); blanket.rustleUp = Clip("Blanket_Rustle_Up"); blanket.rustleDown = Clip("Blanket_Rustle_Down"); Dirty(blanket);
        var torch = Find<NightFlashlightController>(); torch.onSound = Clip("Torch_On"); torch.offSound = Clip("Torch_Off"); torch.emptyBatterySound = Clip("Torch_Empty"); Dirty(torch);

        // Story
        var laptop = Find<LaptopChatUI>(); laptop.messageReceived = Clip("Laptop_Message_In"); laptop.sendClick = Clip("Laptop_Message_Send"); laptop.typingLoop = Clip("Laptop_Typing_Loop"); Dirty(laptop);
        var opening = Find<MorningOpeningController>(); opening.morningAmbienceClip = Clip("Amb_Morning_Outside_Loop"); opening.alarmClip = Clip("Alarm_Clock_Morning"); opening.firstMorningAlarmVolume = .5f; Dirty(opening);
        var screens = Find<NightScreens>(); screens.sixAmChime = Clip("Chime_6AM"); Dirty(screens);
        var drawing = Find<TornDrawingView>(); drawing.pickUpClip = Clip("Paper_PickUp"); drawing.placeClip = Clip("Paper_Place"); drawing.snapClip = Clip("Puzzle_Snap"); drawing.completeClip = Clip("Truth_Reveal_Sting"); Dirty(drawing);
        var pry = Find<FacePryActivity>(); pry.heartbeatLoop = Clip("Heartbeat_Calm_Loop"); pry.glassPopClip = Clip("Glass_Pop"); pry.strainLoop = Clip("Glass_Pry_Strain"); pry.crackClip = Clip("Glass_Crack"); pry.revealSting = Clip("Truth_Reveal_Sting"); Dirty(pry);
        var reveal = Find<CorpseGlassReveal>(); reveal.tinkClips = new[] { Clip("Glass_Tink_01"), Clip("Glass_Tink_02") }; Dirty(reveal);
        var ending = Find<EndingController>(); ending.exhaleClip = Clip("Breath_Out"); ending.droneClip = Clip("Ending_Drone_Loop"); ending.droneVolume = .15f; Dirty(ending);
        var phone = Find<EndingPhone>(); phone.buzzLoop = Clip("Phone_Buzz"); Dirty(phone);

        // Attack stings, only where a config has none (the monster clips stay as they are).
        var sting = Clip("Jumpscare_Sting"); int stings = 0;
        var door = Find<DoorMonsterEncounter>(); foreach (var c in door.nightConfigs) if (c && !c.attacking) { c.attacking = sting; Dirty(c); stings++; }
        if (door.attackSource) { door.attackSource.volume = .8f; Dirty(door.attackSource); }
        var under = Find<UnderBedMonsterAI>(); foreach (var c in under.nightConfigs) if (c && !c.attacking) { c.attacking = sting; Dirty(c); stings++; }
        if (under.attackSource) { under.attackSource.volume = .8f; Dirty(under.attackSource); }
        var window = Find<WindowMonsterEncounter>(); foreach (var c in window.nightConfigs) if (c && !c.attacking) { c.attacking = sting; c.attackVolume = .8f; Dirty(c); stings++; }

        // Every scene source into a group: ambience for the rig and the morning bed, SFX for the rest (monsters included).
        int routed = 0;
        foreach (var s in Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include))
        {
            if (s.gameObject.scene != scene) continue;
            bool amb = rigSources.Contains(s) || s == opening.ambienceSource;
            s.outputAudioMixerGroup = amb ? settings.ambience : settings.sfx; Dirty(s); routed++;
        }
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        return "bedroom: " + rigSources.Count + " ambience sources, " + stings + " attack stings, " + routed + " sources routed";
    }

    static AudioSource Source(Transform root, string name, Vector3 position, float blend)
    {
        var t = root.Find(name); if (!t) { t = new GameObject(name).transform; t.SetParent(root, false); }
        t.position = position;
        var s = t.GetComponent<AudioSource>(); if (!s) s = t.gameObject.AddComponent<AudioSource>();
        s.playOnAwake = false; s.spatialBlend = blend; s.rolloffMode = AudioRolloffMode.Linear; s.minDistance = 1.5f; s.maxDistance = 9; s.dopplerLevel = 0;
        return s;
    }

    static List<AudioSource> BuildAmbience(BedroomPhaseController phases)
    {
        var parent = phases.transform; var root = parent.Find("Room ambience");
        if (!root) { root = new GameObject("Room ambience").transform; root.SetParent(parent, false); }
        var ambience = root.GetComponent<BedroomAmbience>(); if (!ambience) ambience = root.gameObject.AddComponent<BedroomAmbience>();
        ambience.phases = phases;
        Vector3 window = new Vector3(-.55f, 1.7f, 2.95f), clock = new Vector3(1.6f, .9f, 2.55f), hallway = new Vector3(.15f, 1.2f, -4.6f);
        var roomNight = Source(root, "Room tone night", Vector3.zero, 0); var roomDay = Source(root, "Room tone day", Vector3.zero, 0);
        var wind = Source(root, "Window wind", window, 1); var electronic = Source(root, "Electronic night", Vector3.zero, 0); var rain = Source(root, "Window rain", window, 1);
        var oldCrickets = root.Find("Window crickets"); if (oldCrickets) Object.DestroyImmediate(oldCrickets.gameObject); // replaced by the electronic layer (T9)
        var tick = Source(root, "Desk clock tick", clock, 1); tick.minDistance = .6f; tick.maxDistance = 6;
        var thunder = Source(root, "Thunder", window, .5f); var creaks = Source(root, "Hallway creaks", hallway, 1);
        BedroomAmbience.Layer L(string n, AudioSource s, string clip, float v, bool m, bool n1, bool n2, bool n3) => new BedroomAmbience.Layer { name = n, source = s, clip = Clip(clip), volume = v, morning = m, night1 = n1, night2 = n2, night3 = n3 };
        ambience.layers = new[]
        {
            L("RoomTone_Night", roomNight, "Amb_RoomTone_Night_Loop", .35f, false, true, true, true),
            L("RoomTone_Day", roomDay, "Amb_RoomTone_Day_Loop", .3f, true, false, false, false),
            L("Wind", wind, "Amb_Wind_Outside_Loop", .2f, false, true, true, true),
            L("Electronic", electronic, "Amb_Electronic_Night_Loop", .15f, false, true, true, true),
            L("Rain", rain, "Amb_Rain_Window_Loop", .3f, false, false, false, true),
            L("ClockTick", tick, "Amb_ClockTick_Loop", .12f, true, true, true, true),
        };
        ambience.randoms = new[]
        {
            new BedroomAmbience.RandomSound { name = "Thunder", source = thunder, clips = new[] { Clip("Amb_Thunder_Far") }, volume = .4f, interval = new Vector2(40, 90), night3 = true },
            new BedroomAmbience.RandomSound { name = "Creak", source = creaks, clips = new[] { Clip("Amb_FloorCreak_01"), Clip("Amb_DoorCreak_Far") }, volume = .25f, interval = new Vector2(45, 120), night1 = true, night2 = true, night3 = true, avoidThreats = true },
        };
        Dirty(ambience);
        return new List<AudioSource> { roomNight, roomDay, wind, electronic, rain, tick, thunder, creaks };
    }

    // T9: the electronic night layer instead of the crickets, and the credit lines to match. Only the ambience rig, its routing
    // and the credits text change; the rest of the audio pass is left as it is.
    [MenuItem("Tools/Bedroom Prototype/Audio: Electronic Night")]
    public static string ElectronicNight()
    {
        var log = ImportSettings(); var settings = EnsureSettings(EnsureMixer()); AddKeys(GameText.GameUI, Keys);
        var phases = Find<BedroomPhaseController>(); var scene = phases.gameObject.scene; var rigSources = BuildAmbience(phases);
        foreach (var s in rigSources) { s.outputAudioMixerGroup = settings.ambience; Dirty(s); }
        var feedback = Find<BreathFeedback>(); feedback.roomSounds = feedback.roomSounds.Where(s => s).Concat(rigSources).Distinct().ToArray(); Dirty(feedback);
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
        return log + "; ambience layers: " + string.Join(", ", phases.GetComponentInChildren<BedroomAmbience>(true).layers.Select(l => l.name + " " + l.volume));
    }

    // Main menu: a Credits button between Settings and Quit, and a scrolling page made from a copy of the settings panel.
    static string MainMenuCredits()
    {
        var scene = EditorSceneManager.OpenScene(MenuScene, OpenSceneMode.Additive);
        try
        {
            var controller = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MainMenuController>(true)).First();
            var settingsPanel = controller.settings;
            var old = settingsPanel.transform.parent.Find("CreditsPanel"); if (old) Object.DestroyImmediate(old.gameObject);
            var oldButton = controller.settingsButton.transform.parent.Find("CreditsButton"); if (oldButton) Object.DestroyImmediate(oldButton.gameObject);

            var button = Object.Instantiate(controller.settingsButton.gameObject, controller.settingsButton.transform.parent); button.name = "CreditsButton";
            button.transform.SetSiblingIndex(controller.settingsButton.transform.GetSiblingIndex() + 1);
            button.GetComponentInChildren<LocalizeStringEvent>(true).StringReference.SetReference(GameText.Menu, "credits");
            // Grow the button column downwards so its top (under the title rule) stays put.
            var column = (RectTransform)button.transform.parent; var layout = column.GetComponent<VerticalLayoutGroup>();
            if (layout)
            {
                float needed = layout.padding.vertical + layout.spacing * (column.childCount - 1); foreach (RectTransform child in column) needed += LayoutUtility.GetPreferredHeight(child);
                float grow = needed - column.sizeDelta.y;
                if (grow > 0) { column.sizeDelta = new Vector2(column.sizeDelta.x, needed); column.anchoredPosition -= new Vector2(0, grow * column.pivot.y); }
            }

            var panelGo = Object.Instantiate(settingsPanel.gameObject, settingsPanel.transform.parent); panelGo.name = "CreditsPanel"; panelGo.SetActive(false);
            Object.DestroyImmediate(panelGo.GetComponent<SettingsPanel>());
            var rows = (RectTransform)panelGo.transform.Find("Rows");
            var title = panelGo.transform.Find("Title").GetComponent<LocalizeStringEvent>(); title.StringReference.SetReference(GameText.Menu, "credits");
            var back = panelGo.transform.Find("BackButton");
            var backLabel = back.GetComponentInChildren<TMP_Text>(true); var backStyle = back.GetComponent<MenuSelectable>();

            var viewport = (RectTransform)new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D)).transform; viewport.SetParent(panelGo.transform, false);
            viewport.anchorMin = rows.anchorMin; viewport.anchorMax = rows.anchorMax; viewport.pivot = rows.pivot;
            viewport.anchoredPosition = rows.anchoredPosition; viewport.sizeDelta = new Vector2(Mathf.Max(rows.sizeDelta.x, 1100), rows.sizeDelta.y);
            Object.DestroyImmediate(rows.gameObject);
            var bodyRect = (RectTransform)new GameObject("Body", typeof(RectTransform)).transform; bodyRect.SetParent(viewport, false);
            bodyRect.anchorMin = new Vector2(0, 1); bodyRect.anchorMax = new Vector2(1, 1); bodyRect.pivot = new Vector2(.5f, 1); bodyRect.anchoredPosition = Vector2.zero; bodyRect.sizeDelta = new Vector2(0, 100);
            var body = bodyRect.gameObject.AddComponent<TextMeshProUGUI>();
            body.font = backLabel.font; body.fontSize = Mathf.Round(backLabel.fontSize * .625f); body.color = backStyle ? backStyle.focusColor : backLabel.color;
            body.alignment = TextAlignmentOptions.Top; body.textWrappingMode = TextWrappingModes.Normal; body.raycastTarget = false; body.richText = true;

            var credits = panelGo.AddComponent<CreditsPanel>(); credits.backButton = back.GetComponent<Button>(); credits.viewport = viewport; credits.body = body;
            if (backStyle) credits.headingColor = backStyle.idleColor;
            controller.creditsButton = button.GetComponent<Button>(); controller.credits = credits; EditorUtility.SetDirty(controller);
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            return "credits: button + page (viewport " + viewport.sizeDelta + " at " + viewport.anchoredPosition + ", body size " + body.fontSize + ")";
        }
        finally { EditorSceneManager.CloseScene(scene, true); }
    }

    // Development/Audio/Unused.txt: WAVs in Audios/ that no scene, prefab or asset refers to.
    [MenuItem("Tools/Bedroom Prototype/List Unused Audio")]
    public static string ListUnused()
    {
        var text = new StringBuilder();
        foreach (var ext in new[] { "*.unity", "*.prefab", "*.asset", "*.mixer", "*.controller", "*.playable" })
            foreach (var file in Directory.GetFiles("Assets", ext, SearchOption.AllDirectories)) text.Append(File.ReadAllText(file));
        var all = text.ToString(); var unused = new List<string>(); int total = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { AudioRoot }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid); if (!path.EndsWith(".wav")) continue; total++;
            if (!all.Contains(guid)) unused.Add(path.Substring(AudioRoot.Length + 1));
        }
        Directory.CreateDirectory("Development/Audio");
        File.WriteAllText("Development/Audio/Unused.txt", "WAVs referenced nowhere (" + unused.Count + " of " + total + ")\n" + string.Join("\n", unused) + "\n");
        return unused.Count + " unused of " + total + ": " + string.Join(", ", unused);
    }
}
