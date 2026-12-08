using UnityEngine;

// The pile of pieces on the desk: [E] Put the pieces together, while sitting at the desk with all six.
public sealed class TornDrawingDesk : MonoBehaviour, IInteractable
{
    public TornDrawingPuzzle puzzle;
    public string GetPrompt(PlayerInteractor actor) => puzzle.CanAssemble ? GameText.UI("prompt.assemble") : "";
    public bool CanInteract(PlayerInteractor actor) => puzzle.CanAssemble && !puzzle.phases.IsTransitioning && !puzzle.phases.ui.ModalOpen;
    public void Interact(PlayerInteractor actor) { if (CanInteract(actor)) puzzle.OpenView(); }
}
