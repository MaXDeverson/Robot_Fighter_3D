using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Light mood of a neon level: ambient light, fog, the two-coloured rim of the characters and their mirror image in the wet street
/// (shaders Neon/Fighter and Neon/Character).
/// Sits on the root of every prefab in "_Prefabs/Neon Levels". Runs after the scene has set its own RenderSettings.
/// </summary>
[DefaultExecutionOrder(100)]
public class StageLook : MonoBehaviour
{
    private static readonly int RimLeftId = Shader.PropertyToID("_StageRimLeft");
    private static readonly int RimRightId = Shader.PropertyToID("_StageRimRight");

    private static readonly int FloorId = Shader.PropertyToID("_StageFloor"), WetMapId = Shader.PropertyToID("_StageWetMap"), WetId = Shader.PropertyToID("_WetMap"), TileId = Shader.PropertyToID("_Tile");

    [Header("Ambient light")]
    [SerializeField] private Color _ambientSky = new Color(0.30f, 0.24f, 0.46f);
    [SerializeField] private Color _ambientEquator = new Color(0.24f, 0.17f, 0.36f);
    [SerializeField] private Color _ambientGround = new Color(0.16f, 0.09f, 0.22f);

    [Header("Rim light of the characters, as seen on the screen")]
    [SerializeField, ColorUsage(false, true)] private Color _rimLeft = new Color(0.1f, 0.8f, 1f);
    [SerializeField, ColorUsage(false, true)] private Color _rimRight = new Color(1f, 0.2f, 0.8f);

    [Header("Mirror image of the fighters in the wet street"), SerializeField, Range(0f, 1f)] private float _mirror = 0.75f;
    [Tooltip("The colliders lie a little above the painted street."), SerializeField] private float _soles = 0.08f;

    [Header("Weather"), SerializeField] private bool _rain;

    public bool Rain { get => _rain; set => _rain = value; }

    private float[] _floors = System.Array.Empty<float>(); private float _tile = 6f; private Transform _player;

    public void Setup(Color sky, Color equator, Color ground, Color rimLeft, Color rimRight)
    {
        _ambientSky = sky;
        _ambientEquator = equator;
        _ambientGround = ground;
        _rimLeft = rimLeft;
        _rimRight = rimRight;
    }

    private void Start()
    {
        RenderSettings.fog = false; // haze is painted into the backdrops
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = _ambientSky;
        RenderSettings.ambientEquatorColor = _ambientEquator;
        RenderSettings.ambientGroundColor = _ambientGround;
        ApplyRim();
        FindStreet();
    }

    // some levels have a second floor below the first one
    private void FindStreet()
    {
        var floors = new System.Collections.Generic.List<float>();
        foreach (MeshRenderer ground in GetComponentsInChildren<MeshRenderer>(true))
        {
            Material m = ground.sharedMaterial; if (m == null || !m.HasProperty(WetId)) continue;
            floors.Add(ground.transform.position.y); _tile = m.GetFloat(TileId); Shader.SetGlobalTexture(WetMapId, m.GetTexture(WetId));
        }
        floors.Sort(); _floors = floors.ToArray();
        GameObject player = GameObject.FindGameObjectWithTag("Player"); if (player != null) _player = player.transform;
        ShowMirror();
    }

    private void LateUpdate() => ShowMirror();

    private void ShowMirror()
    {
        if (_floors.Length == 0) return;
        float y = _floors[_floors.Length - 1]; if (_player != null) for (int i = 0; i < _floors.Length; i++) if (_floors[i] < _player.position.y + 1f) y = _floors[i];
        Shader.SetGlobalVector(FloorId, new Vector4(y, _mirror, _tile, y + _soles));
    }

    public void ApplyRim()
    {
        Shader.SetGlobalColor(RimLeftId, WithWeight(_rimLeft));
        Shader.SetGlobalColor(RimRightId, WithWeight(_rimRight));
    }

    private void OnDestroy()
    {
        // back to the rim colours of the materials (menu, character select)
        Shader.SetGlobalColor(RimLeftId, Color.clear);
        Shader.SetGlobalColor(RimRightId, Color.clear);
        Shader.SetGlobalVector(FloorId, Vector4.zero);
    }

    private static Color WithWeight(Color color)
    {
        color.a = 1f;
        return color;
    }
}
