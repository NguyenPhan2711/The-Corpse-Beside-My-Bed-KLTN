using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;
using Kind = MorningContent.ChatLineKind;

// Early-2000s messenger ("nhắn") shown on the laptop. The canvas is laid out at 1280x800 and rendered by a
// dedicated UI camera into a small point-filtered render texture on the screen quad, so it downsamples into
// chunky pixels. The whole layout is built in code from the settings below; all text comes from localization.
[DefaultExecutionOrder(50)]
public sealed class LaptopChatUI : MonoBehaviour
{
    [Header("Wiring")]
    public BedroomPhaseController phases;
    public MorningTaskManager tasks;
    [Tooltip("Canvas on the LaptopUI layer.")] public Canvas canvas;
    [Tooltip("Renders only the LaptopUI layer into the render texture. Never renders to the display.")] public Camera uiCamera;
    [Tooltip("Screen quad that shows the render texture (emissive).")] public Renderer screenRenderer;
    [Tooltip("Mesh collider on the screen quad, used to map mouse clicks onto the screen.")] public Collider screenCollider;

    [Header("Display")]
    [Tooltip("Show the laptop as a normal screen overlay instead of on the 3D screen (use if the render texture is unreadable).")]
    public bool useOverlayFallback;
    [Tooltip("Pixel size of the laptop screen. Layout is always 1280x800, so 640x400 halves everything into chunky pixels.")]
    public Vector2Int renderTextureSize = new Vector2Int(640, 400);
    [Tooltip("Brightness of the screen emission.")] [Min(0)] public float screenEmission = 1f;
    [Tooltip("Scanlines and a stepped vignette over the screen.")] public bool crtOverlay = true;
    [Range(0, 1)] public float scanlineStrength = .12f, vignetteStrength = .5f;

    [Header("Fonts")]
    [Tooltip("Names, messages and replies (must cover Vietnamese).")] public TMP_FontAsset textFont; public Material textMaterial;
    public TMP_FontAsset textBoldFont; public Material textBoldMaterial;
    [Tooltip("ASCII labels: times, statuses, headings, key numbers.")] public TMP_FontAsset labelFont; public Material labelMaterial;

    [Header("Timing (seconds after sending)")]
    public float seenAfter = .9f;
    public float typingAfter = 1.5f;
    public float replyAfter = 3f;
    public float betweenReplies = 1.4f;
    [Tooltip("How long a contact types after being left on read before stopping (Typing Then Stops).")] public float leftOnReadTypingSeconds = 3f;
    [Tooltip("Step time of the typing indicator squares.")] public float typingBlinkStep = .3f;

    [Header("Audio (optional)")]
    public AudioSource sfxSource;
    [Tooltip("Looping source for the typing sound.")] public AudioSource typingSource;
    public AudioClip messageReceived, sendClick, typingLoop;
    [Tooltip("The player's reply \"types\" this long (typing loop), then the send sound.")] [Min(0)] public float playerTypingSeconds = .7f;
    Coroutine playerTyping;

    [Header("Attention cue (while 'Check your messages' is active)")]
    [Tooltip("Optional soft notification loop that plays while the cue is on.")] public AudioSource cueSource; public AudioClip cueLoop;
    [Tooltip("Laptop glow light that pulses with the screen.")] public Light glowLight;
    [Tooltip("Extra screen brightness on the bright step of the pulse.")] [Min(0)] public float cueScreenBoost = .5f;
    [Tooltip("Extra glow-light intensity (multiplier) on the bright step.")] [Min(0)] public float cueGlowBoost = 1.2f;
    [Tooltip("Seconds per pulse step (stepped, no smooth fade).")] [Min(.05f)] public float cueStepSeconds = .6f;
    // Set by the morning objective; the laptop pulses while true and the laptop is closed.
    public bool AttentionCue { get; set; }

    [Header("Colors")]
    public Color desktopA = Hex(0x1E2D28); public Color desktopB = Hex(0x23362F);
    public Color panel = Hex(0xBDB8A8), bevelLight = Hex(0xEDE9DA), ink = Hex(0x1C1B18), shade = Hex(0x6F6B5F);
    public Color titleBar = Hex(0x2C305C), cream = Hex(0xF2EEDC), logBackground = Hex(0xE9E4D2), incomingFill = Hex(0xFBF8EC), ruby = Hex(0x8C2F39), mutedText = Hex(0x5E5A50);

    public bool IsOpen { get; private set; }
    public bool IsFramed => IsOpen && !useOverlayFallback;
    public string SelectedContact { get; private set; }
    public Transform ReplyButtonRoot => trayButtons;
    public bool IsBusy(string contactId) => contactId != null && playback.TryGetValue(contactId, out var p) && p.routine != null;
    public RenderTexture ScreenTexture => screenTexture;

    const float W = 1280, H = 800;
    sealed class Playback { public int visible = -1, sentIndex = -1; public bool typing; public Coroutine routine; }
    readonly Dictionary<string, Playback> playback = new Dictionary<string, Playback>();
    RenderTexture screenTexture; MaterialPropertyBlock block;
    RectTransform root, listRows, header, logContent, tray, trayButtons, statusLeft, statusRight, taskbarRight, overlayBackdrop, crt;
    Vector2 logSize, traySize, rowsSize;
    readonly List<Image> typingDots = new List<Image>();
    Texture2D checker, dots, dotsV, dashes, scanlines, vignette;
    InputAction key1, key2;
    bool armed, built, dirty, rebuild; int renderFrames; float appliedBrightness = -1, glowBase = -1;

