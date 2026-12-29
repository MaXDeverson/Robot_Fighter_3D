using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Light mood of a neon level: ambient light, fog and the two-coloured rim of the characters (Neon/Character shader).
/// Sits on the root of every prefab in "_Prefabs/Neon Levels". Runs after the scene has set its own RenderSettings.
/// </summary>
[DefaultExecutionOrder(100)]
public class StageLook : MonoBehaviour
{
    private static readonly int RimLeftId = Shader.PropertyToID("_StageRimLeft");
    private static readonly int RimRightId = Shader.PropertyToID("_StageRimRight");

    [Header("Ambient light")]
    [SerializeField] private Color _ambientSky = new Color(0.30f, 0.24f, 0.46f);
    [SerializeField] private Color _ambientEquator = new Color(0.24f, 0.17f, 0.36f);
    [SerializeField] private Color _ambientGround = new Color(0.16f, 0.09f, 0.22f);

    [Header("Rim light of the characters, as seen on the screen")]
    [SerializeField, ColorUsage(false, true)] private Color _rimLeft = new Color(0.1f, 0.8f, 1f);
    [SerializeField, ColorUsage(false, true)] private Color _rimRight = new Color(1f, 0.2f, 0.8f);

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
    }

    private static Color WithWeight(Color color)
    {
        color.a = 1f;
        return color;
    }
}
