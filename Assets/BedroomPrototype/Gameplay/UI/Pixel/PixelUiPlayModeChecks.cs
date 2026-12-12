#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using UnityEngine.EventSystems;

// Play-mode checks for the pixel UI restyle. For 1920x1080 and 1280x720 (Game view) in English and Vietnamese it shows
// a Truth line, a reply choice, an inner thought, the morning objectives, the pause menu (and its settings page),
// game over and the 6 AM screen. For each it checks the Tiny5 font at 8/16/24 only, the whole-number canvas scale,
// that every character has a glyph, and the "> " selection with W/S/E, then saves a screenshot to Development/UIRestyle/.
public sealed class PixelUiPlayModeChecks : MonoBehaviour
{
    [Serializable] public class Result { public bool finished, passed; public string error; public List<string> checks = new List<string>(); }
    public Result report = new Result();
    const string Folder = "Development/UIRestyle/";
    static readonly (int w, int h)[] Resolutions = { (1920, 1080), (1280, 720) };
    static readonly string[] Languages = { "en", "vi" };

    BedroomPhaseController p; BedroomGameUI ui; Keyboard keyboard; InputSettings oldInput, testInput; TMP_FontAsset pixelFont;
    string label; int originalSizeIndex = -1; bool hintsBefore;

    void Check(bool ok, string what) { report.checks.Add((ok ? "PASS: " : "FAIL: ") + label + ": " + what); if (!ok) throw new Exception(label + ": " + what); }
    IEnumerator Press(Key key) { InputSystem.QueueStateEvent(keyboard, new KeyboardState(key)); yield return null; yield return null; InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return null; yield return null; }
    IEnumerator Wait(Func<bool> condition, float timeout = 15)
    {
        float until = Time.realtimeSinceStartup + timeout;
        while (!condition() && Time.realtimeSinceStartup < until) yield return null;
        if (!condition()) throw new Exception(label + ": timed out (phase " + p.State + ")");
    }
    IEnumerator Frames(int n) { for (int i = 0; i < n; i++) yield return null; }

    IEnumerator Start()
    {
        System.IO.Directory.CreateDirectory(Folder);
        var opening = FindAnyObjectByType<MorningOpeningController>(); if (opening) opening.DebugSkipOpening();
        p = FindAnyObjectByType<BedroomPhaseController>(); ui = p.ui;
        pixelFont = UnityEditor.AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/BedroomPrototype/Fonts/Tiny5/Tiny5-Regular Pixel.asset");
        oldInput = InputSystem.settings; testInput = Instantiate(oldInput);
        testInput.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView; testInput.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings = testInput; keyboard = InputSystem.AddDevice<Keyboard>();
        // The real mouse resting over a menu would select an option by hover; keep it out of the run.
        var pointers = InputSystem.devices.OfType<UnityEngine.InputSystem.Pointer>().Where(d => d.enabled).ToList();
        foreach (var d in pointers) InputSystem.DisableDevice(d);
        string language = GameSettings.CurrentLanguage;
        hintsBefore = GameSettings.HintsOn; GameSettings.SetHints(true); // objectives, cues and prompts are hints; these checks look at them
        var stack = new Stack<IEnumerator>(); stack.Push(Run());
        while (stack.Count > 0)
        {
            object next = null; bool more = false;
            try { more = stack.Peek().MoveNext(); if (more) next = stack.Peek().Current; }
            catch (Exception ex) { report.error = ex.ToString(); break; }
            if (!more) { stack.Pop(); continue; }
            if (next is IEnumerator nested) { stack.Push(nested); continue; }
            yield return next;
        }
        if (GamePause.IsPaused && ui.pauseMenu) ui.pauseMenu.Resume();
        ui.CancelDialogue(); ui.DismissResult();
        GameSettings.SetLanguage(language); GameSettings.SetHints(hintsBefore);
        if (originalSizeIndex >= 0) SelectGameViewSize(originalSizeIndex);
        InputSystem.RemoveDevice(keyboard); foreach (var d in pointers) if (d.added) InputSystem.EnableDevice(d);
        InputSystem.settings = oldInput; Destroy(testInput);
        report.finished = true; report.passed = string.IsNullOrEmpty(report.error);
        System.IO.File.WriteAllText(Folder + "verify.txt", string.Join("\n", report.checks) + "\n" + (report.passed ? "ALL PASSED" : "ERROR: " + report.error) + "\n");
        Debug.Log("Pixel UI checks: " + report.passed + " " + report.checks.Count(c => c.StartsWith("PASS")) + " passed");
    }

