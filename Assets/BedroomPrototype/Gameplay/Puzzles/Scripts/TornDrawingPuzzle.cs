using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Day 2 morning: six torn pieces of a childhood drawing. The first lies on the floor by the bed; picking it up makes the
// other five appear around the room. With all six, the desk offers to put them together (TornDrawingView). When the
// drawing is whole and the thoughts are over, the objective is done and The Truth reacts.
// All text comes from the Morning and GameUI tables. Objectives and prompts follow the Hints setting, thoughts always show.
[DefaultExecutionOrder(90)]
public sealed class TornDrawingPuzzle : MonoBehaviour
{
    public BedroomPhaseController phases;
    public TornDrawingView view;
    [Tooltip("Piece 0 is the one by the bed.")] public TornPaperScrap[] scraps = new TornPaperScrap[6];
    [Tooltip("The collected pieces on the desk, shown once all six are found.")] public GameObject deskPile;
    [Tooltip("Where the player looks when the drawing is put away.")] public Transform truthFocus;
    public int day = 2; public string objectiveId = "puzzle";
    [Tooltip("Morning table: shown when the player first looks at piece 0.")] public string[] firstLookKeys = { "d2.find.first", "d2.find.more" };
    public string allFoundKey = "d2.find.all";
    [Tooltip("Morning table: played over the finished drawing.")] public string[] doneKeys = { "d2.done.line0", "d2.done.line1", "d2.done.line2", "d2.done.line3" };
    [Tooltip("Seconds a fully shown thought stays before it advances on its own (E or a click advances it too).")] [Min(0)] public float thoughtSeconds = 2.5f, doneThoughtSeconds = 4;
    [Tooltip("The finished drawing alone, before the first thought.")] [Min(0)] public float holdFinishedSeconds = 1.2f;

    readonly bool[] found = new bool[6]; bool lookedAtFirst, finishing;
    MorningTaskManager Tasks => phases.tasks;
    public int FoundCount => found.Count(f => f);
    public bool AllFound => FoundCount == found.Length;
    public bool ViewOpen => view && view.IsOpen;
    bool Today => Tasks.CurrentDay == day && !Tasks.IsComplete(objectiveId);
    public bool Active => Today && !phases.EndingActive && (phases.State == BedroomPhase.MorningExploration || phases.State == BedroomPhase.MorningDesk);
    public bool CanAssemble => Active && AllFound && !finishing && phases.State == BedroomPhase.MorningDesk;
    // Shown by MorningOpeningController in the usual objective line.
    public string ObjectiveText => !Active || FoundCount == 0 || ViewOpen ? null : AllFound ? GameText.UI("objective.assemble") : GameText.Format(GameText.GameUI, "objective.findPieces", FoundCount);

    void Start() { if (view) view.Completed += OnDrawingComplete; Refresh(); }
    void OnDestroy() { if (view) view.Completed -= OnDrawingComplete; }

    void Update()
    {
        if (GamePause.IsPaused) return;
        if (!Today && Tasks.CurrentDay != day && FoundCount > 0) ResetPuzzle();
        Refresh();
        if (Active && !lookedAtFirst && !phases.IsTransitioning && !phases.ui.ModalOpen && ReferenceEquals(phases.interactor.CurrentTarget, scraps[0])) { lookedAtFirst = true; Say(firstLookKeys, thoughtSeconds); }
    }
    // The first piece is already on the floor while the player wakes up; the rest wait for it to be picked up.
    void Refresh()
    {
        bool lying = Today && !phases.EndingActive && (Active || phases.State == BedroomPhase.MorningOpening);
        for (int i = 0; i < scraps.Length; i++) if (scraps[i]) scraps[i].Show(lying && !found[i] && (i == 0 || found[0]), Active);
        if (deskPile) { bool pile = Active && AllFound && !ViewOpen; if (deskPile.activeSelf != pile) deskPile.SetActive(pile); }
    }
    public bool CanPickUp(int index) => Active && !found[index] && (index == 0 || found[0]) && !phases.IsTransitioning && !phases.ui.ModalOpen;
    public void PickUp(int index)
    {
        if (!CanPickUp(index)) return;
        lookedAtFirst = true; found[index] = true; Refresh(); if (view) view.PlayPickUp(); // the same paper sound as in the assembly view
        var keys = new List<string>(); if (!string.IsNullOrEmpty(scraps[index].lineKey)) keys.Add(scraps[index].lineKey); if (AllFound) keys.Add(allFoundKey);
        Say(keys, thoughtSeconds);
    }

    public void OpenView() { if (CanAssemble && !phases.ui.ModalOpen) view.Open(); }
    // Escape at the desk: put the pieces down for now (they stay where they are). Not once the drawing is finished.
    public void CloseView() { if (ViewOpen && !finishing) { view.Close(); phases.CaptureCursor(); } }
    void OnDrawingComplete() { if (!finishing) StartCoroutine(FinishRoutine()); }
    IEnumerator FinishRoutine()
    {
        finishing = true;
        yield return GamePause.WaitRealtime(holdFinishedSeconds);
        Say(doneKeys, doneThoughtSeconds); while (phases.ui.DialogueActive) yield return null;
        if (truthFocus) phases.AimDeskCamera(truthFocus.position); // still behind the drawing: the player looks up at The Truth
        yield return null; view.Close(); phases.CaptureCursor(); Tasks.CompleteObjective(objectiveId); finishing = false;
        yield return null; yield return null; // the key that ended the last thought must not answer The Truth
        phases.ui.OpenTruth();
    }

    void Say(IEnumerable<string> keys, float seconds)
    {
        // Lines cut from the table are skipped.
        var lines = keys.Where(k => GameText.Get(GameText.Morning, k, "").Length > 0).Select(k => { var line = new DialogueLine { speaker = "Thought", text = "" }; line.localizedText.SetReference(GameText.Morning, k); return line; }).ToArray();
        if (lines.Length == 0) return;
        var sequence = ScriptableObject.CreateInstance<DialogueSequence>(); sequence.hideFlags = HideFlags.DontSave; sequence.name = sequence.sequenceId = "torn-drawing";
        sequence.blockMovement = false; sequence.allowLook = true; sequence.advanceWithInteract = true; sequence.autoAdvanceSeconds = seconds; sequence.lines = lines;
        if (!phases.ui.TryShowDialogue(sequence)) Destroy(sequence);
    }

    void ResetPuzzle() { for (int i = 0; i < found.Length; i++) found[i] = false; lookedAtFirst = finishing = false; if (view) view.ResetPieces(); }

    // ---------------- developer mode ----------------
    void DebugGoToMorning()
    {
        if (Active) return;
        StopAllCoroutines(); if (ViewOpen) view.Close(); phases.DebugBeginMorning(day); ResetPuzzle();
    }
    public void DebugGiveAllPieces() { if (!DevMode.Allowed) return; DebugGoToMorning(); lookedAtFirst = true; for (int i = 0; i < found.Length; i++) found[i] = true; Refresh(); }
    public void DebugCompletePuzzle()
    {
        DebugGiveAllPieces(); if (!DevMode.Allowed) return;
        StopAllCoroutines(); finishing = false; if (phases.ui.DialogueActive) phases.ui.CancelDialogue(); if (ViewOpen) { view.Close(); phases.CaptureCursor(); }
        Tasks.CompleteObjective(objectiveId); Refresh();
    }
}
