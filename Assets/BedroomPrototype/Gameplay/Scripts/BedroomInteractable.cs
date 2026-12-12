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
    [Tooltip("Only these colliders count for this interaction (empty: every collider under it). The desk seat uses the chair seat and the desk's front edge.")]
    public Collider[] onlyColliders = new Collider[0];
    [Tooltip("Furthest the player may stand from the aimed point, measured flat on the floor (0 = the interactor's usual reach).")]
    [Min(0)] public float maxDistance;
    // The crosshair ray hit collider at point: does it count, and is the player close enough?
    public bool Accepts(Collider collider, Vector3 point, Vector3 eye)
    {
        if (onlyColliders != null && onlyColliders.Length > 0 && System.Array.IndexOf(onlyColliders, collider) < 0) return false;
        if (maxDistance > 0) { var flat = point - eye; flat.y = 0; if (flat.magnitude > maxDistance) return false; }
        return true;
    }
    // Sitting is the lowest priority: anything else under the crosshair (a scrap, the ruler, the drawing) wins.
    public bool LowPriority => action == Action.SitAtDesk;
    // The laptop is only for the days with messages (Day 1); nobody writes after that.
    bool LaptopToday => System.Array.Exists(phases.tasks.Definition.objectives, o => o.id == phases.tasks.Definition.laptopObjectiveId);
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
        if (action == Action.Laptop) return phases.State == BedroomPhase.MorningDesk && LaptopToday ? GameText.UI("prompt.laptop") : "";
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
        if (action == Action.Laptop) return phases.State == BedroomPhase.MorningDesk && LaptopToday;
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


