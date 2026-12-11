using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class MainMenuController : MonoBehaviour
{
    public Button playButton, settingsButton, quitButton;
    public SettingsPanel settings;
    [Tooltip("Optional: the Credits button and its page.")] public Button creditsButton; public CreditsPanel credits;
    [Tooltip("Optional (demo): the Chapters button and its list.")] public Button chaptersButton; public ChaptersPanel chapters;
    public Image fade;
    [Tooltip("Scene name as listed in Build Settings.")] public string gameScene = "BedroomPrototype_PlayerFigure";
    [Min(0)] public float fadeSeconds = .6f;
    bool loading;
    void Awake()
    {
        playButton.onClick.AddListener(Play); settingsButton.onClick.AddListener(OpenSettings); quitButton.onClick.AddListener(Quit);
        if (creditsButton) creditsButton.onClick.AddListener(OpenCredits);
        if (chaptersButton && chapters) { chaptersButton.onClick.AddListener(OpenChapters); chapters.Chosen += PlayChapter; }
        SetFade(0);
    }
    void OnEnable() { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
    void Start() { Select(playButton); }
    void Update()
    {
        // Clicking empty space clears the selection; restore it so keyboard navigation always has a starting point.
        if (!loading && EventSystem.current && !EventSystem.current.currentSelectedGameObject) Select(settings.IsOpen ? settings.firstSelected : credits && credits.IsOpen ? credits.backButton : chapters && chapters.IsOpen ? chapters.FirstSelected : playButton);
    }
    public static void Select(Selectable target)
    {
        if (!target || !EventSystem.current) return;
        MenuSelectable.QuietSelect = true; try { EventSystem.current.SetSelectedGameObject(target.gameObject); } finally { MenuSelectable.QuietSelect = false; }
    }
    void OpenSettings() { if (!loading) settings.Open(() => Select(settingsButton)); }
    void OpenCredits() { if (!loading && credits) credits.Open(() => Select(creditsButton)); }
    void OpenChapters() { if (!loading && chapters) chapters.Open(() => Select(chaptersButton)); }
    void Play() { if (!loading) { ChapterSelect.Request(1, false); StartCoroutine(LoadGame()); } }
    // Chapters: the game scene starts at that morning or night (ChapterSelect, read by BedroomPhaseController).
    public void PlayChapter(int day, bool night) { if (loading) return; ChapterSelect.Request(day, night); StartCoroutine(LoadGame()); }
    IEnumerator LoadGame()
    {
        loading = true; playButton.interactable = settingsButton.interactable = quitButton.interactable = false; if (creditsButton) creditsButton.interactable = false; if (chaptersButton) chaptersButton.interactable = false;
        for (float t = 0; t < fadeSeconds; t += Time.unscaledDeltaTime) { SetFade(t / fadeSeconds); yield return null; }
        SetFade(1); SceneManager.LoadScene(gameScene);
    }
    void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
    void SetFade(float alpha) { var c = fade.color; c.a = Mathf.Clamp01(alpha); fade.color = c; fade.raycastTarget = alpha > .01f; }
}
