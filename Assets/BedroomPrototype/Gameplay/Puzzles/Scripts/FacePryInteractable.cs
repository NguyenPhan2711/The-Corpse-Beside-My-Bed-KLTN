using UnityEngine;

// The ruler on the desk ([E] Take the ruler) and the bed next to the corpse ([E] Sit on the bed) for the Day 3 activity.
public sealed class FacePryInteractable : MonoBehaviour, IInteractable
{
    public enum Kind { Ruler, Bed }
    public FacePryActivity activity; public Kind kind;
    public string GetPrompt(PlayerInteractor actor) => kind == Kind.Ruler ? (activity.CanTakeRuler ? GameText.UI("prompt.takeRuler") : "") : activity.CanSit ? GameText.UI("prompt.sitBed") : "";
    public bool CanInteract(PlayerInteractor actor) => kind == Kind.Ruler ? activity.CanTakeRuler : activity.CanSit;
    public void Interact(PlayerInteractor actor) { if (!CanInteract(actor)) return; if (kind == Kind.Ruler) activity.TakeRuler(); else activity.Sit(); }
}