    static Color Hex(int rgb) => new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1);

    // ---------------- lifecycle ----------------
    void Awake()
    {
        key1 = new InputAction("Laptop reply 1", InputActionType.Button); key1.AddBinding("<Keyboard>/1"); key1.AddBinding("<Keyboard>/numpad1");
        key2 = new InputAction("Laptop reply 2", InputActionType.Button); key2.AddBinding("<Keyboard>/2"); key2.AddBinding("<Keyboard>/numpad2");
        block = new MaterialPropertyBlock();
    }
    void OnEnable() { key1.Enable(); key2.Enable(); LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged; if (tasks) tasks.Changed += OnTasksChanged; }
    void OnDisable() { key1.Disable(); key2.Disable(); LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged; if (tasks) tasks.Changed -= OnTasksChanged; }
    void OnDestroy()
    {
        key1.Dispose(); key2.Dispose();
        if (screenTexture) { if (uiCamera) uiCamera.targetTexture = null; screenTexture.Release(); Destroy(screenTexture); }
        foreach (var t in new[] { checker, dots, dotsV, dashes, scanlines, vignette }) if (t) Destroy(t);
    }
    void Start()
    {
        CreateTextures(); ApplyDisplayMode(); Build(); Refresh();
    }
    void OnLocaleChanged(UnityEngine.Localization.Locale _) { rebuild = true; }
    void OnTasksChanged() { dirty = true; }

    void ApplyDisplayMode()
    {
        if (!canvas) return;
        var scaler = canvas.GetComponent<CanvasScaler>();
        if (scaler) { scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(W, H); scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight; scaler.matchWidthOrHeight = 1; }
        if (useOverlayFallback)
        {
            canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 1000; canvas.enabled = IsOpen;
            if (uiCamera) uiCamera.enabled = false;
        }
        else
        {
            if (!screenTexture || screenTexture.width != renderTextureSize.x || screenTexture.height != renderTextureSize.y)
            {
                if (screenTexture) { uiCamera.targetTexture = null; screenTexture.Release(); Destroy(screenTexture); }
                screenTexture = new RenderTexture(Mathf.Max(16, renderTextureSize.x), Mathf.Max(16, renderTextureSize.y), 16, RenderTextureFormat.ARGB32) { name = "LaptopScreenRT", filterMode = FilterMode.Point, useMipMap = false, antiAliasing = 1, wrapMode = TextureWrapMode.Clamp };
                screenTexture.Create();
            }
            uiCamera.targetTexture = screenTexture;
            canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = uiCamera; canvas.planeDistance = 1; canvas.enabled = true;
            ApplyScreen();
        }
        if (overlayBackdrop) overlayBackdrop.gameObject.SetActive(useOverlayFallback);
        renderFrames = 2;
    }
    void UpdateCue()
    {
        bool cue = AttentionCue && !IsOpen;
        bool bright = cue && Mathf.FloorToInt(Time.unscaledTime / cueStepSeconds) % 2 == 0;
        float brightness = screenEmission * (bright ? 1 + cueScreenBoost : 1);
        if (!Mathf.Approximately(brightness, appliedBrightness)) { appliedBrightness = brightness; ApplyScreen(); }
        if (glowLight) { if (glowBase < 0) glowBase = glowLight.intensity; glowLight.intensity = glowBase * (bright ? 1 + cueGlowBoost : 1); }
        if (cueSource)
        {
            if (cue && cueLoop && !cueSource.isPlaying) { cueSource.clip = cueLoop; cueSource.loop = true; cueSource.Play(); }
            else if (!cue && cueSource.isPlaying) cueSource.Stop();
        }
    }
    void ApplyScreen()
    {
        if (!screenRenderer || !screenTexture) return;
        screenRenderer.GetPropertyBlock(block);
        block.SetTexture("_EmissionMap", screenTexture); block.SetTexture("_BaseMap", screenTexture);
        float b = appliedBrightness >= 0 ? appliedBrightness : screenEmission;
        block.SetColor("_EmissionColor", Color.white * b); block.SetColor("_BaseColor", Color.white * b);
        screenRenderer.SetPropertyBlock(block);
    }

    void Update()
    {
        if (!IsOpen) return;
        if (typingDots.Count > 0) { int lit = Mathf.FloorToInt(Time.unscaledTime / Mathf.Max(.05f, typingBlinkStep)) % 3; for (int i = 0; i < typingDots.Count; i++) if (typingDots[i]) typingDots[i].color = i % 3 == lit ? ink : shade; }
        bool held = key1.IsPressed() || key2.IsPressed();
        if (!held) armed = true;
        else if (armed && SelectedContact != null && !IsBusy(SelectedContact))
        {
            if (key1.WasPressedThisFrame()) { armed = false; Pick(0); }
            else if (key2.WasPressedThisFrame()) { armed = false; Pick(1); }
        }
    }
    void LateUpdate()
    {
        if (rebuild) { rebuild = false; Build(); dirty = true; }
        if (dirty) { dirty = false; Refresh(); }
        UpdateCue();
        if (!uiCamera) return;
        if (useOverlayFallback) { uiCamera.enabled = false; return; }
        // Render every frame while open; when closed, only refresh the screen image after a change.
        uiCamera.enabled = IsOpen || renderFrames > 0;
        if (!IsOpen && renderFrames > 0) renderFrames--;
    }

    // ---------------- public API ----------------
    public void Open()
    {
        if (IsOpen || !built) return;
        IsOpen = true; SelectedContact = null; armed = false;
        ApplyDisplayMode(); Refresh(); phases.ReleaseCursor();
    }
    public void Close()
    {
        if (!IsOpen) return;
        IsOpen = false;
        foreach (var p in playback.Values) if (p.routine != null) StopCoroutine(p.routine);
        if (playerTyping != null) { StopCoroutine(playerTyping); playerTyping = null; } typingByPlayer = false;
        playback.Clear(); UpdateTypingSound();
        Refresh(); if (useOverlayFallback && canvas) canvas.enabled = false;
        renderFrames = 2;
    }
    public void SelectContact(string contactId)
    {
        if (!IsOpen || tasks.Definition.Chat(contactId) == null) return;
        SelectedContact = contactId; tasks.MarkChatOpened(contactId); armed = false; Refresh();
    }
    public void Pick(int index)
    {
        string id = SelectedContact; if (!IsOpen || id == null || IsBusy(id)) return;
        var step = tasks.PendingStep(id); if (step == null || index < 0 || index >= step.choices.Length) return;
        int before = tasks.Transcript(id).Count; var replies = step.choices[index].replies;
        if (!tasks.ChooseChatReply(id, index)) return;
        if (playerTyping != null) StopCoroutine(playerTyping); playerTyping = StartCoroutine(PlayerTypes());
        var p = Get(id); p.visible = before + 1; p.sentIndex = before;
        p.routine = StartCoroutine(ReplyRoutine(id, p, replies));
        Refresh();
    }
    public void LeaveOnRead()
    {
        string id = SelectedContact; if (!IsOpen || id == null || IsBusy(id)) return;
        var thread = tasks.Definition.Chat(id);
        if (!tasks.LeaveChatOnRead(id)) return;
        if (thread.onLeftOnRead == MorningContent.LeftOnReadReaction.TypingThenStops) { var p = Get(id); p.routine = StartCoroutine(LeftOnReadRoutine(id, p)); }
        Refresh();
    }
    // Maps a display pixel to a pixel of the laptop render texture through the screen quad.
    public bool TryMapScreenPoint(Vector2 screenPosition, out Vector2 screenPixel)
    {
        screenPixel = default;
        if (!phases || !phases.view || !screenCollider || !screenTexture) return false;
        if (!screenCollider.Raycast(phases.view.ScreenPointToRay(screenPosition), out var hit, 10f)) return false;
        screenPixel = new Vector2(hit.textureCoord.x * screenTexture.width, hit.textureCoord.y * screenTexture.height); return true;
    }
    // Where a laptop UI element appears on the display (for checks and tests).
    public Vector2 DisplayPointOf(RectTransform target)
    {
        var world = target.TransformPoint(target.rect.center);
        if (useOverlayFallback) return RectTransformUtility.WorldToScreenPoint(null, world);
        var p = uiCamera.WorldToScreenPoint(world);
        var local = new Vector3(p.x / screenTexture.width - .5f, p.y / screenTexture.height - .5f, 0);
        return phases.view.WorldToScreenPoint(screenRenderer.transform.TransformPoint(local));
    }

    // ---------------- playback ----------------
    Playback Get(string id) { if (!playback.TryGetValue(id, out var p)) playback[id] = p = new Playback(); return p; }
    IEnumerator ReplyRoutine(string id, Playback p, MorningContent.ChatLine[] replies)
    {
        yield return new WaitForSeconds(seenAfter); p.sentIndex = -1; Refresh();
        float typingLead = Mathf.Max(0, replyAfter - typingAfter); // how long "typing..." shows before a delayed line
        for (int i = 0; i < replies.Length; i++)
        {
            float custom = replies[i] != null ? replies[i].typingDelay : 0;
            if (i == 0)
            {
                // Default: seen -> typing -> reply. A custom delay stretches the silence before typing starts.
                float total = custom > 0 ? custom : replyAfter;
                yield return new WaitForSeconds(Mathf.Max(0, total - seenAfter - typingLead)); SetTyping(p, true);
                yield return new WaitForSeconds(Mathf.Min(typingLead, total));
            }
            else if (custom > 0)
            {
                SetTyping(p, false); yield return new WaitForSeconds(Mathf.Max(0, custom - typingLead)); SetTyping(p, true);
                yield return new WaitForSeconds(Mathf.Min(typingLead, custom));
            }
            else yield return new WaitForSeconds(betweenReplies);
            p.visible++; Play(messageReceived); Refresh();
        }
        if (replies.Length > 0) SetTyping(p, false);
        p.visible = -1; p.routine = null; armed = false; Refresh();
    }
    IEnumerator LeftOnReadRoutine(string id, Playback p)
    {
        yield return new WaitForSeconds(typingAfter); SetTyping(p, true);
        yield return new WaitForSeconds(leftOnReadTypingSeconds); SetTyping(p, false);
        p.routine = null; Refresh();
    }
    void SetTyping(Playback p, bool on) { p.typing = on; UpdateTypingSound(); Refresh(); }
    // The keyboard is heard while the player's own reply is written, then the send sound; the contact's "typing..." is silent.
    IEnumerator PlayerTypes()
    {
        typingByPlayer = typingLoop && playerTypingSeconds > 0; UpdateTypingSound();
        if (typingByPlayer) yield return new WaitForSeconds(playerTypingSeconds);
        typingByPlayer = false; UpdateTypingSound(); Play(sendClick); playerTyping = null;
    }
    bool typingByPlayer;
    void UpdateTypingSound()
    {
        if (!typingSource) return;
        bool any = typingByPlayer;
        if (any && typingLoop && !typingSource.isPlaying) { typingSource.clip = typingLoop; typingSource.loop = true; typingSource.Play(); }
        else if (!any && typingSource.isPlaying) typingSource.Stop();
    }
    void Play(AudioClip clip) { if (sfxSource && clip) sfxSource.PlayOneShot(clip); }
    List<MorningContent.ChatLine> VisibleLines(string id)
    {
        var lines = tasks.Transcript(id);
        if (playback.TryGetValue(id, out var p) && p.visible >= 0 && p.visible < lines.Count) lines.RemoveRange(p.visible, lines.Count - p.visible);
        return lines;
    }

    // ---------------- building ----------------
    void Build()
    {
        if (!canvas || !tasks) return;
        if (root) Destroy(root.gameObject);
        if (overlayBackdrop) Destroy(overlayBackdrop.gameObject);
        typingDots.Clear();
        overlayBackdrop = Stretch(canvas.transform, "Overlay backdrop"); var bd = overlayBackdrop.gameObject.AddComponent<Image>(); bd.color = new Color(0, 0, 0, .88f);
        overlayBackdrop.gameObject.SetActive(useOverlayFallback);
        root = Box(canvas.transform, "Laptop screen", 0, 0, W, H); root.anchorMin = root.anchorMax = new Vector2(.5f, .5f); root.pivot = new Vector2(.5f, .5f); root.anchoredPosition = Vector2.zero;
        var mask = root.gameObject.AddComponent<RectMask2D>(); mask.enabled = true;

        // Desktop: dithered checker and icons
        var desk = Box(root, "Desktop", 0, 0, W, H).gameObject.AddComponent<RawImage>(); desk.texture = checker; desk.uvRect = new Rect(0, 0, W / 8f, H / 8f); desk.raycastTarget = false;
        Icon(root, 30, 40, IconPc, "laptop.icon.pc"); Icon(root, 30, 150, IconFolder, "laptop.icon.seminar"); Icon(root, 30, 260, IconTrash, "laptop.icon.trash");

        // Window
        var win = Bevel(root, "Window", 132, 36, 1060, 676, panel, true);
        var title = Box(win, "Title bar", 4, 4, 1052, 28, titleBar);
        Text(title, "App", 10, 0, 120, 28, "nhắn", textBoldFont, textBoldMaterial, 22, cream, TextAlignmentOptions.MidlineLeft);
        Text(title, "Version", 70, 0, 120, 28, "v2.3", labelFont, labelMaterial, 24, new Color(cream.r, cream.g, cream.b, .7f), TextAlignmentOptions.MidlineLeft);
        TitleButton(title, 1052 - 3 * 26 - 4, "_"); TitleButton(title, 1052 - 2 * 26 - 4, "box"); TitleButton(title, 1052 - 26 - 4, "x");
        Text(win, "Menu", 12, 32, 600, 26, GameText.UI("laptop.menuRow"), textFont, textMaterial, 20, ink, TextAlignmentOptions.MidlineLeft);

        // Chat list
        Text(win, "Chats heading", 12, 60, 260, 30, GameText.UI("laptop.chats"), labelFont, labelMaterial, 30, ink, TextAlignmentOptions.MidlineLeft);
        var search = Bevel(win, "Search", 8, 92, 272, 30, incomingFill, false);
        Text(search, "Placeholder", 10, 0, 250, 30, GameText.UI("laptop.search"), textFont, textMaterial, 18, mutedText, TextAlignmentOptions.MidlineLeft);
        var rows = Bevel(win, "Chat list", 8, 128, 272, 514, logBackground, false);
        rowsSize = new Vector2(264, 506); listRows = Box(rows, "Rows", 4, 4, rowsSize.x, rowsSize.y); listRows.gameObject.AddComponent<RectMask2D>();

        // Chat area
        header = Bevel(win, "Chat header", 288, 62, 764, 48, panel, true);
        var log = Bevel(win, "Chat log", 288, 114, 764, 348, logBackground, false);
        logSize = new Vector2(756, 340); var viewport = Box(log, "Viewport", 4, 4, logSize.x, logSize.y); viewport.gameObject.AddComponent<RectMask2D>();
        logContent = Box(viewport, "Lines", 0, 0, logSize.x, logSize.y);
        traySize = new Vector2(764, 176); tray = Bevel(win, "Reply tray", 288, 466, traySize.x, traySize.y, panel, true);
        trayButtons = Box(tray, "Tray content", 0, 0, traySize.x, traySize.y);

        // Status bar
        statusLeft = Bevel(win, "Status connection", 6, 646, 220, 26, panel, false);
        statusRight = Bevel(win, "Status typing", 230, 646, 824, 26, panel, false);

        // Taskbar
        var bar = Bevel(root, "Taskbar", 0, H - 34, W, 34, panel, true);
        var menu = Bevel(bar, "Menu button", 4, 4, 92, 26, panel, true);
        Text(menu, "Label", 0, 0, 92, 26, GameText.UI("laptop.menu"), labelFont, labelMaterial, 26, ink, TextAlignmentOptions.Center);
        var tile = Bevel(bar, "Active app", 102, 4, 180, 26, logBackground, false);
        Text(tile, "Label", 10, 0, 160, 26, "nhắn", textBoldFont, textBoldMaterial, 20, ink, TextAlignmentOptions.MidlineLeft);
        taskbarRight = Bevel(bar, "Tray", W - 300, 4, 296, 26, panel, false);

        // CRT overlay (on top, never blocks clicks)
        crt = Box(root, "CRT overlay", 0, 0, W, H);
        var sl = Box(crt, "Scanlines", 0, 0, W, H).gameObject.AddComponent<RawImage>(); sl.texture = scanlines; sl.uvRect = new Rect(0, 0, 1, H / 4f); sl.color = new Color(1, 1, 1, scanlineStrength); sl.raycastTarget = false;
        var vg = Box(crt, "Vignette", 0, 0, W, H).gameObject.AddComponent<RawImage>(); vg.texture = vignette; vg.color = new Color(1, 1, 1, vignetteStrength); vg.raycastTarget = false;
        built = true; renderFrames = 2;
    }

    // ---------------- refresh (dynamic parts) ----------------
    void Refresh()
    {
        if (!built) return;
        if (crt) crt.gameObject.SetActive(crtOverlay);
        var day = tasks.Definition;
        if (SelectedContact != null && day.Chat(SelectedContact) == null) SelectedContact = null;
        RefreshRows(day); RefreshHeader(day); RefreshLog(day); RefreshTray(day);
        // Status bar and taskbar
        Clear(statusLeft, 1); Clear(statusRight, 1); Clear(taskbarRight, 1);
        Text(statusLeft, "Text", 8, 0, 204, 26, GameText.UI("laptop.connected"), labelFont, labelMaterial, 24, ink, TextAlignmentOptions.MidlineLeft);
        var typingId = playback.Where(p => p.Value.typing).Select(p => p.Key).FirstOrDefault();
        var typingName = typingId != null ? tasks.content.Contact(typingId)?.Name ?? typingId : null;
        Text(statusRight, "Text", 8, 0, 800, 26, typingName != null ? GameText.Format(GameText.GameUI, "laptop.isTyping", typingName.ToUpperInvariant()) : GameText.UI("laptop.idle"), labelFont, labelMaterial, 24, ink, TextAlignmentOptions.MidlineLeft);
        Text(taskbarRight, "Battery", 8, 0, 120, 26, GameText.Format(GameText.GameUI, "laptop.battery", day.laptopBattery), labelFont, labelMaterial, 24, day.laptopBatteryLow ? ruby : ink, TextAlignmentOptions.MidlineLeft);
        Text(taskbarRight, "Clock", 130, 0, 158, 26, GameText.Format(GameText.GameUI, "laptop.day", tasks.CurrentDay) + " " + day.laptopClock, labelFont, labelMaterial, 24, ink, TextAlignmentOptions.MidlineRight);
        renderFrames = 2;
    }
    void RefreshRows(MorningContent.Day day)
    {
        Clear(listRows);
        float y = 0; float w = rowsSize.x;
        foreach (var thread in day.chats)
        {
            var contact = tasks.content.Contact(thread.contactId); if (contact == null) continue;
            string id = thread.contactId; bool selected = id == SelectedContact; int unread = tasks.UnreadCount(id);
            var row = Box(listRows, "Row " + id, 0, y, w, 52, selected ? titleBar : new Color(0, 0, 0, 0));
            row.GetComponent<Image>().raycastTarget = true;
            var button = row.gameObject.AddComponent<Button>(); button.transition = Selectable.Transition.None; button.onClick.AddListener(() => SelectContact(id));
            Avatar(row, 8, 8, contact);
            var lines = VisibleLines(id); var last = lines.LastOrDefault(l => l.kind != Kind.DateSeparator);
            Color main = selected ? cream : ink, sub = selected ? new Color(cream.r, cream.g, cream.b, .75f) : mutedText;
            Text(row, "Name", 52, 3, w - 52 - 64, 24, contact.Name, unread > 0 ? textBoldFont : textFont, unread > 0 ? textBoldMaterial : textMaterial, 22, main, TextAlignmentOptions.MidlineLeft);
            string preview = last == null ? "" : last.kind == Kind.Outgoing ? GameText.UI("laptop.you") + last.Text : last.kind == Kind.System ? "** " + last.Text + " **" : last.Text;
            Text(row, "Preview", 52, 27, w - 52 - 40, 22, preview, textFont, textMaterial, 18, sub, TextAlignmentOptions.MidlineLeft);
            string time = last == null ? "" : !string.IsNullOrEmpty(last.time) ? last.time : last.kind == Kind.Outgoing ? day.laptopClock : "";
            Text(row, "Time", w - 70, 3, 64, 22, time, labelFont, labelMaterial, 22, sub, TextAlignmentOptions.MidlineRight);
            if (unread > 0)
            {
                var badge = Box(row, "Unread", w - 34, 28, 28, 20, ruby);
                Text(badge, "Count", 0, 0, 28, 20, unread.ToString(), labelFont, labelMaterial, 22, cream, TextAlignmentOptions.Center);
            }
            y += 52;
        }
    }
    void RefreshHeader(MorningContent.Day day)
    {
        Clear(header, 1);
        if (SelectedContact == null) return;
        var contact = tasks.content.Contact(SelectedContact); var thread = day.Chat(SelectedContact);
        Avatar(header, 8, 6, contact);
        Text(header, "Name", 54, 2, 600, 26, contact.Name, textBoldFont, textBoldMaterial, 24, ink, TextAlignmentOptions.MidlineLeft);
        bool typing = playback.TryGetValue(SelectedContact, out var p) && p.typing;
        Text(header, "Status", 54, 25, 600, 20, typing ? GameText.UI("laptop.typing") : thread.Status, labelFont, labelMaterial, 22, typing ? titleBar : mutedText, TextAlignmentOptions.MidlineLeft);
    }
    void RefreshLog(MorningContent.Day day)
    {
        Clear(logContent); typingDots.Clear();
        if (SelectedContact == null)
        {
            Text(logContent, "Select", 0, 0, logSize.x, logSize.y, GameText.UI(day.chats.Length == 0 ? "chat.none" : "laptop.selectChat"), labelFont, labelMaterial, 30, shade, TextAlignmentOptions.Center);
            return;
        }
        var lines = VisibleLines(SelectedContact);
        playback.TryGetValue(SelectedContact, out var p);
        var items = new List<RectTransform>();
        for (int i = 0; i < lines.Count; i++) items.Add(LineItem(lines[i], p != null && p.sentIndex == i, day));
        if (p != null && p.typing) items.Add(TypingItem());
        // Newest at the bottom; older lines scroll off the top.
        float bottom = logSize.y - 8;
        for (int i = items.Count - 1; i >= 0; i--)
        {
            var item = items[i]; float h = item.sizeDelta.y; float top = bottom - h;
            item.anchoredPosition = new Vector2(0, -Mathf.Round(top));
            bottom = top - 8;
            if (bottom < -60) { for (int k = i - 1; k >= 0; k--) Destroy(items[k].gameObject); break; }
        }
    }
    RectTransform LineItem(MorningContent.ChatLine line, bool sending, MorningContent.Day day)
    {
        float w = logSize.x;
        switch (line.kind)
        {
            case Kind.DateSeparator:
            {
                var item = Box(logContent, "Date", 0, 0, w, 30);
                var dash = Box(item, "Dashes", 16, 14, w - 32, 2).gameObject.AddComponent<RawImage>(); dash.texture = dashes; dash.uvRect = new Rect(0, 0, (w - 32) / 16f, 1); dash.color = shade; dash.raycastTarget = false;
                var label = Text(item, "Label", 0, 0, w, 30, line.Text, labelFont, labelMaterial, 24, shade, TextAlignmentOptions.Center);
                float lw = label.GetPreferredValues(line.Text).x + 24;
                var back = Box(item, "Label back", Mathf.Round((w - lw) / 2), 4, lw, 22, logBackground); back.SetSiblingIndex(1);
                return item;
            }
            case Kind.System:
            {
                var item = Box(logContent, "System", 0, 0, w, 28);
                Text(item, "Text", 0, 0, w, 28, "** " + line.Text + (string.IsNullOrEmpty(line.time) ? "" : " " + line.time) + " **", labelFont, labelMaterial, 24, ruby, TextAlignmentOptions.Center);
                return item;
            }
            default:
            {
                bool outgoing = line.kind == Kind.Outgoing;
                float maxText = Mathf.Round(w * .64f) - 24;
                var item = Box(logContent, outgoing ? "Outgoing" : "Incoming", 0, 0, w, 10);
                var text = Text(item, "Text", 0, 0, maxText, 10, line.Text, textFont, textMaterial, 24, outgoing ? cream : ink, TextAlignmentOptions.TopLeft, true);
                var size = text.GetPreferredValues(line.Text, maxText, 0);
                float tw = Mathf.Ceil(Mathf.Min(size.x, maxText)), th = Mathf.Ceil(size.y);
                float bw = tw + 24, bh = th + 16, x = outgoing ? w - 14 - bw : 12;
                RectTransform bubble;
                if (outgoing) bubble = Box(item, "Bubble", x, 0, bw, bh, titleBar);
                else
                {
                    Box(item, "Shadow", x + 3, 3, bw, bh, shade);
                    bubble = Box(item, "Bubble", x, 0, bw, bh, ink);
                    Box(bubble, "Fill", 2, 2, bw - 4, bh - 4, incomingFill);
                }
                text.transform.SetParent(bubble, false); Place(text.rectTransform, 12, 8, tw + 2, th);
                string under = outgoing ? (sending ? GameText.UI("laptop.sent") : GameText.Format(GameText.GameUI, "laptop.seen", day.laptopClock)) : line.time;
                float uh = string.IsNullOrEmpty(under) ? 0 : 22;
                if (uh > 0) Text(item, "Under", outgoing ? w - 14 - 300 : x + 2, bh + 4, 300, uh, under, labelFont, labelMaterial, 20, mutedText, outgoing ? TextAlignmentOptions.TopRight : TextAlignmentOptions.TopLeft);
                item.sizeDelta = new Vector2(w, bh + 4 + uh);
                return item;
            }
        }
    }
    RectTransform TypingItem()
    {
        var item = Box(logContent, "Typing", 0, 0, logSize.x, 34);
        Box(item, "Shadow", 15, 3, 70, 30, shade);
        var bubble = Box(item, "Bubble", 12, 0, 70, 30, ink); Box(bubble, "Fill", 2, 2, 66, 26, incomingFill);
        for (int i = 0; i < 3; i++) { var d = Box(bubble, "Dot " + i, 14 + i * 16, 11, 8, 8, shade); typingDots.Add(d.GetComponent<Image>()); }
        return item;
    }
    void RefreshTray(MorningContent.Day day)
    {
        Clear(trayButtons);
        if (SelectedContact == null || IsBusy(SelectedContact)) return;
        string id = SelectedContact;
        if (tasks.IsChatFinished(id))
        {
            Text(trayButtons, "Done", 0, 0, traySize.x, traySize.y, GameText.UI(tasks.Chat(id).leftOnRead ? "laptop.leftOnReadDone" : "laptop.nothingLeft"), labelFont, labelMaterial, 30, shade, TextAlignmentOptions.Center);
            return;
        }
        var step = tasks.PendingStep(id); if (step == null) return;
        Text(trayButtons, "Label", 14, 8, 200, 26, GameText.UI("laptop.reply"), labelFont, labelMaterial, 26, ink, TextAlignmentOptions.MidlineLeft);
        float y = 38;
        for (int i = 0; i < step.choices.Length && i < 2; i++) { int index = i; ReplyButton(trayButtons, 14, y, traySize.x - 28, (i + 1).ToString(), step.choices[i].Text, () => Pick(index)); y += 50; }
        // Quiet text button, no number key.
        string leave = GameText.UI("laptop.leaveOnRead");
        var link = Box(trayButtons, "Leave it on read", 16, y + 2, 10, 28, new Color(0, 0, 0, 0)); link.GetComponent<Image>().raycastTarget = true;
        var lt = Text(link, "Text", 0, 0, 10, 28, leave, textFont, textMaterial, 20, mutedText, TextAlignmentOptions.MidlineLeft); lt.fontStyle = FontStyles.Underline;
        float lw = Mathf.Ceil(lt.GetPreferredValues(leave).x) + 4; link.sizeDelta = new Vector2(lw, 28); lt.rectTransform.sizeDelta = new Vector2(lw, 28);
        var lb = link.gameObject.AddComponent<Button>(); lb.transition = Selectable.Transition.None; lb.onClick.AddListener(LeaveOnRead);
        var ring = DottedRing(link, -4); var pb = link.gameObject.AddComponent<LaptopPixelButton>(); pb.focusRing = ring.gameObject; ring.gameObject.SetActive(false);
    }

    // ---------------- widgets ----------------
    void ReplyButton(Transform parent, float x, float y, float w, string key, string label, UnityEngine.Events.UnityAction onClick)
    {
        var b = Box(parent, "Reply " + key, x, y, w, 44, panel); b.GetComponent<Image>().raycastTarget = true;
        var raised = Edges(b, w, 44, true); var sunken = Edges(b, w, 44, false); sunken.gameObject.SetActive(false);
        var content = Box(b, "Content", 0, 0, w, 44);
        var keyBox = Bevel(content, "Key", 8, 8, 28, 28, logBackground, false);
        Text(keyBox, "Number", 0, 0, 28, 28, key, labelFont, labelMaterial, 28, ink, TextAlignmentOptions.Center);
        Text(content, "Text", 48, 0, w - 60, 44, label, textFont, textMaterial, 22, ink, TextAlignmentOptions.MidlineLeft);
        var ring = DottedRing(b, 4); ring.gameObject.SetActive(false);
        var button = b.gameObject.AddComponent<Button>(); button.transition = Selectable.Transition.None; button.onClick.AddListener(onClick);
        var pixel = b.gameObject.AddComponent<LaptopPixelButton>(); pixel.raised = raised.gameObject; pixel.sunken = sunken.gameObject; pixel.focusRing = ring.gameObject; pixel.content = content;
    }
    void TitleButton(Transform title, float x, string glyph)
    {
        var b = Bevel(title, "Title " + glyph, x, 4, 22, 20, panel, true);
        if (glyph == "box") { Box(b, "Outer", 6, 5, 10, 9, ink); Box(b, "Inner", 8, 8, 6, 4, panel); }
        else Text(b, "Glyph", 0, -3, 22, 20, glyph, labelFont, labelMaterial, 26, ink, TextAlignmentOptions.Center);
    }
    void Avatar(Transform parent, float x, float y, MorningContent.ChatContact contact)
    {
        var border = Box(parent, "Avatar", x, y, 36, 36, ink);
        Box(border, "Color", 2, 2, 32, 32, contact.color);
        Text(border, "Initial", 0, 0, 36, 36, contact.initial, labelFont, labelMaterial, 32, cream, TextAlignmentOptions.Center);
    }
    void Icon(Transform parent, float x, float y, string[] art, string labelKey)
    {
        var tex = PixelArt(art); var img = Box(parent, "Icon " + labelKey, x + 18, y, 64, 64).gameObject.AddComponent<RawImage>(); img.texture = tex; img.raycastTarget = false;
        Text(parent, "Icon label " + labelKey, x - 20, y + 68, 140, 28, GameText.UI(labelKey), labelFont, labelMaterial, 28, cream, TextAlignmentOptions.Top);
    }
    RectTransform Bevel(Transform parent, string name, float x, float y, float w, float h, Color fill, bool raised)
    {
        var r = Box(parent, name, x, y, w, h, fill); Edges(r, w, h, raised); return r;
    }
    // 2px bevel: raised = light top-left, ink bottom-right with inner shade; sunken is the reverse.
    RectTransform Edges(Transform parent, float w, float h, bool raised)
    {
        var e = Box(parent, raised ? "Bevel raised" : "Bevel sunken", 0, 0, w, h);
        Color outerTL = raised ? bevelLight : shade, innerTL = raised ? bevelLight : ink, outerBR = raised ? ink : bevelLight, innerBR = raised ? shade : panel;
        Box(e, "T", 0, 0, w, 2, outerTL); Box(e, "L", 0, 0, 2, h, outerTL);
        Box(e, "B", 0, h - 2, w, 2, outerBR); Box(e, "R", w - 2, 0, 2, h, outerBR);
        if (!raised) { Box(e, "T2", 2, 2, w - 4, 2, innerTL); Box(e, "L2", 2, 2, 2, h - 4, innerTL); }
        else { Box(e, "B2", 2, h - 4, w - 4, 2, innerBR); Box(e, "R2", w - 4, 2, 2, h - 4, innerBR); }
        return e;
    }
    RectTransform DottedRing(RectTransform target, float inset)
    {
        var size = target.sizeDelta; var ring = Box(target, "Focus ring", inset, inset, size.x - inset * 2, size.y - inset * 2);
        float w = ring.sizeDelta.x, h = ring.sizeDelta.y;
        void Side(string n, float x, float y, float sw, float sh, bool vertical)
        {
            var img = Box(ring, n, x, y, sw, sh).gameObject.AddComponent<RawImage>(); img.color = ink; img.raycastTarget = false;
            img.texture = vertical ? dotsV : dots; img.uvRect = vertical ? new Rect(0, 0, 1, sh / 8f) : new Rect(0, 0, sw / 8f, 1);
        }
        Side("Top", 0, 0, w, 2, false); Side("Bottom", 0, h - 2, w, 2, false); Side("Left", 0, 0, 2, h, true); Side("Right", w - 2, 0, 2, h, true);
        return ring;
    }
    RectTransform Box(Transform parent, string name, float x, float y, float w, float h, Color? color = null)
    {
        var go = new GameObject(name, typeof(RectTransform)); go.layer = canvas.gameObject.layer;
        var rt = (RectTransform)go.transform; rt.SetParent(parent, false); Place(rt, x, y, w, h);
        if (color.HasValue) { var img = go.AddComponent<Image>(); img.color = color.Value; img.raycastTarget = false; }
        return rt;
    }
    RectTransform Stretch(Transform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform)); go.layer = canvas.gameObject.layer;
        var rt = (RectTransform)go.transform; rt.SetParent(parent, false); rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero; return rt;
    }
    static void Place(RectTransform rt, float x, float y, float w, float h)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0, 1);
        rt.anchoredPosition = new Vector2(Mathf.Round(x), -Mathf.Round(y)); rt.sizeDelta = new Vector2(Mathf.Round(w), Mathf.Round(h));
    }
    TextMeshProUGUI Text(Transform parent, string name, float x, float y, float w, float h, string value, TMP_FontAsset font, Material material, float size, Color color, TextAlignmentOptions align, bool wrap = false)
    {
        // Keep the box at least one line tall so TMP never hides the line (Ellipsis also truncates vertically).
        float minH = Mathf.Ceil(size * 1.4f);
        if (h < minH) { bool top = align == TextAlignmentOptions.TopLeft || align == TextAlignmentOptions.Top || align == TextAlignmentOptions.TopRight; if (!top) y -= (minH - h) / 2; h = minH; }
        var rt = Box(parent, name, x, y, w, h); var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (font) t.font = font; if (material) t.fontSharedMaterial = material;
        t.fontSize = size; t.color = color; t.alignment = align; t.richText = false; t.raycastTarget = false; t.margin = Vector4.zero;
        t.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap; t.overflowMode = wrap ? TextOverflowModes.Overflow : TextOverflowModes.Ellipsis;
        t.text = value ?? ""; return t;
    }
    static void Clear(Transform parent, int keepFirst = 0)
    {
        for (int i = parent.childCount - 1; i >= keepFirst; i--) { var c = parent.GetChild(i).gameObject; c.SetActive(false); Destroy(c); }
    }

    // ---------------- generated pixel textures ----------------
    void CreateTextures()
    {
        checker = Tex(2, 2, (x, y) => (x + y) % 2 == 0 ? desktopA : desktopB);
        dots = Tex(2, 1, (x, y) => x == 0 ? Color.white : Color.clear);
        dotsV = Tex(1, 2, (x, y) => y == 0 ? Color.white : Color.clear);
        dashes = Tex(4, 1, (x, y) => x < 2 ? Color.white : Color.clear);
        scanlines = Tex(1, 2, (x, y) => y == 0 ? Color.black : Color.clear);
        // Stepped (4 levels) vignette, stretched with point filtering so it stays blocky.
        vignette = Tex(160, 100, (x, y) => { float dx = (x + .5f) / 160f * 2 - 1, dy = (y + .5f) / 100f * 2 - 1; float d = Mathf.Clamp01((Mathf.Sqrt(dx * dx * .85f + dy * dy) - .75f) / .6f); return new Color(0, 0, 0, Mathf.Floor(d * d * 6) / 6f); });
        vignette.wrapMode = TextureWrapMode.Clamp;
    }
    static Texture2D Tex(int w, int h, Func<int, int, Color> pixel)
    {
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat, hideFlags = HideFlags.DontSave };
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) t.SetPixel(x, y, pixel(x, y));
        t.Apply(false); return t;
    }
    Texture2D PixelArt(string[] art)
    {
        int h = art.Length, w = art[0].Length;
        return Tex(w, h, (x, y) =>
        {
            char c = art[h - 1 - y][x];
            switch (c) { case 'k': return ink; case 'w': return cream; case 'g': return panel; case 's': return shade; case 'b': return titleBar; case 'y': return Hex(0xC9A227); case 'c': return Hex(0x6E8FA8); default: return Color.clear; }
        });
    }
    static readonly string[] IconPc = {
        "................", ".kkkkkkkkkkkkkk.", ".kggggggggggggk.", ".kgbbbbbbbbbbgk.", ".kgbccbbbbbbbgk.", ".kgbcbbbbbbbbgk.", ".kgbbbbbbbbbbgk.", ".kgbbbbbbbbbbgk.",
        ".kgbbbbbbbbbbgk.", ".kggggggggggggk.", ".kkkkkkkkkkkkkk.", "......kggk......", "....kkkkkkkk....", "...kggggggggk...", "...kkkkkkkkkk...", "................" };
    static readonly string[] IconFolder = {
        "................", "................", ".kkkkk..........", "kyyyyyk.........", "kyyyyyykkkkkkkk.", "kyyyyyyyyyyyyyk.", "kwwwwwwwwwwwwwk.", "kyyyyyyyyyyyyyk.",
        "kyyyyyyyyyyyyyk.", "kyyyyyyyyyyyyyk.", "kyyyyyyyyyyyyyk.", "kyyyyyyyyyyyyyk.", "kyyyyyyyyyyyyyk.", "kkkkkkkkkkkkkkk.", "................", "................" };
    static readonly string[] IconTrash = {
        "................", "......kkkk......", ".kkkkkkkkkkkkkk.", ".kggggggggggggk.", ".kkkkkkkkkkkkkk.", "..kgggggggggk...", "..kgsgsgsgsgk...", "..kgsgsgsgsgk...",
        "..kgsgsgsgsgk...", "..kgsgsgsgsgk...", "..kgsgsgsgsgk...", "..kgsgsgsgsgk...", "..kgggggggggk...", "..kkkkkkkkkkk...", "................", "................" };
}
