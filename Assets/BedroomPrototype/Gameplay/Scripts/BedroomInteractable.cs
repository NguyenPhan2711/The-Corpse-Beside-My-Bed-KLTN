using UnityEngine;

public interface IInteractable
{
    string GetPrompt(PlayerInteractor actor);
    bool CanInteract(PlayerInteractor actor);
    void Interact(PlayerInteractor actor);
}

public sealed class BedroomInteractable : MonoBehaviour, IInteractable
{
    public enum Action { SitAtDesk, Laptop, TalkToTruth, GoToBed }
    public Action action;
    public BedroomPhaseController phases;
    // The bed's "not sleepy yet" / "switch the light off first" lines are the character's thoughts, not instructions.
    public bool ShowsThought => !phases.EndingActive && action == Action.GoToBed && phases.State == BedroomPhase.MorningExploration && !phases.CanStartNight;
    // Before the Day 2 drawing is whole The Truth just sits there (on Day 1 the player thinks of the messages first).
    bool TruthAnswers => phases.tasks.TruthUnlocked || System.Array.Exists(phases.tasks.Definition.objectives, o => o.id == phases.tasks.Definition.laptopObjectiveId);
    // In the ending the desk, laptop and bed are just furniture; The Truth can be talked to once, standing.
    bool EndingTalk => action == Action.TalkToTruth && phases.ending && phases.ending.WaitingForTruth;
    public string GetPrompt(PlayerInteractor actor)
    {
        if (phases.EndingActive) return EndingTalk ? GameText.UI("prompt.truth") : "";
        if (action == Action.SitAtDesk) return phases.State == BedroomPhase.MorningExploration ? GameText.UI("prompt.sitDesk") : "";
        if (action == Action.Laptop) return phases.State == BedroomPhase.MorningDesk ? GameText.UI("prompt.laptop") : "";
        if (action == Action.TalkToTruth) return phases.State == BedroomPhase.MorningDesk && TruthAnswers ? GameText.UI("prompt.truth") : "";
        if (action == Action.GoToBed && phases.State == BedroomPhase.NightGameplay && phases.NightStanding) return phases.nightExcursion.ReturnBlockedReason.Length == 0 ? GameText.UI("prompt.returnBed") : phases.nightExcursion.ReturnBlockedReason;
        if (phases.State != BedroomPhase.MorningExploration) return "";
        if (!phases.tasks.BedUnlocked) return GameText.UI("prompt.notSleepy");
        return phases.CanStartNight ? GameText.UI("prompt.goBed") : GameText.UI("prompt.lightFirst");
    }
    public bool CanInteract(PlayerInteractor actor)
    {
        if (phases.IsTransitioning || phases.ui.ModalOpen) return false;
        if (phases.EndingActive) return EndingTalk;
        if (action == Action.SitAtDesk) return phases.State == BedroomPhase.MorningExploration;
        if (action == Action.GoToBed) return (phases.State == BedroomPhase.MorningExploration && phases.CanStartNight) || (phases.State == BedroomPhase.NightGameplay && phases.NightStanding && phases.nightExcursion.ReturnBlockedReason.Length == 0);
        return phases.State == BedroomPhase.MorningDesk;
    }
    public void Interact(PlayerInteractor actor)
    {
        if (!CanInteract(actor)) return;
        if (phases.EndingActive) { phases.ending.TalkToTruth(); return; }
        switch (action)
        {
            case Action.SitAtDesk: phases.SitAtDesk(); break;
            case Action.Laptop: phases.ui.OpenLaptop(); break;
            case Action.TalkToTruth: phases.ui.OpenTruth(); break;
            case Action.GoToBed: if (phases.State == BedroomPhase.NightGameplay) phases.nightExcursion.TryReturnToBed(); else phases.GoToBed(); break;
        }
    }
}