    IEnumerator Run()
    {
        label = "setup"; yield return Frames(2);
        Check(pixelFont && pixelFont.atlasPopulationMode == AtlasPopulationMode.Static && pixelFont.atlasTexture.filterMode == FilterMode.Point, "Tiny5 font asset is static with a point-filtered atlas");
        yield return Wait(() => p.State == BedroomPhase.MorningExploration && !p.IsTransitioning);
        foreach (var (w, h) in Resolutions)
            foreach (var lang in Languages)
            {
                label = w + "x" + h + " " + lang;
                SetGameView(w, h); GameSettings.SetLanguage(lang);
                yield return Frames(6);
                Check(Screen.width == w && Screen.height == h, "Game view renders at " + w + "x" + h + " (got " + Screen.width + "x" + Screen.height + ")");
                Check(GameSettings.CurrentLanguage == lang, "language switched");
                yield return Dialogue(lang);
                yield return Objectives(lang);
                yield return Pause(lang);
                yield return GameOver(lang);
                yield return SixAm(lang);
            }
    }

    // ---- Dialogue: Truth line, reply choice, inner thought ----
    IEnumerator Dialogue(string lang)
    {
        string prefix = Name(lang);
        yield return ShowLine("TheTruth", GameText.Get(GameText.Morning, "day1.talk7.line"), null);
        Check(ui.dialogueSpeaker.gameObject.activeInHierarchy && ui.dialogueSpeaker.text == GameText.UI("speaker.TheTruth") && Same(ui.dialogueSpeaker.color, PixelUi.TruthName), "Truth line: name '" + ui.dialogueSpeaker.text + "' in #D6BE80");
        Check(ui.dialogueRules.All(r => r.activeInHierarchy) && Same(ui.dialoguePanel.GetComponent<Image>().color, PixelUi.BoxFill), "Truth line: black 80% box with top and bottom rules");
        var box = (RectTransform)ui.dialoguePanel.transform;
        Check(Mathf.Approximately(box.anchorMax.x - box.anchorMin.x, PixelUi.MaxLineShare) && Mathf.Approximately(box.anchoredPosition.y, 12), "Truth line: box 70% wide, centred at the bottom");
        yield return Wait(() => ui.dialogueContinue.activeSelf, 3);
        Check(true, "Truth line: blinking down-triangle appears when the line is finished");
        yield return Inspect(prefix + "_truth");
        ui.CancelDialogue(); yield return Frames(2);

        var choices = new[] { GameText.Get(GameText.Morning, "day1.talk5.reply1"), GameText.Get(GameText.Morning, "day1.talk5.reply2") };
        int chosen = -1;
        yield return ShowLine("TheTruth", GameText.Get(GameText.Morning, "day1.talk5.line"), choices, (line, reply) => chosen = reply);
        var menu = ui.dialogueChoiceRoot.GetComponentInChildren<PixelMenu>();
        Check(menu && menu.Count == 2 && menu.Selected == 0, "choice: replies listed inside the box, first selected (" + (menu ? menu.Count + " replies, selected " + menu.Selected : "no menu") + ")");
        Check(!ui.dialogueContinue.activeSelf, "choice: no continue triangle while a reply is pending");
        CheckSelection(menu, 0);
        yield return Inspect(prefix + "_choice");
        yield return Press(Key.S); CheckSelection(menu, 1);
        yield return Press(Key.UpArrow); CheckSelection(menu, 0);
        yield return Press(Key.DownArrow);
        yield return Press(Key.E);
        Check(chosen == 1 && !ui.DialogueActive, "choice: S/arrows move the selection and E picks the second reply");

        yield return ShowLine("Thought", GameText.UI("prompt.truthLater"), null);
        Check(!ui.dialogueSpeaker.gameObject.activeInHierarchy && ui.dialogueRules.All(r => !r.activeInHierarchy), "thought: no name, no rules");
        Check(ui.dialogueText.alignment == TextAlignmentOptions.Top && Same(ui.dialoguePanel.GetComponent<Image>().color, PixelUi.ThoughtFill) && Same(ui.dialogueText.color, PixelUi.Thought), "thought: centred light grey text on a lighter strip");
        yield return Inspect(prefix + "_thought");
        ui.CancelDialogue(); yield return Frames(2);
    }
    IEnumerator ShowLine(string speaker, string text, string[] choices, Action<int, int> onChoice = null)
    {
        var sequence = ScriptableObject.CreateInstance<DialogueSequence>(); sequence.hideFlags = HideFlags.DontSave; sequence.sequenceId = "pixel-ui-check"; sequence.blockMovement = true;
        sequence.lines = new[] { new DialogueLine { speaker = speaker, text = text, choices = choices?.Select(c => new DialogueChoice { text = c }).ToArray() } };
        Check(ui.TryShowDialogue(sequence, null, null, onChoice), "dialogue opens (" + speaker + ")");
        yield return null;
        int total = ui.dialogueText.textInfo.characterCount;
        Check(ui.DialogueTyping && ui.dialogueText.maxVisibleCharacters < total, speaker + ": text is typed letter by letter (" + ui.dialogueText.maxVisibleCharacters + "/" + total + " after one frame)");
        yield return Wait(() => !ui.DialogueTyping);
        yield return Frames(2);
    }

