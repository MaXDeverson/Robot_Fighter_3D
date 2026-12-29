using System;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

/// <summary>
/// The quality row of the settings window: one button per quality level, the current one highlighted, and the admin's
/// button that runs the adaptive performance test again.
/// </summary>
public sealed class QualitySettingsUI : MonoBehaviour
{
    [Serializable]
    private struct Look
    {
        public Sprite Plate;
        public float PixelsPerUnit;
        public Color Words;
    }

    [Tooltip("In the order of Project Settings > Quality, the lowest first.")]
    [SerializeField] private Button[] _levels = Array.Empty<Button>();
    [SerializeField] private Look _current;
    [SerializeField] private Look _other;

    [Tooltip("In the Admin group, shown only in the admin mode.")]
    [SerializeField] private Button _performanceTestButton;

    [Inject] private SettingsManager _settings;
    [Inject] private SceneLoader _sceneLoader;

    private void Awake()
    {
        for (int i = 0; i < _levels.Length; i++)
        {
            int level = i;
            _levels[i].onClick.AddListener(() => Pick(level));
        }

        _performanceTestButton.onClick.AddListener(RunPerformanceTest);
    }

    private void OnEnable()
    {
        _settings.OnQualityLevelChanged += Show;
        Show(_settings.QualityLevel);
    }

    private void OnDisable()
    {
        _settings.OnQualityLevelChanged -= Show;
    }

    private void Pick(int level)
    {
        PlayClickSound();
        if (level != _settings.QualityLevel)
            _settings.SetQualityLevel(level);
    }

    private void RunPerformanceTest()
    {
        PlayClickSound();
        _sceneLoader.LoadScene(SceneLoader.SceneType.AdaptivePerformanceTestScene);
    }

    private void Show(int current)
    {
        for (int i = 0; i < _levels.Length; i++)
        {
            Look look = i == current ? _current : _other;
            var plate = (Image)_levels[i].targetGraphic;
            plate.sprite = look.Plate;
            plate.pixelsPerUnitMultiplier = look.PixelsPerUnit;
            _levels[i].GetComponentInChildren<Text>(true).color = look.Words;
        }
    }

    private static void PlayClickSound()
    {
        // The menu's other buttons click through the same shared source.
        GameObject clickSound = GameObject.Find("ClickSound");
        if (clickSound != null)
            clickSound.GetComponent<AudioSource>().Play();
    }
}
