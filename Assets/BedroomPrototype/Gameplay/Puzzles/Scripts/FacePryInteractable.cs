using UnityEngine;

// The ruler on the desk ([E] Take the ruler) and the corpse itself ([E] Lean over him: stand at the head of the bed) for the Day 3 activity.
// Kind.Bed is the corpse spot (the name is kept for the saved scene).
public sealed class FacePryInteractable : MonoBehaviour, IInteractable
{
    public enum Kind { Ruler, Bed }
    public FacePryActivity activity; public Kind kind;
    public string GetPrompt(PlayerInteractor actor) => kind == Kind.Ruler ? (activity.CanTakeRuler ? GameText.UI("prompt.takeRuler") : "") : activity.CanSit ? GameText.UI("prompt.leanOver") : "";
    public bool CanInteract(PlayerInteractor actor) => kind == Kind.Ruler ? activity.CanTakeRuler : activity.CanSit;
    public void Interact(PlayerInteractor actor) { if (!CanInteract(actor)) return; if (kind == Kind.Ruler) activity.TakeRuler(); else activity.Sit(); }
}
