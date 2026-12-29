using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Zenject;

namespace Game.AdaptivePerformance
{
    /// <summary>
    /// Start-up calibration of the graphics quality. Runs once, steps the level down while the game cannot keep up,
    /// then stops.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>The run.</b> Each quality level it passes through gets a warmup and then one measurement window. A window
    /// that meets every threshold in <see cref="AdaptivePerformanceConfig"/> ends the run on that level. A window
    /// that misses one drops the level by one and goes round again, until the floor
    /// (<see cref="AdaptivePerformanceConfig.MinQualityLevel"/>) is reached; a failure there ends the run as well,
    /// because there is nowhere lower to go. So a run is bounded: at most one warmup and one window per level.
    /// </para>
    /// <para>
    /// <b>What resets a window.</b> A scene load or a return from background throws the window being measured away
    /// and starts a fresh warmup on the same level. Neither is the game running as it normally does, and loading
    /// hitches would otherwise fail a level that is fine.
    /// </para>
    /// <para>
    /// <b>A forced level.</b> With <c>Force Set Quality Level</c> on, a run measures nothing: it switches straight to
    /// the level set next to it, gives that level one warmup of <c>Forced Warmup Seconds</c> (time for the shaders to
    /// be drawn once) and completes. The measuring stays in place for when the toggle is off again.
    /// </para>
    /// <para>
    /// <b>Where it lives.</b> In the game, <see cref="AdaptivePerformanceInstaller"/> creates it in the
    /// <c>ProjectContext</c>, so it survives the scene changes of the start-up. It also works dropped into a scene
    /// with no DI at all, as in the test scene: the config comes from the inspector, and the quality level is
    /// changed straight on <see cref="QualitySettings"/>.
    /// </para>
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class AdaptivePerformanceService : MonoBehaviour, IAdaptivePerformance
    {
        private const string LogPrefix = "[AdaptivePerformance]";

        // One long frame — a synchronous scene load, a resume from background — must not be able to eat the whole
        // warmup on its own, or the hitches that follow it would land in the window.
        private const float MaxWarmupStepSeconds = 0.1f;

        // How much of the bar still left one warmup and window fill, on any level above the floor. Most runs pass
        // on the level they start on, so the first one gets most of the bar and the jump to 1 on a pass stays
        // small; every level after it moves the bar less.
        private const float AttemptShareOfRemainingProgress = 0.8f;

        [SerializeField]
        [Tooltip("Thresholds and timing. A config bound in the container wins over this one.")]
        private AdaptivePerformanceConfig _config;

        [SerializeField]
        [Tooltip("Start the calibration on Start. Turn off to start it from code with Run().")]
        private bool _runOnStart = true;

        [SerializeField]
        [Tooltip("Skip the measuring: every run switches straight to Forced Quality Level, warms it up and completes.")]
        private bool _forceSetQualityLevel;

        [SerializeField]
        [Min(0)]
        [Tooltip("The level a forced run switches to, as an index in Project Settings > Quality (0 is the lowest).")]
        private int _forcedQualityLevel;

        [SerializeField]
        [Min(0f)]
        [Tooltip("How long a forced run stays on its level before it completes: the shader warmup. Keep it at least " +
                 "one lap of the ShaderWarmupFlythrough, so the whole route is drawn before the gameplay loads.")]
        private float _forcedWarmupSeconds = 3f;

        [SerializeField]
        [Tooltip("Log every verdict and quality change to the console.")]
        private bool _logToConsole = true;

        [SerializeField]
        [Tooltip("Min/max seconds between fun log lines shown while the calibration runs.")]
        private float _funLogMinIntervalSeconds = 0.35f;

        [SerializeField]
        private float _funLogMaxIntervalSeconds = 1.5f;

        private readonly FrameStatsSampler _sampler = new FrameStatsSampler();
        private readonly List<MeasurementResult> _history = new List<MeasurementResult>();

        private IQualityLevelSwitcher _quality;
        private AdaptivePerformanceState _state = AdaptivePerformanceState.Idle;
        private float _warmupLeft;
        private float _warmupSeconds;
        private bool _isForcedRun;
        private int _startQualityLevel = -1;
        private float _attemptStartProgress;
        private float _attemptEndProgress;
        private float _funLogTimeLeft;
        private int _lastFunLogIndex = -1;

#if UNITY_EDITOR
        private static int _editorQualityLevelBeforeRun = -1;
#endif

        public event Action<AdaptivePerformanceState> StateChanged;
        public event Action<float> ProgressChanged;
        public event Action<MeasurementResult> WindowMeasured;
        public event Action Completed;
        public event Action<string> FunLogChanged;

        public AdaptivePerformanceState State => _state;

        public bool IsRunning =>
            _state == AdaptivePerformanceState.WarmingUp || _state == AdaptivePerformanceState.Sampling;

        public float StateTimeLeft
        {
            get
            {
                switch (_state)
                {
                    case AdaptivePerformanceState.WarmingUp:
                        return Mathf.Max(0f, _warmupLeft);
                    case AdaptivePerformanceState.Sampling:
                        return Mathf.Max(0f, Config.SampleSeconds - _sampler.ElapsedSeconds);
                    default:
                        return 0f;
                }
            }
        }

        public int StartQualityLevel => _startQualityLevel;

        public int CurrentQualityLevel => Quality.CurrentLevel;

        public int MinQualityLevel => Mathf.Clamp(Config.MinQualityLevel, 0, Quality.LevelCount - 1);

        public AdaptivePerformanceConfig Config
        {
            get
            {
                if (_config == null)
                {
                    Debug.LogWarning($"{LogPrefix} No config assigned on \"{name}\", running on default thresholds. " +
                                     "Assign an Adaptive Performance Config asset to tune them.", this);
                    _config = ScriptableObject.CreateInstance<AdaptivePerformanceConfig>();
                }

                return _config;
            }
        }

        public FrameStats CurrentWindow =>
            _state == AdaptivePerformanceState.Sampling ? _sampler.GetStats() : default;

        public IReadOnlyList<MeasurementResult> History => _history;

        private IQualityLevelSwitcher Quality => _quality ??= new UnityQualityLevelSwitcher();

        private int ForcedQualityLevel => Mathf.Clamp(_forcedQualityLevel, 0, Quality.LevelCount - 1);

        /// <param name="config">Optional: without it the inspector's config is used.</param>
        /// <param name="quality">
        /// Optional: without it the level is changed on <see cref="QualitySettings"/> and nobody is told.
        /// </param>
        [Inject]
        public void Construct([InjectOptional] AdaptivePerformanceConfig config,
            [InjectOptional] IQualityLevelSwitcher quality)
        {
            if (config != null)
                _config = config;
            if (quality != null)
                _quality = quality;
        }

        /// <summary>
        /// Switches to <paramref name="fromLevel"/> and starts a run from there. The level goes through the switcher, so
        /// a level saved by an earlier run does not outlive this one.
        /// </summary>
        public void Run(int fromLevel)
        {
            Quality.SetLevel(Mathf.Clamp(fromLevel, 0, Quality.LevelCount - 1));
            Run();
        }

        public void Run()
        {
            _history.Clear();
            _isForcedRun = _forceSetQualityLevel;
            _startQualityLevel = Quality.CurrentLevel;
            RememberEditorQualityLevel();

            if (_isForcedRun)
            {
                int level = ForcedQualityLevel;
                if (level != _startQualityLevel)
                    Quality.SetLevel(level);

                Log($"Measuring skipped, quality forced to {LevelName(level)} (was {LevelName(_startQualityLevel)}), " +
                    $"warming it up for {_forcedWarmupSeconds:0.##} s.");
            }
            else
            {
                Log($"Calibration started on {LevelName(_startQualityLevel)}, lowest allowed is " +
                    $"{LevelName(MinQualityLevel)}.");
            }

            BeginWarmup(0f);
            ProgressChanged?.Invoke(0f);

            _lastFunLogIndex = -1;
            ShowNextFunLog();
        }

        private void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;

        private void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

        // Start rather than Awake: when the installer creates the service, Awake runs before the container has
        // injected the config and the quality switcher.
        private void Start()
        {
            if (_runOnStart && _state == AdaptivePerformanceState.Idle)
                Run();
        }

        private void Update()
        {
            switch (_state)
            {
                case AdaptivePerformanceState.WarmingUp:
                    _warmupLeft -= Mathf.Min(Time.unscaledDeltaTime, MaxWarmupStepSeconds);
                    if (_warmupLeft > 0f)
                        break;

                    // A forced run has nothing to measure: its warmup is the whole run.
                    if (_isForcedRun)
                        Complete();
                    else
                        BeginSampling();
                    break;

                case AdaptivePerformanceState.Sampling:
                    _sampler.AddFrame(Time.unscaledDeltaTime, FrameTimingReader.GetLatest());
                    if (_sampler.ElapsedSeconds >= Config.SampleSeconds)
                        FinishWindow();
                    break;
            }

            if (IsRunning)
            {
                ProgressChanged?.Invoke(ComputeProgress());

                _funLogTimeLeft -= Time.unscaledDeltaTime;
                if (_funLogTimeLeft <= 0f)
                    ShowNextFunLog();
            }
        }

        private void OnApplicationPause(bool paused)
        {
            if (!paused && IsRunning)
            {
                Log($"Back from background, measuring {LevelName(CurrentQualityLevel)} again after a warmup.");
                BeginWarmup();
            }
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (!IsRunning)
                return;

            Log($"Scene \"{scene.name}\" loaded, measuring {LevelName(CurrentQualityLevel)} again after a warmup.");
            BeginWarmup();
        }

        // Mid-run the bar picks up from where it is, so it never goes back: not after a failed window, and not when
        // a scene load or a return from background restarts the one being measured.
        private void BeginWarmup() => BeginWarmup(ComputeProgress());

        private void BeginWarmup(float fromProgress)
        {
            _attemptStartProgress = fromProgress;
            float share = _isForcedRun || CurrentQualityLevel <= MinQualityLevel ? 1f : AttemptShareOfRemainingProgress;
            _attemptEndProgress = fromProgress + (1f - fromProgress) * share;

            _sampler.Reset();
            _warmupSeconds = _isForcedRun ? _forcedWarmupSeconds : Config.WarmupSeconds;
            _warmupLeft = _warmupSeconds;
            SetState(AdaptivePerformanceState.WarmingUp);
        }

        private void BeginSampling()
        {
            _sampler.Reset();
            SetState(AdaptivePerformanceState.Sampling);
        }

        private void FinishWindow()
        {
            FrameStats stats = _sampler.GetStats();
            PerformanceIssues issues = Config.Evaluate(stats);
            int level = Quality.CurrentLevel;
            int nextLevel = issues != PerformanceIssues.None && level > MinQualityLevel ? level - 1 : level;

            var result = new MeasurementResult(level, nextLevel, stats, issues);
            _history.Add(result);
            LogResult(result);

            if (result.Downgraded)
                Quality.SetLevel(nextLevel);

            WindowMeasured?.Invoke(result);

            if (result.Downgraded)
                BeginWarmup();
            else
                Complete();
        }

        private void Complete()
        {
            SetState(AdaptivePerformanceState.Completed);
            Log(_isForcedRun
                ? $"Forced run finished on {LevelName(CurrentQualityLevel)}."
                : $"Calibration finished on {LevelName(CurrentQualityLevel)}, started on " +
                  $"{LevelName(_startQualityLevel)}.");
            ProgressChanged?.Invoke(1f);
            Completed?.Invoke();
        }

        // There is no way to know in advance how many levels a run will take, so each warmup and window is treated
        // as if it might be the last and fills a share of what is left of the bar (see BeginWarmup). The floor
        // always ends the run and fills all of it. Within one warmup and window the bar moves at a steady pace:
        // both count by their length in seconds. A forced run is one warmup with no window, filling the whole bar.
        private float ComputeProgress()
        {
            float elapsed = _state == AdaptivePerformanceState.Sampling
                ? _warmupSeconds + _sampler.ElapsedSeconds
                : _warmupSeconds - _warmupLeft;
            float total = _warmupSeconds + (_isForcedRun ? 0f : Config.SampleSeconds);
            float t = total > 0f ? Mathf.Clamp01(elapsed / total) : 1f;

            return Mathf.Lerp(_attemptStartProgress, _attemptEndProgress, t);
        }

        private void SetState(AdaptivePerformanceState state)
        {
            _state = state;
            StateChanged?.Invoke(state);
        }

        private void LogResult(in MeasurementResult result)
        {
            string level = LevelName(result.QualityLevel);

            if (result.Passed)
                Log($"{level} passed: {result.Stats}.");
            else if (result.Downgraded)
                Log($"{level} failed ({result.Issues}): {result.Stats}. Lowering to {LevelName(result.NextQualityLevel)}.");
            else
                Log($"{level} failed ({result.Issues}): {result.Stats}. It is the lowest level allowed, keeping it.");
        }

        private void Log(string message)
        {
            if (_logToConsole)
                Debug.Log($"{LogPrefix} {message}", this);
        }

        private void ShowNextFunLog()
        {
            _funLogTimeLeft = UnityEngine.Random.Range(_funLogMinIntervalSeconds, _funLogMaxIntervalSeconds);

            int count = AdaptivePerformanceFunLogs.Count;
            if (count <= 0)
                return;

            int index = _lastFunLogIndex;
            while (count > 1 && index == _lastFunLogIndex)
                index = UnityEngine.Random.Range(0, count);
            _lastFunLogIndex = index;

            FunLogChanged?.Invoke(AdaptivePerformanceFunLogs.Format(index));
        }

        private static string LevelName(int level)
        {
            string[] names = QualitySettings.names;
            return level >= 0 && level < names.Length ? $"{names[level]} ({level})" : level.ToString();
        }

        // In the editor the quality level belongs to the project settings, so a level lowered in play mode would
        // still be lowered after it, and one slow editor session would quietly leave the project on Low. The level
        // the first run found is put back when play mode ends.
        private void RememberEditorQualityLevel()
        {
#if UNITY_EDITOR
            if (_editorQualityLevelBeforeRun >= 0)
                return;

            _editorQualityLevelBeforeRun = QualitySettings.GetQualityLevel();
            Application.quitting += RestoreEditorQualityLevel;
#endif
        }

#if UNITY_EDITOR
        private static void RestoreEditorQualityLevel()
        {
            Application.quitting -= RestoreEditorQualityLevel;

            if (QualitySettings.GetQualityLevel() != _editorQualityLevelBeforeRun)
                QualitySettings.SetQualityLevel(_editorQualityLevelBeforeRun);

            _editorQualityLevelBeforeRun = -1;
        }
#endif
    }
}
