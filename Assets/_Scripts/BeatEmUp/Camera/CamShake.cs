using Cinemachine;
using UnityEngine;

/// <summary>
/// Shakes of the camera, as Cinemachine impulses: they add up instead of fighting for the position of the camera, and stay on
/// top of whatever it does. The strength of every kind is in the GameCameraConfig.
/// </summary>
[RequireComponent(typeof(Camera))]
public class CamShake : MonoBehaviour
{
    public const int Channel = 1;
    private const float EventHitIntensity = 0.1f; // the intensity in the animation events that equals a common hit

    private static CamShake _current;

    private readonly CinemachineImpulseDefinition[] _signals = new CinemachineImpulseDefinition[System.Enum.GetValues(typeof(CameraShakeKind)).Length];
    private readonly float[] _last = new float[System.Enum.GetValues(typeof(CameraShakeKind)).Length];
    private CameraFollow _follow;

    /// <summary>Shakes the camera of the fight, if there is one.</summary>
    public static void Play(CameraShakeKind kind, Vector3 position)
    {
        if (_current != null) _current.Shake(kind, position);
    }

    public static void Play(float intensity, Vector3 position)
    {
        if (_current != null) _current.Shake(CameraShakeKind.Hit, position, intensity / EventHitIntensity);
    }

    /// <summary>The numbers of the camera of the fight, or null.</summary>
    public static GameCameraConfig.ShakeSettings Settings => _current != null ? _current._follow.Config.shake : null;

    private void Awake()
    {
        _follow = GetComponentInParent<CameraFollow>();
        for (int i = 0; i < _last.Length; i++) _last[i] = float.NegativeInfinity;
    }

    private void OnEnable()
    {
        _current = this;
        CinemachineImpulseManager.Instance.Clear();
        CinemachineImpulseManager.Instance.IgnoreTimeScale = true; // slow motion does not stretch a shake
    }

    private void OnDisable()
    {
        if (_current == this) _current = null;
    }

    public void Shake(CameraShakeKind kind, Vector3 position, float scale = 1f)
    {
        GameCameraConfig.ShakeSettings settings = _follow.Config.shake;
        GameCameraConfig.Shake shake = settings.Get(kind);
        int index = (int)kind;
        if (!shake.enabled || Time.unscaledTime - _last[index] < settings.minInterval) return;

        float distance = Mathf.Abs(position.x - transform.position.x);
        float felt = 1f - Mathf.InverseLerp(settings.fullDistance, Mathf.Max(settings.maxDistance, settings.fullDistance + 0.01f), distance);
        float amplitude = shake.amplitude * settings.strength * scale * felt;
        if (amplitude <= 0f || shake.direction == Vector2.zero) return;
        _last[index] = Time.unscaledTime;

        CinemachineImpulseDefinition signal = _signals[index] ?? (_signals[index] = new CinemachineImpulseDefinition());
        signal.m_ImpulseChannel = Channel;
        signal.m_ImpulseType = CinemachineImpulseDefinition.ImpulseTypes.Uniform;
        signal.m_ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Custom;
        signal.m_CustomImpulseShape = settings.curve;
        signal.m_ImpulseDuration = shake.duration;

        Vector2 direction = shake.direction.normalized;
        if (Random.value < 0.5f) direction.x = -direction.x;
        signal.CreateEvent(position, direction * amplitude);
    }
}