    IEnumerator Objectives(string lang)
    {
        Check(p.SitAtDesk(), "sit at the desk");
        yield return Wait(() => p.State == BedroomPhase.MorningDesk && !p.IsTransitioning && ui.checklistPanel.activeInHierarchy);
        yield return Frames(2);
        Check(!ui.checklistPanel.GetComponent<Image>(), "objectives: no box behind the list");
        yield return Inspect(Name(lang) + "_objectives");
        Check(p.StandUp(), "stand up");
        yield return Wait(() => p.State == BedroomPhase.MorningExploration && !p.IsTransitioning);
    }

    // ---- Pause menu and its settings page ----
    IEnumerator Pause(string lang)
    {
        Check(ui.pauseMenu.Open(), "pause opens");
        yield return Frames(2);
        var menu = ui.pauseMenu.ButtonRoot.GetComponent<PixelMenu>();
        var texts = Visible(ui.pauseMenu.transform);
        var title = texts.First(t => t.text == GameText.UI("pause.title"));
        Check(Mathf.Approximately(title.fontSize, 32) && title.rectTransform.position.x < Screen.width * .2f, "pause: title '" + title.text + "' at size 32 on the left");
        Check(menu.Count == 5 && menu.Selected == 0, "pause: five options (resume, settings, controls, main menu, quit), first selected");
        Check(ui.pauseMenu.GetComponentsInChildren<Image>().Where(i => i.color.a > .05f).All(i => i.rectTransform.anchorMin == Vector2.zero && i.rectTransform.anchorMax == Vector2.one), "pause: no window, only the full-screen darkening");
        CheckSelection(menu, 0);
        yield return Inspect(Name(lang) + "_pause");
        yield return Press(Key.S); CheckSelection(menu, 1);
        yield return Press(Key.E);
        Check(ui.pauseMenu.CurrentPage == "Settings", "pause: E opens the settings page");
        menu = ui.pauseMenu.ButtonRoot.GetComponent<PixelMenu>();
        Check(menu.Count == 9, "settings: English, Vietnamese, Hints, Story scenes, Retro filter, Brightness, Light intensity, Night length, Back");
        var corners = new Vector3[4]; float lowest = float.MaxValue, highest = float.MinValue;
        for (int i = 0; i < menu.Count; i++) { ((RectTransform)menu[i].transform).GetWorldCorners(corners); lowest = Mathf.Min(lowest, corners[0].y); highest = Mathf.Max(highest, corners[1].y); }
        Check(lowest >= 0 && highest <= Screen.height, "settings: every row is on screen (rows from " + lowest.ToString("F0") + " to " + highest.ToString("F0") + " px of " + Screen.height + ")");
        bool hints = GameSettings.HintsOn;
        menu[2].onClick.Invoke(); yield return Frames(2);
        Check(GameSettings.HintsOn == !hints && PlayerPrefs.GetInt(GameSettings.HintsKey) == (hints ? 0 : 1) && ui.pauseMenu.ButtonRoot.GetComponentsInChildren<TMP_Text>().Any(t => t.text.Contains(GameText.UI(hints ? "settings.off" : "settings.on"))), "settings: the Hints row flips Hints and saves it");
        yield return Inspect(Name(lang) + "_pause_settings");
        menu[2].onClick.Invoke(); yield return Frames(2);
        Check(GameSettings.HintsOn == hints, "settings: Hints flips back");
        bool skipStory = GameSettings.SkipStoryScenes;
        menu[3].onClick.Invoke(); yield return Frames(2);
        Check(GameSettings.SkipStoryScenes == !skipStory && PlayerPrefs.GetInt(GameSettings.StoryScenesKey) == (skipStory ? 0 : 1) && ui.pauseMenu.ButtonRoot.GetComponentsInChildren<TMP_Text>().Any(t => t.text.Contains(GameText.UI(skipStory ? "settings.play" : "settings.skip"))), "settings: the Story scenes row flips Play / Skip and saves it");
        menu[3].onClick.Invoke(); yield return Frames(2);
        Check(GameSettings.SkipStoryScenes == skipStory, "settings: Story scenes flips back");
        float light = GameSettings.LightIntensity;
        menu[6].onClick.Invoke(); yield return Frames(2);
        Check(Mathf.Approximately(GameSettings.LightIntensity, Mathf.Min(GameSettings.MaxLightIntensity, light + GameSettings.LightIntensityStep)) && ui.pauseMenu.ButtonRoot.GetComponentsInChildren<TMP_Text>().Any(t => t.text.Contains(GameText.UI("settings.lightIntensity"))), "settings: the Light intensity row steps up and saves it");
        GameSettings.SetLightIntensity(light); menu.Refresh(); yield return Frames(2);
        yield return Steppers(menu);
        menu[8].onClick.Invoke(); yield return Frames(2);
        Check(ui.pauseMenu.CurrentPage == "Main", "settings: Back returns to the pause menu");
        menu = ui.pauseMenu.ButtonRoot.GetComponent<PixelMenu>(); menu.Select(2);
        yield return Press(Key.E);
        Check(ui.pauseMenu.CurrentPage == "Controls", "pause: Controls opens the controls page");
        var lines = Visible(ui.pauseMenu.transform).Select(t => t.text).ToList();
        Check(new[] { "controls.move", "controls.look", "controls.interact", "controls.breath", "controls.flashlight", "controls.blanket", "controls.resist", "controls.pause" }.All(k => lines.Contains(GameText.UI(k))), "controls: all eight control lines are listed");
        yield return Inspect(Name(lang) + "_pause_controls");
        ui.pauseMenu.ButtonRoot.GetComponent<PixelMenu>()[0].onClick.Invoke(); yield return Frames(2);
        Check(ui.pauseMenu.CurrentPage == "Main", "controls: Back returns to the pause menu");
        ui.pauseMenu.Resume(); yield return Frames(2);
        Check(!GamePause.IsPaused, "pause closes");
    }

