using UnityEngine;

// One torn piece lying in the room: [E] Pick up.
public sealed class TornPaperScrap : MonoBehaviour, IInteractable
{
    public TornDrawingPuzzle puzzle;
    [Range(0, 5)] public int piece;
    [Tooltip("Morning table: the thought when this piece is picked up. Empty for piece 0 (its thoughts come when it is first seen).")] public string lineKey;
    public Renderer paper; [Tooltip("Trigger the player aims at; larger than the paper.")] public Collider trigger;

    public void Show(bool visible, bool usable) { if (paper.enabled != visible) paper.enabled = visible; bool on = visible && usable; if (trigger.enabled != on) trigger.enabled = on; }
    public string GetPrompt(PlayerInteractor actor) => GameText.UI("prompt.pickUpPiece");
    public bool CanInteract(PlayerInteractor actor) => puzzle.CanPickUp(piece);
    public void Interact(PlayerInteractor actor) => puzzle.PickUp(piece);
}
