using UnityEngine;

/// <summary>
/// Lets a far backdrop layer follow the camera: 1 = stays glued to the camera (infinitely far), 0 = stands still in the world.
/// </summary>
[DefaultExecutionOrder(200)] // after the CinemachineBrain (100), or the layer trails the camera by a frame
public class BackdropParallax : MonoBehaviour
{
    [SerializeField, Range(0f, 1f)] private float _followX = 0.9f;
    [SerializeField, Range(0f, 1f)] private float _followY = 0.7f;
    [Tooltip("Camera height at which the layer sits exactly where it was authored.")]
    [SerializeField] private float _cameraRestHeight = 2.5f;

    private Transform _camera;
    private Vector3 _start;

    public void Setup(float followX, float followY, float cameraRestHeight)
    {
        _followX = followX;
        _followY = followY;
        _cameraRestHeight = cameraRestHeight;
    }

    private void Awake()
    {
        _start = transform.position;
    }

    private void LateUpdate()
    {
        if (_camera == null)
        {
            Camera main = Camera.main;
            if (main == null) return;
            _camera = main.transform;
        }

        Vector3 cam = _camera.position;
        transform.position = new Vector3(
            _start.x + cam.x * _followX,
            _start.y + (cam.y - _cameraRestHeight) * _followY,
            _start.z);
    }
}