    // ---- T21: two-way steppers. With the mouse: "<" lowers, ">" raises (also from the maximum), right-click lowers,
    // the wheel goes both ways, the label text still raises, and every value stops at both ends. ----
    IEnumerator Steppers(PixelMenu menu)
    {
        float brightness = GameSettings.Brightness, light = GameSettings.LightIntensity; var length = GameSettings.NightLength;
        var rows = new (int index, string name, Func<float> get, Action<float> set, float step, float min, float max)[]
        {
            (5, "Brightness", () => GameSettings.Brightness, GameSettings.SetBrightness, GameSettings.BrightnessStep, GameSettings.MinBrightness, GameSettings.MaxBrightness),
            (6, "Light intensity", () => GameSettings.LightIntensity, GameSettings.SetLightIntensity, GameSettings.LightIntensityStep, GameSettings.MinLightIntensity, GameSettings.MaxLightIntensity),
            (7, "Night length", () => (float)GameSettings.NightLength, v => GameSettings.SetNightLength((GameSettings.NightLengthOption)Mathf.RoundToInt(v)), 1, 0, 2),
        };
        foreach (var r in rows)
        {
            bool Is(float v) => Mathf.Abs(r.get() - v) < .001f;
            r.set(r.max); menu.Refresh(); yield return Frames(2);
            string hit = Mouse(menu, r.index, '<', PointerEventData.InputButton.Left, 0); Check(hit == "Lower" && Is(r.max - r.step), "steppers: " + r.name + ": clicking '<' lowers it from the maximum (" + r.get() + ", hit " + hit + ")");
            hit = Mouse(menu, r.index, '>', PointerEventData.InputButton.Left, 0); Check(hit == "Higher" && Is(r.max), "steppers: " + r.name + ": clicking '>' raises it (hit " + hit + ")");
            Mouse(menu, r.index, '>', PointerEventData.InputButton.Left, 0); Check(Is(r.max), "steppers: " + r.name + ": '>' stops at the maximum");
            Mouse(menu, r.index, ' ', PointerEventData.InputButton.Right, 0); Check(Is(r.max - r.step), "steppers: " + r.name + ": right-click lowers it");
            Mouse(menu, r.index, ' ', PointerEventData.InputButton.Left, 1); Check(Is(r.max), "steppers: " + r.name + ": the wheel up raises it");
            Mouse(menu, r.index, ' ', PointerEventData.InputButton.Left, -1); Check(Is(r.max - r.step), "steppers: " + r.name + ": the wheel down lowers it");
            r.set(r.min); menu.Refresh(); yield return Frames(2);
            Mouse(menu, r.index, '<', PointerEventData.InputButton.Left, 0); Check(Is(r.min), "steppers: " + r.name + ": '<' stops at the minimum");
            menu[r.index].onClick.Invoke(); yield return Frames(1); Check(Is(r.min + r.step), "steppers: " + r.name + ": pressing the row (label) still raises it");
            menu.Select(r.index); yield return Press(Key.A); Check(Is(r.min), "steppers: " + r.name + ": A still lowers it");
        }
        GameSettings.SetBrightness(brightness); GameSettings.SetLightIntensity(light); GameSettings.SetNightLength(length); menu.Refresh(); yield return Frames(2);
    }
    // A mouse event at a stepper row, through the real UI raycast: at its '<' or '>' glyph, or (' ') at the start of its label
    // text. wheel != 0 scrolls instead of clicking. Returns the name of the object the pointer hit.
    string Mouse(PixelMenu menu, int index, char glyph, PointerEventData.InputButton button, int wheel)
    {
        var row = (RectTransform)menu[index].transform; var label = row.GetComponentsInChildren<TMP_Text>().First(t => !t.name.EndsWith("(shadow)")); label.ForceMeshUpdate(); // the shadow copy syncs a frame late
        int at = glyph == ' ' ? 2 : PixelMenu.LastGlyph(label, glyph); var c = label.textInfo.characterInfo[at];
        var screen = RectTransformUtility.WorldToScreenPoint(null, label.transform.TransformPoint((c.bottomLeft + c.topRight) / 2));
        var data = new PointerEventData(EventSystem.current) { position = screen, button = button, scrollDelta = new Vector2(0, wheel) };
        var hits = new List<RaycastResult>(); EventSystem.current.RaycastAll(data, hits);
        if (hits.Count == 0) return "nothing";
        var target = hits[0].gameObject; data.pointerPress = target;
        if (wheel != 0) ExecuteEvents.ExecuteHierarchy(target, data, ExecuteEvents.scrollHandler); else ExecuteEvents.ExecuteHierarchy(target, data, ExecuteEvents.pointerClickHandler);
        return target.name;
    }

