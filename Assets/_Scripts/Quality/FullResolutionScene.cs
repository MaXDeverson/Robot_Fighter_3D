using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Keeps the render scale at 1 for as long as its scene is open, whatever the quality level. For the menu: its canvas is
/// drawn by the camera, so the render scale of Low and High would blur the words, and the scene is light enough without it.
/// </summary>
public sealed class FullResolutionScene : MonoBehaviour
{
    private UniversalRenderPipelineAsset _pipeline;
    private float _renderScale;

    private void OnEnable()
    {
        QualitySettings.activeQualityLevelChanged += OnQualityLevelChanged;
        Apply();
    }

    private void OnDisable()
    {
        QualitySettings.activeQualityLevelChanged -= OnQualityLevelChanged;
        Restore();
    }

    private void OnQualityLevelChanged(int previousLevel, int currentLevel)
    {
        Restore();
        Apply();
    }

    private void Apply()
    {
        _pipeline = UniversalRenderPipeline.asset;
        if (_pipeline == null)
            return;

        _renderScale = _pipeline.renderScale;
        _pipeline.renderScale = 1f;
    }

    // Every level has its own pipeline asset: the one that was changed gets its scale back.
    private void Restore()
    {
        if (_pipeline != null)
            _pipeline.renderScale = _renderScale;
        _pipeline = null;
    }
}
