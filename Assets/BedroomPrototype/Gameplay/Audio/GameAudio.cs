using UnityEngine;
using UnityEngine.Audio;

// The game's mixer groups and menu sounds (one asset: Resources/GameAudio). Sources made in code call Route() so they
// land in the right group; menus call Ui(). Everything is optional: without the asset, sounds play unrouted or not at all.
[CreateAssetMenu(menuName = "Bedroom Prototype/Game Audio")]
public sealed class GameAudio : ScriptableObject
{
    public enum Channel { Ambience, Sfx, Ui }
    public enum UiCue { Hover, Click, Back, Toggle, PauseOpen, PauseClose }

    public AudioMixer mixer;
    public AudioMixerGroup ambience, sfx, ui;
    [Header("Menus")] public AudioClip hover; public AudioClip click, back, toggle, pauseOpen, pauseClose;
    [Range(0, 1)] public float uiVolume = .5f, hoverVolume = .3f;

    static GameAudio settings; static bool loaded; static AudioSource uiSource;
    public static GameAudio Settings { get { if (!loaded) { settings = Resources.Load<GameAudio>("GameAudio"); loaded = true; } return settings; } }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { settings = null; loaded = false; uiSource = null; }

    public static AudioMixerGroup Group(Channel channel) { var s = Settings; return !s ? null : channel == Channel.Ambience ? s.ambience : channel == Channel.Ui ? s.ui : s.sfx; }
    public static AudioSource Route(AudioSource source, Channel channel) { if (source) source.outputAudioMixerGroup = Group(channel); return source; }
    // A 2D source for one-shots, added to `owner` and routed.
    public static AudioSource NewSource(GameObject owner, Channel channel = Channel.Sfx, bool loop = false)
    {
        var s = owner.AddComponent<AudioSource>(); s.playOnAwake = false; s.spatialBlend = 0; s.loop = loop; return Route(s, channel);
    }

    // Menu sounds. They ignore the pause (AudioListener.pause) so the pause menu itself can click.
    public static void Ui(UiCue cue)
    {
        var s = Settings; if (!s || !Application.isPlaying) return;
        var clip = cue switch { UiCue.Hover => s.hover, UiCue.Click => s.click, UiCue.Back => s.back, UiCue.Toggle => s.toggle, UiCue.PauseOpen => s.pauseOpen, _ => s.pauseClose };
        if (!clip) return;
        if (!uiSource)
        {
            var go = new GameObject("UI sounds") { hideFlags = HideFlags.HideInHierarchy }; DontDestroyOnLoad(go);
            uiSource = NewSource(go, Channel.Ui); uiSource.ignoreListenerPause = true;
        }
        uiSource.PlayOneShot(clip, cue == UiCue.Hover ? s.hoverVolume : s.uiVolume);
    }
}
