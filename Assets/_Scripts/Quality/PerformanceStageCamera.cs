using UnityEngine;

/// <summary>
/// Drives the camera of the adaptive performance test scene along the whole level and back, the fighters staying in front
/// of it, so everything the level has is drawn (and its shaders compiled) before the fights, and the calibration measures
/// more than one still view.
/// </summary>
public sealed class PerformanceStageCamera : MonoBehaviour
{
    [Tooltip("Moves along X together with the camera.")]
    [SerializeField] private Transform _fighters;

    [SerializeField] private float _fromX = 10f;
    [SerializeField] private float _toX = -20f;

    [Tooltip("From one end of the level to the other, s. Keep it within the Warmup Seconds of the " +
             "AdaptivePerformanceConfig: the calibration ignores those frames, so the hitches of shaders compiling on " +
             "first sight are not measured.")]
    [SerializeField, Min(0.5f)] private float _passSeconds = 2.4f;

    [Tooltip("The longest frame counted, s: a hitch does not skip a part of the level.")]
    [SerializeField, Min(0.001f)] private float _maxFrameSeconds = 1f / 30f;

    private float _time;
    private float _fightersOffset;

    private void Awake()
    {
        _fightersOffset = _fighters != null ? _fighters.position.x - _fromX : 0f;
    }

    private void Update()
    {
        _time += Mathf.Min(Time.unscaledDeltaTime, _maxFrameSeconds);
        float x = Mathf.Lerp(_fromX, _toX, Mathf.PingPong(_time / _passSeconds, 1f));

        transform.position = WithX(transform.position, x);
        if (_fighters != null)
            _fighters.position = WithX(_fighters.position, x + _fightersOffset);
    }

    private static Vector3 WithX(Vector3 position, float x) => new Vector3(x, position.y, position.z);
}
