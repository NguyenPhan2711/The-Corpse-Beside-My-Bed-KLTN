using UnityEngine;

// Plays a monster's authored clips by name (one Animator state per clip, see MonsterModelSetup). Clips are pose-to-pose
// with 2-3 frame snaps, so the blend between them is very short. A clip can be stretched to fit a state's duration.
// Clips that don't loop hold their last frame. If the model is hidden (inactive) when a clip is asked for, the clip
// starts when it is shown again, at the time it would have reached.
public sealed class MonsterAnimation : MonoBehaviour
{
    public Animator animator;
    [Min(0)] public float crossFadeSeconds = .06f;
    public string Current { get; private set; } = "";
    public float Speed { get; private set; } = 1;
    float startedAt; bool pending;

    void Reset() { animator = GetComponentInChildren<Animator>(); }
    void Awake() { if (!animator) animator = GetComponentInChildren<Animator>(true); if (animator) animator.cullingMode = AnimatorCullingMode.AlwaysAnimate; }

    AnimationClip Clip(string name)
    {
        if (animator && animator.runtimeAnimatorController) foreach (var c in animator.runtimeAnimatorController.animationClips) if (c && c.name == name) return c;
        return null;
    }
    public float Length(string clip) { var c = Clip(clip); return c ? c.length : 0; }

    // duration > 0 stretches the clip to last that long; 0 plays it at its own speed. The same clip again only updates the speed.
    // cut: no cross-fade (when the model was moved, the old pose would flash at the new place).
    public void Play(string clip, float duration = 0, bool restart = false, bool cut = false)
    {
        float length = Length(clip); Speed = duration > 0 && length > 0 ? length / duration : 1;
        if (!restart && clip == Current) { if (animator) animator.speed = Speed; return; }
        Current = clip; startedAt = Time.time;
        if (!animator || !animator.isActiveAndEnabled || !animator.gameObject.activeInHierarchy) { pending = true; return; }
        pending = false; animator.speed = Speed;
        if (cut) { animator.Play(clip, 0, 0); animator.Update(0); } else animator.CrossFadeInFixedTime(clip, crossFadeSeconds, 0, 0);
    }

    // Shows one frame of a clip and holds it (normalized 0..1).
    public void Pose(string clip, float normalized = 0)
    {
        Current = clip; Speed = 0; pending = false;
        if (!animator || !animator.isActiveAndEnabled) return;
        animator.speed = 0; animator.Play(clip, 0, normalized); animator.Update(0);
    }

    public void Stop() { Current = ""; pending = false; }

    void OnEnable() { if (pending || Current.Length > 0) Resume(); }
    void LateUpdate() { if (pending && animator && animator.isActiveAndEnabled) Resume(); }
    void Resume()
    {
        if (!animator || !animator.isActiveAndEnabled || Current.Length == 0) return;
        pending = false; var clip = Clip(Current); float length = clip ? clip.length : 0;
        float t = length > 0 && Speed > 0 ? (Time.time - startedAt) * Speed / length : 0;
        animator.speed = Speed; animator.Play(Current, 0, clip && clip.isLooping ? t % 1 : Mathf.Min(t, 1));
    }
}
