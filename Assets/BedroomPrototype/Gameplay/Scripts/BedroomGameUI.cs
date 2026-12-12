using System.Linq;
using TMPro;
using UnityEngine;

public sealed partial class BedroomGameUI : MonoBehaviour
{
    public BedroomPhaseController phases;
    public MorningTaskManager tasks;
    public PlayerInteractor interactor;
    public TMP_Text prompt, checklist, status, modalTitle, modalBody, crosshair;
    public GameObject checklistPanel, modalPanel;
    public Transform buttonRoot;
    public UnityEngine.UI.Button buttonTemplate, closeButton;
    public UnityEngine.UI.Image fade;
    [Tooltip("Retro messenger on the laptop screen. Leave empty to use the plain text window.")] public LaptopChatUI laptop;
    public bool LaptopOpen => laptop && laptop.IsOpen;
    public bool LaptopFramed => laptop && laptop.IsFramed;
    [Tooltip("Game over and night-survived screens.")] public NightScreens nightScreens;
    public PauseMenu pauseMenu;
    public bool ScreenOpen => (nightScreens && nightScreens.IsShowing) || (pauseMenu && pauseMenu.IsOpen);
    public bool PuzzleOpen => phases.tornDrawing && phases.tornDrawing.ViewOpen;
    public bool ModalOpen => modalPanel.activeSelf || DialogueActive || LaptopOpen || PuzzleOpen || ScreenOpen;
    static readonly string[] ClockKeys = { "clock.0", "clock.1", "clock.2", "clock.3", "clock.4", "clock.5", "clock.6" };
    void Awake() { buttonTemplate.gameObject.SetActive(false); modalPanel.SetActive(false); closeButton.onClick.AddListener(CloseModal); SetFade(0); InitializeDialogue(); }
    void Update()
    {if(GamePause.IsPaused)return;
        UpdateDialogue();
        bool desk = phases.State == BedroomPhase.MorningDesk && !phases.IsTransitioning && !(phases.opening && phases.opening.HidesChecklist);
        bool hidden = phases.EndingActive && phases.ending && phases.ending.HidesHud; // the ending's black and white screens
        prompt.text = !hidden && !ModalOpen && !phases.IsTransitioning ? PromptText(interactor.CurrentPromptKind, interactor.CurrentPrompt) : "";
        checklistPanel.SetActive(desk && !LaptopOpen && !PuzzleOpen && GameSettings.HintsOn); // the objective list is a hint
        if (desk) checklist.text = GameText.Format(GameText.GameUI, "checklist.header", tasks.CurrentDay) + "\n" + string.Join("\n", tasks.Definition.objectives.Select(o => (tasks.IsComplete(o.id) ? "[x] " : "[ ] ") + string.Format(o.Label, phases.facePry ? phases.facePry.Removed : 0))) + "\n\n" + GameText.UI("checklist.footer");
        status.text = (phases.State == BedroomPhase.NightIntroduction || phases.State == BedroomPhase.NightGameplay || phases.State == BedroomPhase.NightWon || phases.State == BedroomPhase.NightLost) ? GameText.Format(GameText.GameUI, "status.night", tasks.CurrentDay, GameText.UI(ClockKeys[phases.night.Hour])) : GameText.Format(GameText.GameUI, "status.day", tasks.CurrentDay);
        bool nightClock = phases.State == BedroomPhase.NightIntroduction || phases.State == BedroomPhase.NightGameplay || phases.State == BedroomPhase.NightWon || phases.State == BedroomPhase.NightLost;
        status.gameObject.SetActive(!hidden && !(phases.opening && phases.opening.HidesHud) && (nightClock || DevMode.DebugTextVisible)); // the night clock is part of the game; the day counter is developer-only
        crosshair.gameObject.SetActive(!hidden && !ModalOpen && !phases.IsTransitioning && (phases.State == BedroomPhase.MorningExploration || desk || phases.State == BedroomPhase.NightGameplay));
        // With Hints off, the dot is the only sign that something can be used: it grows (8 -> 16) and brightens.
        bool usable = crosshair.gameObject.activeSelf && interactor.CurrentTarget != null && interactor.CurrentPromptKind == PromptKind.Action;
        crosshair.fontSize = usable ? PixelUi.Body : PixelUi.Tag; crosshair.color = new Color(PixelUi.TextColor.r, PixelUi.TextColor.g, PixelUi.TextColor.b, usable ? 1 : .5f);
    }
    // What the interaction prompt shows: instructions only with Hints, the character's thoughts always, blocked-action reasons only in developer mode.
    public static string PromptText(PromptKind kind, string text)
    {
        if (string.IsNullOrEmpty(text)) return "";
        switch (kind) { case PromptKind.Action: return GameSettings.HintsOn ? text : ""; case PromptKind.Thought: return text; case PromptKind.Reason: return DevMode.DebugTextVisible ? text : ""; default: return ""; }
    }
    public void SetFade(float alpha) { var c = fade.color; c.a = Mathf.Clamp01(alpha); fade.color = c; fade.raycastTarget = alpha > .01f; }
    void ClearButtons() { foreach (Transform t in buttonRoot) if (t.gameObject != buttonTemplate.gameObject) { t.gameObject.SetActive(false); Destroy(t.gameObject); } }
    void Show(string title, string body, bool canClose = true)
    {
        modalPanel.SetActive(true); modalTitle.text = title; modalBody.text = body; closeButton.gameObject.SetActive(canClose); ClearButtons(); phases.ReleaseCursor();
        var closeLabel = closeButton.GetComponentInChildren<TMP_Text>(true); if (closeLabel) closeLabel.gameObject.SetActive(GameSettings.HintsOn); // "Close [Escape]" is a hint
    }
    void AddButton(string label, UnityEngine.Events.UnityAction action)
    {
        var b = Instantiate(buttonTemplate, buttonRoot); b.name = label; b.GetComponentInChildren<TMP_Text>(true).text = label; b.onClick.RemoveAllListeners(); b.onClick.AddListener(action); b.gameObject.SetActive(true);
    }
    public void CloseModal()
    {
        if (DialogueActive) { CancelDialogue(); return; }
        if (PuzzleOpen) { phases.tornDrawing.CloseView(); return; }
        if (LaptopOpen) { laptop.Close(); if (!phases.IsTransitioning) phases.CaptureCursor(); return; }
        if (phases.State == BedroomPhase.NightWon || phases.State == BedroomPhase.NightLost) return;
        modalPanel.SetActive(false); ClearButtons(); if (!phases.IsTransitioning) phases.CaptureCursor();
    }
    public void DismissResult() { modalPanel.SetActive(false); ClearButtons(); if (nightScreens) nightScreens.Hide(); }
    public void OpenLaptop()
    {
        if (phases.State != BedroomPhase.MorningDesk || phases.IsTransitioning) return;
        if (!tasks.Definition.objectives.Any(o => o.id == tasks.Definition.laptopObjectiveId)) return; // Days 2-3: nobody writes any more
        if (laptop) { if (!modalPanel.activeSelf && !DialogueActive) laptop.Open(); return; }
        // Interim text view of the chat threads (replaced by the retro laptop screen).
        var thread = tasks.Definition.chats.FirstOrDefault(t => !tasks.IsChatFinished(t.contactId));
        if (thread == null) { if (DevMode.Enabled) Show(GameText.UI("laptop.title"), GameText.UI("laptop.allDone")); return; } // only reached without the laptop prototype
        tasks.MarkChatOpened(thread.contactId);
        var contact = tasks.content.Contact(thread.contactId);
        var body = string.Join("\n", tasks.Transcript(thread.contactId).Select(l =>
            l.kind == MorningContent.ChatLineKind.DateSeparator ? "— " + l.Text + " —" :
            l.kind == MorningContent.ChatLineKind.System ? "** " + l.Text + " " + l.time + " **" :
            (l.kind == MorningContent.ChatLineKind.Outgoing ? "> " : "") + l.Text + (string.IsNullOrEmpty(l.time) ? "" : "  " + l.time)));
        Show(GameText.Format(GameText.GameUI, "laptop.titleSender", contact != null ? contact.Name : thread.contactId), body);
        var step = tasks.PendingStep(thread.contactId); string id = thread.contactId;
        if (step != null) for (int i = 0; i < step.choices.Length; i++) { int reply = i; AddButton(step.choices[i].Text, () => { if (tasks.ChooseChatReply(id, reply)) OpenLaptop(); }); }
        AddButton(GameText.UI("laptop.leaveOnRead"), () => { if (tasks.LeaveChatOnRead(id)) OpenLaptop(); });
    }
    public void OpenTruth()
    {
        if(phases.State!=BedroomPhase.MorningDesk||phases.IsTransitioning||DialogueActive||modalPanel.activeSelf)return;
        int step=tasks.Current.conversationStep;var sequence=ScriptableObject.CreateInstance<DialogueSequence>();sequence.hideFlags=HideFlags.DontSave;sequence.sequenceId="morning-truth-"+tasks.CurrentDay;sequence.blockMovement=true;
        // The Truth only talks once the day's other objectives are done; with messages left (Day 1) the player thinks of them.
        if(!tasks.TruthUnlocked&&!tasks.Definition.objectives.Any(o=>o.id==tasks.Definition.laptopObjectiveId)){Destroy(sequence);return;}
        if(!tasks.TruthUnlocked){sequence.sequenceId+="-later";sequence.autoAdvanceSeconds=2.5f;sequence.advanceWithInteract=true;sequence.lines=new[]{new DialogueLine{speaker="Thought",text=GameText.UI(tasks.IsComplete(tasks.Definition.laptopObjectiveId)||!System.Array.Exists(tasks.Definition.objectives,o=>o.id==tasks.Definition.laptopObjectiveId)?"prompt.truthNotYet":"prompt.truthLater")}};if(!TryShowDialogue(sequence,null,null,null))Destroy(sequence);return;}
        sequence.lines=step>=tasks.Definition.conversation.Length?new[]{new DialogueLine{speaker="TheTruth",text=GameText.UI("truth.finished")}}:tasks.Definition.conversation.Skip(step).Select(c=>new DialogueLine{speaker="TheTruth",text=c.Line,choices=Enumerable.Range(0,c.ReplyCount).Select(r=>new DialogueChoice{text=c.Reply(r)}).ToArray()}).ToArray();
        if(!TryShowDialogue(sequence,null,null,(line,reply)=>tasks.ReplyToTruth(reply)))Destroy(sequence);
    }
    // Night results use the full-screen NightScreens (hard cut / 6:00 clock), not the modal panel.
    public void ShowGameOver(LoseCause cause) { CancelDialogue(); modalPanel.SetActive(false); ClearButtons(); nightScreens.ShowGameOver(cause); }
    public void ShowNightSurvived(int night, bool lastNight) { CancelDialogue(); modalPanel.SetActive(false); ClearButtons(); nightScreens.ShowNightSurvived(night, lastNight); }
}