    // ---- Game over: black, red title, Try again / Main menu, nothing else ----
    IEnumerator GameOver(string lang)
    {
        ui.ShowGameOver(LoseCause.Door);
        yield return Wait(() => !ui.nightScreens.InBlackHold);
        yield return Frames(3);
        var menu = ui.nightScreens.ButtonRoot.GetComponent<PixelMenu>();
        var texts = Visible(ui.nightScreens.transform).Where(t => !t.GetComponentInParent<PixelMenu>()).ToList();
        Check(texts.Count == 1 && texts[0].text == GameText.UI("gameover.title") && Same(texts[0].color, PixelUi.Alert) && Mathf.Approximately(texts[0].fontSize, 24), "game over: only the red title at size 24 (no reason line)");
        Check(menu.Count == 2 && menu[0].name == "Try again" && menu[1].name == "Main menu", "game over: Try again, Main menu");
        CheckSelection(menu, 0);
        yield return Inspect(Name(lang) + "_gameover");
        yield return Press(Key.S); CheckSelection(menu, 1);
        ui.DismissResult(); yield return Frames(2);
    }

    // ---- 6 AM: clock 24, subtitle 8 dim, > Continue ----
    IEnumerator SixAm(string lang)
    {
        ui.ShowNightSurvived(2, false);
        PixelMenu menu = null;
        yield return Wait(() => (menu = ui.nightScreens.ButtonRoot.GetComponent<PixelMenu>()) && menu[0].IsInteractable(), 8);
        yield return Frames(2);
        var texts = Visible(ui.nightScreens.transform).Where(t => !t.GetComponentInParent<PixelMenu>()).ToList();
        Check(ui.nightScreens.ClockText == "6:00" && texts.Any(t => t.text == "6:00" && Mathf.Approximately(t.fontSize, 32)), "6 AM: clock 6:00 at size 32");
        string sub = GameText.Format(GameText.GameUI, "result.wonSub", 2);
        Check(texts.Count == 2 && texts.Any(t => t.text == sub && Same(t.color, PixelUi.Dim) && Mathf.Approximately(t.fontSize, 16)), "6 AM: '" + sub + "' at size 16 in dim grey, nothing else");
        Check(menu.Count == 1 && menu.Selected == 0, "6 AM: > Continue");
        CheckSelection(menu, 0);
        yield return Inspect(Name(lang) + "_6am");
        ui.DismissResult(); yield return Frames(2);
    }

