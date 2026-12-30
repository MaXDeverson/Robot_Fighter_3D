using Game.AdaptivePerformance;
using Game.Events;
using Game.Gameplay.Events;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

/// <summary>
/// The loading screen of the adaptive performance test scene: shows how far the calibration has got, and once it is
/// over reports the quality level it ended on, remembers that it ran and loads the menu.
/// </summary>
/// <remarks>
/// The scene runs on the first launch, on the first launch of every new game version (<see cref="GameBoot"/>) and when
/// an admin starts it from the settings. In the admin mode the loading screen is hidden and the test panel is seen instead;
/// the scene goes on to the menu by itself all the same.
/// </remarks>
public sealed class AdaptivePerformanceMenuLoader : MonoBehaviour
{
    [SerializeField] private AdaptivePerformanceService _service;

    [Tooltip("Optional. A filled image whose fill follows the progress of the calibration, 0 to 1.")]
    [SerializeField] private Image _progressBar;

    [Tooltip("Optional. The progress in percent.")]
    [SerializeField] private Text _progressText;

    [Tooltip("Optional. Shows the fun log lines the service produces while it calibrates.")]
    [SerializeField] private Text _logText;

    [Tooltip("The button of the test panel that leaves for the menu before the test is over.")]
    [SerializeField] private Button _menuButton;

    [Inject] private SceneLoader _sceneLoader;
    [Inject] private IEventPublisher _events;
    [Inject] private AdaptivePerformanceTestState _testState;

    private bool _isReported;
    private bool _isLeaving;

    private void Start()
    {
        _menuButton.onClick.AddListener(LoadMenu);
        OnProgressChanged(0f);

        _service.Completed += OnCompleted;
        _service.ProgressChanged += OnProgressChanged;
        _service.FunLogChanged += OnFunLogChanged;
    }

    private void OnDestroy()
    {
        _service.Completed -= OnCompleted;
        _service.ProgressChanged -= OnProgressChanged;
        _service.FunLogChanged -= OnFunLogChanged;
    }

    private void OnCompleted()
    {
        Report();
        _testState.MarkCompleted();
        LoadMenu();
    }

    // Once: the test panel can start another run while the menu is already loading.
    private void Report()
    {
        if (_isReported)
            return;

        _isReported = true;

        int downgrades = 0;
        foreach (MeasurementResult result in _service.History)
        {
            if (result.Downgraded)
                downgrades++;
        }

        int level = _service.CurrentQualityLevel;
        _events.Publish(new QualityCalibrated
        {
            QualityLevel = level,
            QualityName = QualitySettings.names[level],
            StartQualityLevel = _service.StartQualityLevel,
            Downgrades = downgrades,
        });
    }

    private void LoadMenu()
    {
        if (_isLeaving)
            return;

        _isLeaving = true;
        _sceneLoader.LoadScene(SceneLoader.SceneType.MenuScene);
    }

    private void OnProgressChanged(float progress)
    {
        if (_progressBar != null)
            _progressBar.fillAmount = progress;
        if (_progressText != null)
            _progressText.text = Mathf.FloorToInt(progress * 100f) + "%";
    }

    private void OnFunLogChanged(string message)
    {
        if (_logText != null)
            _logText.text = message;
    }
}
