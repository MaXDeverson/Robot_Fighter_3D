using UnityEngine;

/// <summary>
/// Tells the "Neon/..." shaders whether the game is on the Low quality level, by a global keyword. Low gets their cheap
/// version: no mirror image of the fighters in the wet street and only the smeared reflection of the walls in it.
/// </summary>
/// <remarks>
/// Follows <see cref="QualitySettings.activeQualityLevelChanged"/>, so it does not matter who changes the level, and works
/// in edit mode too.
/// </remarks>
public static class QualityLevelShading
{
    public const string LowKeyword = "LOW_QUALITY_SHADING";

    // The order in Project Settings > Quality.
    private const int LowLevel = 0;

#if UNITY_EDITOR
    [UnityEditor.InitializeOnLoadMethod]
#endif
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        QualitySettings.activeQualityLevelChanged -= OnQualityLevelChanged;
        QualitySettings.activeQualityLevelChanged += OnQualityLevelChanged;
        Apply(QualitySettings.GetQualityLevel());
    }

    private static void OnQualityLevelChanged(int previousLevel, int currentLevel) => Apply(currentLevel);

    private static void Apply(int level)
    {
        if (level == LowLevel)
            Shader.EnableKeyword(LowKeyword);
        else
            Shader.DisableKeyword(LowKeyword);
    }
}
