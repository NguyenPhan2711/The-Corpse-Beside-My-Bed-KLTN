using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

// What a prompt is: an action the player can use (an instruction, shown only with Hints), the character's own thought
// (always shown) or the reason an action is blocked (developer mode only).
public enum PromptKind { None, Action, Thought, Reason }

[DefaultExecutionOrder(-50)]
public sealed class PlayerInteractor : MonoBehaviour
{
    public Camera view;
    public BedroomPhaseController phases;
    public InputActionAsset inputActions;
    [Min(.1f)] public float interactionDistance = 2f;
    public LayerMask raycastMask = ~0;
    public bool logInteractions;
    InputActionAsset runtime;
    InputAction interact, look, cancel, click;
    public IInteractable CurrentTarget { get; private set; }
    public string CurrentPrompt { get; private set; } = "";
    public PromptKind CurrentPromptKind { get; private set; }
    public Collider CurrentCollider { get; private set; }
    public float TargetDistance { get; private set; }
    public string ResolvedTargetName { get; private set; } = "None";
    public string BlockedReason { get; private set; } = "";
    public int ExecutedInteractions { get; private set; }
    public int ReceivedPresses { get; private set; }
    public bool InteractionInputEnabled => interact != null && interact.enabled;
    public Vector2 Look => look == null ? Vector2.zero : look.ReadValue<Vector2>();
    public bool CancelPressed => cancel != null && cancel.WasPressedThisFrame();
    public bool ClickPressed => click != null && click.WasPressedThisFrame();
    string feedback; PromptKind feedbackKind, blockedKind;
    float feedbackUntil;
    int lastPressFrame = -1;
    void Awake()
    {
        runtime = Instantiate(inputActions); runtime.bindingMask = InputBinding.MaskByGroup("Keyboard&Mouse");
        interact = runtime.FindAction("Player/Interact", true);
        // Keep the imported action asset intact.
        // WasPressedThisFrame reacts to button-down independently of the existing Hold interaction.
        look = runtime.FindAction("Player/Look", true);
        cancel = runtime.FindAction("UI/Cancel", true); click = runtime.FindAction("UI/Click", true);
    }
    void OnEnable() { if (runtime != null) runtime.Enable(); }
    void OnDisable() { if (runtime != null) runtime.Disable(); }
    void OnDestroy() { if (runtime != null) Destroy(runtime); }
    void Update()
    {if(GamePause.IsPaused)return;
        RefreshTarget();
        var dialogue = phases.ui.CurrentDialogue;
        if (interact != null && interact.WasPressedThisFrame() && lastPressFrame != Time.frameCount && phases.ui.DialogueActive && dialogue && dialogue.advanceWithInteract)
        { lastPressFrame = Time.frameCount; ReceivedPresses++; phases.ui.AdvanceDialogue(); }
        if (interact != null && interact.WasPressedThisFrame() && lastPressFrame != Time.frameCount)
        {
            lastPressFrame = Time.frameCount; ReceivedPresses++;
            var target = CurrentTarget;
            bool allowed = target != null && !phases.IsTransitioning && !phases.ui.ModalOpen && !phases.ui.GameplayInputSuppressed && target.CanInteract(this);
            string reason = allowed ? "" : BlockedReason.Length > 0 ? BlockedReason : "No usable interaction target.";
            if (logInteractions && (Application.isEditor || Debug.isDebugBuild))
                Debug.Log("[Interaction] E pressed=True | State=" + phases.PlayerState + " | Phase=" + phases.State + " | Collider=" + (CurrentCollider ? CurrentCollider.name : "None") + " | Target=" + ResolvedTargetName + " | Distance=" + TargetDistance.ToString("F2") + " | Allowed=" + allowed + " | Reason=" + reason);
            if (allowed) { ExecutedInteractions++; target.Interact(this); }
            else if (phases.State != BedroomPhase.MorningOpening) { feedback = reason; feedbackKind = blockedKind; feedbackUntil = GamePause.UnscaledTime + 1.2f; }
            RefreshTarget(); // The same press never resolves or executes a second target.
        }
        if (CurrentTarget == null && GamePause.UnscaledTime < feedbackUntil) { CurrentPrompt = feedback; CurrentPromptKind = feedbackKind; }
    }
    string UnavailableReason(IInteractable target)
    {
        if (target is WindowCloseInteractable window) return window.panel.CloseBlockedReason;
        if (target is WindowNightExcursion excursion) return excursion.LeaveBlockedReason;
        if (target is BedroomInteractable bed && bed.action == BedroomInteractable.Action.GoToBed && phases.State == BedroomPhase.NightGameplay) return phases.nightExcursion.ReturnBlockedReason;
        return target.GetPrompt(this);
    }
    void Resolve(IInteractable target)
    {
        CurrentTarget = target; ResolvedTargetName = target is Component component ? component.name + " (" + component.GetType().Name + ")" : target.GetType().Name;
        bool allowed = target.CanInteract(this);
        BlockedReason = allowed ? "" : UnavailableReason(target);
        CurrentPrompt = allowed ? target.GetPrompt(this) : BlockedReason;
        blockedKind = allowed ? PromptKind.None : target is BedroomInteractable bed && bed.ShowsThought ? PromptKind.Thought : PromptKind.Reason;
        CurrentPromptKind = allowed ? PromptKind.Action : blockedKind;
    }
    public void RefreshTarget()
    {
        CurrentTarget = null; CurrentCollider = null; CurrentPrompt = BlockedReason = ""; CurrentPromptKind = PromptKind.None; blockedKind = PromptKind.Reason; TargetDistance = 0; ResolvedTargetName = "None";
        if (phases == null) return;
        if (phases.IsTransitioning) { BlockedReason = "Player transition in progress."; return; }
        if (phases.ui.ModalOpen || phases.ui.GameplayInputSuppressed) { BlockedReason = "Close the current dialogue first."; return; }
        if (phases.State == BedroomPhase.MorningOpening)
        {
            if (phases.EndingActive) { if (phases.ending && phases.ending.CanInteract(this)) Resolve(phases.ending); }
            else if (phases.opening != null && phases.opening.CanInteract(this)) Resolve(phases.opening);
            return;
        }
        bool night = phases.State == BedroomPhase.NightGameplay;
        if (night && phases.PlayerState == NightPlayerState.InBed)
        {
            if (phases.nightExcursion != null && phases.nightExcursion.panel.IsWindowOpen) Resolve(phases.nightExcursion);
            else BlockedReason = "No bed interaction is available; the window is closed.";
            return;
        }
        if (!night && phases.State != BedroomPhase.MorningExploration && phases.State != BedroomPhase.MorningDesk) { BlockedReason = "Gameplay interaction is unavailable."; return; }
        var hits = Physics.RaycastAll(view.transform.position, view.transform.forward, interactionDistance + 2f, raycastMask, QueryTriggerInteraction.Collide)
            .Where(h => !h.transform.IsChildOf(transform)).OrderBy(h => h.distance)
            .ThenBy(h => h.collider.isTrigger ? 0 : 1);
        IInteractable deferred = null; RaycastHit deferredHit = default; // T19: a sit-down trigger yields to a pick-up behind it.
        foreach (var hit in hits)
        {
            var target = hit.collider.GetComponentsInParent<MonoBehaviour>().OfType<IInteractable>().FirstOrDefault();
            bool usable = target != null && (!night || target is WindowCloseInteractable || (target is BedroomInteractable bed && bed.action == BedroomInteractable.Action.GoToBed));
            if (usable && target is BedroomInteractable zone && !zone.Accepts(hit.collider, hit.point, view.transform.position)) usable = false;
            if (usable && !string.IsNullOrEmpty(target.GetPrompt(this)))
            {
                if (hit.collider.isTrigger && target is BedroomInteractable low && low.LowPriority && hit.distance <= interactionDistance)
                {
                    if (deferred == null) { deferred = target; deferredHit = hit; }
                    continue;
                }
                CurrentCollider = hit.collider; TargetDistance = hit.distance;
                if (hit.distance > interactionDistance) { if (deferred != null) break; ResolvedTargetName = ((Component)target).name + " (" + target.GetType().Name + ")"; BlockedReason = "Player too far away."; return; }
                Resolve(target); return;
            }
            if (!hit.collider.isTrigger)
            {
                if (deferred != null) break;
                CurrentCollider = hit.collider; TargetDistance = hit.distance; BlockedReason = "Interaction target obstructed by " + hit.collider.name + "."; return;
            }
        }
        if (deferred != null) { CurrentCollider = deferredHit.collider; TargetDistance = deferredHit.distance; Resolve(deferred); return; }
        BlockedReason = "No interaction target in view.";
    }
}