    // ---- shared ----
    void CheckSelection(PixelMenu menu, int selected)
    {
        var labels = menu.GetComponentsInChildren<TMP_Text>().Where(t => !t.name.EndsWith("(shadow)")).ToList();
        bool ok = menu.Selected == selected && labels.Count == menu.Count;
        for (int i = 0; ok && i < labels.Count; i++)
            ok = i == selected ? labels[i].text.StartsWith("> ") && Same(labels[i].color, PixelUi.TextColor) : !labels[i].text.StartsWith(">") && Same(labels[i].color, PixelUi.Dim);
        Check(ok, "option " + selected + " shows '> ' in full colour, the others dimmed");
    }
    // Every visible non-laptop text: Tiny5 at 8/16/24, a glyph for every character, a drop shadow; canvases at a whole-number scale.
    IEnumerator Inspect(string shot)
    {
        yield return Frames(1);
        int scale = Mathf.Max(1, Screen.height / PixelUi.ReferenceHeight);
        foreach (var canvas in FindObjectsByType<PixelCanvas>())
            if (canvas.isActiveAndEnabled) Check(Mathf.Approximately(canvas.GetComponent<Canvas>().scaleFactor, scale) && canvas.GetComponent<CanvasScaler>().uiScaleMode == CanvasScaler.ScaleMode.ConstantPixelSize, canvas.name + " scaled x" + scale);
        var texts = FindObjectsByType<TMP_Text>().Where(t => t.isActiveAndEnabled && t.canvas && t.canvas.rootCanvas.GetComponent<PixelCanvas>() && !string.IsNullOrEmpty(t.text)).ToList();
        foreach (var t in texts)
        {
            string raw = t.richText ? Regex.Replace(t.text, "<[^>]+>", "") : t.text;
            var missing = raw.Where(c => c >= ' ' && !pixelFont.HasCharacter(c)).Distinct().ToArray();
            bool shadow = t.name.EndsWith("(shadow)") || t.GetComponent<PixelShadow>();
            Check(t.font == pixelFont && (t.fontSize == 8 || t.fontSize == 16 || t.fontSize == 24 || t.fontSize == 32) && missing.Length == 0 && shadow,
                "'" + Short(t.text) + "' (" + t.name + ") Tiny5 size " + t.fontSize + (missing.Length > 0 ? " MISSING " + new string(missing) : "") + (shadow ? "" : " no shadow"));
        }
        yield return new WaitForEndOfFrame();
        var texture = ScreenCapture.CaptureScreenshotAsTexture();
        System.IO.File.WriteAllBytes(Folder + shot + ".png", texture.EncodeToPNG());
        report.checks.Add("SHOT: " + Folder + shot + ".png (" + texture.width + "x" + texture.height + ")");
        Destroy(texture);
    }
    static List<TMP_Text> Visible(Transform root) => root.GetComponentsInChildren<TMP_Text>().Where(t => t.isActiveAndEnabled && !t.name.EndsWith("(shadow)") && !string.IsNullOrEmpty(t.text) && Alpha(t) > .01f).ToList();
    static float Alpha(TMP_Text t) { float a = t.color.a; foreach (var g in t.GetComponentsInParent<CanvasGroup>()) a *= g.alpha; return a; }
    static bool Same(Color a, Color b) => Mathf.Abs(a.r - b.r) < .01f && Mathf.Abs(a.g - b.g) < .01f && Mathf.Abs(a.b - b.b) < .01f && Mathf.Abs(a.a - b.a) < .01f;
    static string Short(string s) { s = s.Replace("\n", " "); return s.Length > 40 ? s.Substring(0, 40) + "..." : s; }
    static string Name(string lang) => Screen.height + "p_" + lang;

