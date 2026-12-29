using UnityEngine;

/// <summary>
/// Turns the body of a fighter a little towards the camera, so that the face and the chest are seen, while the unit itself keeps
/// looking along the street. Sits next to the Animator; the camera of the game always looks along -Z.
/// </summary>
[DefaultExecutionOrder(-20)]
public sealed class OpenStance : MonoBehaviour
{
    [SerializeField, Range(0f, 45f)] private float _angle = 24f;
    [Tooltip("Degrees per second when the fighter turns round."), SerializeField] private float _speed = 420f;

    private Quaternion _rest; private Transform _unit; private float _yaw;

    private void Awake() { _rest = transform.localRotation; _unit = transform.parent; }

    private void OnEnable() => _yaw = Wanted();

    private float Wanted()
    {
        if (_unit == null) return 0f;
        Vector3 ahead = _unit.rotation * _rest * Vector3.forward;
        return Vector3.Cross(ahead, Vector3.forward).y > 0f ? _angle : -_angle;
    }

    private void LateUpdate()
    {
        if (_unit == null) return;
        _yaw = Mathf.MoveTowards(_yaw, Wanted(), _speed * Time.deltaTime);
        transform.localRotation = _rest * Quaternion.Euler(0f, _yaw, 0f);
    }
}
