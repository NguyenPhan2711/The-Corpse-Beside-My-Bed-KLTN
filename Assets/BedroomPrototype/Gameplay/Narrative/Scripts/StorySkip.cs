using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Hold [Tab] to skip: the Day 1 opening, any dialogue (thoughts, The Truth, night introductions, ending talks) and the
// Day 1 laptop chat. A small, quiet pixel prompt sits in the bottom-right corner while something can be skipped (always,
// whatever the Hints setting: players must learn about Tab); it fades in, and its bar fills over holdSeconds. Releasing
// early resets it, so a tap never skips. After Try again the night introduction is a dialogue, so it is covered too. With Settings > Story scenes: Skip, the same skips
// happen on their own. Escape still pauses (nothing here runs while paused). F7 (developer mode) skips at once (in a night introduction F7 skips the whole night instead).
public sealed class StorySkip : MonoBehaviour
{
    public enum Target { None, Opening, Dialogue, Laptop }
    public BedroomPhaseController phases;
    [Tooltip("Tiny5 pixel font. Empty: the dialogue box's font.")] public TMP_FontAsset font;
    [Min(.05f)] public float holdSeconds = .8f;
    [Range(0, 1)] public float promptOpacity = .7f; [Min(0)] public float fadeInSeconds = .5f;
    public InputAction hold = new InputAction("Hold to skip", InputActionType.Button, "<Keyboard>/tab");

    public float Progress { get; private set; }
    // The words and bar are on screen (not fully faded out).
    public bool PromptVisible => canvas && canvas.gameObject.activeSelf && group && group.alpha > .01f && label && label.gameObject.activeSelf;
    public float PromptAlpha => canvas && canvas.gameObject.activeSelf && group ? group.alpha : 0;
    public Target Current
    {
        get
        {
            if (!phases || GamePause.IsPaused) return Target.None;
            if (phases.opening && phases.opening.Skippable) return Target.Opening;
            if (phases.ui.DialogueActive) return Target.Dialogue;
            if (phases.ui.LaptopOpen && !phases.tasks.AllChatsFinished) return Target.Laptop;
            return Target.None;
        }
    }

    Canvas canvas; CanvasGroup group; TextMeshProUGUI label; RectTransform bar; Image fill; float shownFor;

    void OnEnable() { hold.Enable(); }
    void OnDisable() { hold.Disable(); Progress = 0; Show(false); }
    public Transform Prompt => canvas ? canvas.transform.Find("Skip prompt") : null;
    void OnDestroy() { hold.Dispose(); }
    void Start() { BuildPrompt(); Show(false); }

    void Update()
    {
        var target = Current;
        if (target == Target.None) { Progress = 0; shownFor = 0; Show(false); return; }
        if (DevMode.Enabled && phases.State != BedroomPhase.NightIntroduction && Keyboard.current != null && Keyboard.current.f7Key.wasPressedThisFrame) { Skip(target); return; } // night intro: F7 is Skip night (NarrativeDebugHUD)
        if (GameSettings.SkipStoryScenes) { Skip(target); return; }
        Progress = hold.IsPressed() ? Progress + GamePause.UnscaledDeltaTime / holdSeconds : 0;
        if (Progress >= 1) { Skip(target); return; }
        shownFor += GamePause.UnscaledDeltaTime; Show(true);
    }

    // Skips what is running now. Returns false when nothing can be skipped.
    public bool SkipNow() => Skip(Current);
    bool Skip(Target target)
    {
        Progress = 0; shownFor = 0; Show(false);
        switch (target)
        {
            case Target.Opening: return phases.opening.SkipOpening();
            case Target.Dialogue: return phases.ui.SkipDialogue();
            case Target.Laptop:
                phases.tasks.FinishChatsWithFirstReply(); // story values as if the first replies were picked
                phases.ui.CloseModal(); return true;     // closes the laptop and takes the mouse back
            default: return false;
        }
    }

    void Show(bool on)
    {
        if (!canvas) return;
        if (canvas.gameObject.activeSelf != on) canvas.gameObject.SetActive(on);
        if (!on) return;
        // Fades in as the scene starts; while Tab is held it is fully there at once.
        group.alpha = promptOpacity * (Progress > 0 || fadeInSeconds <= 0 ? 1 : Mathf.Clamp01(shownFor / fadeInSeconds));
        label.text = GameText.UI("skip.hold");
        fill.rectTransform.sizeDelta = new Vector2(Mathf.Round((bar.sizeDelta.x - 2) * Mathf.Clamp01(Progress)), bar.sizeDelta.y - 2);
    }

    void BuildPrompt()
    {
        if (canvas) return;
        var f = font ? font : phases && phases.ui && phases.ui.dialogueText ? phases.ui.dialogueText.font : null;
        canvas = PixelUi.CreateCanvas(phases.transform, "Skip prompt canvas", 150); // its own root canvas (not inside the HUD one), above the eyelids, fades and the dialogue box
        var corner = PixelUi.Place(canvas.transform, "Skip prompt", new Vector2(1, 0), new Vector2(-8, 8), new Vector2(80, 18)); // right of the dialogue box (which ends 96 from the edge)
        group = corner.gameObject.AddComponent<CanvasGroup>(); group.blocksRaycasts = false; group.interactable = false; group.alpha = 0;
        label = PixelUi.Text(PixelUi.Place(corner, "Label", new Vector2(1, 1), Vector2.zero, new Vector2(80, 12)), f, PixelUi.Tag, PixelUi.Dim, TextAlignmentOptions.BottomRight);
        bar = PixelUi.Place(corner, "Bar", new Vector2(1, 0), Vector2.zero, new Vector2(64, 4), Color.black);
        fill = PixelUi.Place(bar, "Fill", new Vector2(0, .5f), new Vector2(1, 0), new Vector2(0, 2), PixelUi.TextColor).GetComponent<Image>();
    }
}