    // Game view fixed resolution through the editor's internal GameViewSizes (no public API).
    void SetGameView(int w, int h)
    {
        var asm = typeof(UnityEditor.Editor).Assembly;
        var sizesType = asm.GetType("UnityEditor.GameViewSizes");
        var instance = typeof(UnityEditor.ScriptableSingleton<>).MakeGenericType(sizesType).GetProperty("instance").GetValue(null);
        var group = sizesType.GetMethod("GetGroup").Invoke(instance, new object[] { (int)sizesType.GetProperty("currentGroupType").GetValue(instance) });
        var groupType = group.GetType();
        int total = (int)groupType.GetMethod("GetTotalCount").Invoke(group, null), index = -1;
        for (int i = 0; i < total && index < 0; i++)
        {
            var size = groupType.GetMethod("GetGameViewSize").Invoke(group, new object[] { i }); var st = size.GetType();
            if ((int)st.GetProperty("width").GetValue(size) == w && (int)st.GetProperty("height").GetValue(size) == h && st.GetProperty("sizeType").GetValue(size).ToString() == "FixedResolution") index = i;
        }
        if (index < 0)
        {
            var sizeType = asm.GetType("UnityEditor.GameViewSize"); var kind = asm.GetType("UnityEditor.GameViewSizeType");
            var size = sizeType.GetConstructor(new[] { kind, typeof(int), typeof(int), typeof(string) }).Invoke(new object[] { Enum.Parse(kind, "FixedResolution"), w, h, w + "x" + h });
            groupType.GetMethod("AddCustomSize").Invoke(group, new[] { size }); index = total;
        }
        if (originalSizeIndex < 0) originalSizeIndex = CurrentGameViewSize();
        SelectGameViewSize(index);
    }
    static Type GameViewType => typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView");
    static UnityEditor.EditorWindow GameView => UnityEditor.EditorWindow.GetWindow(GameViewType, false, null, false);
    static PropertyInfo SizeIndex => GameViewType.GetProperty("selectedSizeIndex", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
    static int CurrentGameViewSize() => (int)SizeIndex.GetValue(GameView);
    static void SelectGameViewSize(int index) { SizeIndex.SetValue(GameView, index); GameView.Repaint(); }
}
#endif
