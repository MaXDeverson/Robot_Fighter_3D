using UnityEngine;

/// <summary>
/// Slow motion of the fight. The only one that slows the game down, so the effects do not cut each other short, and it leaves
/// a paused game (time scale 0) paused: the effect waits and goes on afterwards.
/// </summary>
public class CamSlowMotionDelay : MonoBehaviour
{
    private float _scale, _hold, _recover, _time, _normal = 1f;
    private bool _active;
    private CameraFollow _follow;

    private void Awake()
    {
        _follow = GetComponentInParent<CameraFollow>();
        GameSettings settings = Resources.Load("GameSettings", typeof(GameSettings)) as GameSettings;
        if (settings != null) _normal = settings.timeScale;
    }

    private void OnDisable()
    {
        if (_active && Time.timeScale > 0f) Time.timeScale = _normal;
        _active = false;
    }

    /// <summary>The short freeze of a heavy hit.</summary>
    public void PlayHeavyHit() => StartSlowMotionDelay(_follow.Config.slowMotion.heavyHitTime);

    public void StartSlowMotionDelay(float duration)
    {
        GameCameraConfig.SlowMotionSettings settings = _follow.Config.slowMotion;
        Play(settings.timeScale, duration, settings.recoverTime);
    }

    /// <param name="scale">Speed of the game while it lasts.</param>
    /// <param name="hold">Real seconds at that speed.</param>
    /// <param name="recover">Real seconds of the smooth return to the normal speed.</param>
    public void Play(float scale, float hold, float recover)
    {
        _scale = scale;
        _hold = hold;
        _recover = recover;
        _time = 0f;
        _active = true;
        if (Time.timeScale > 0f) Time.timeScale = scale;
    }

    private void Update()
    {
        if (!_active || Time.timeScale <= 0f) return;

        _time += Time.unscaledDeltaTime;
        float back = _recover > 0f ? Mathf.Clamp01((_time - _hold) / _recover) : _time >= _hold ? 1f : 0f;
        Time.timeScale = Mathf.Lerp(_scale, _normal, Mathf.SmoothStep(0f, 1f, back));
        if (back >= 1f) _active = false;
    }
}
