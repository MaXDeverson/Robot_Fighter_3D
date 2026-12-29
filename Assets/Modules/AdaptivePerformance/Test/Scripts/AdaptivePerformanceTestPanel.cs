using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace Game.AdaptivePerformance.TestScene
{
    /// <summary>
    /// On-screen readout of the calibration: its state, the quality levels, live FPS / CPU / GPU, the window being
    /// measured, every verdict of the run and the downgrades they caused. Buttons restart the run and change the
    /// test bench's load.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The panel, its background, the readout box and every button are placed in the scene as ordinary UI objects
    /// under this component, not built in code — open the scene and they are right there to move, resize, restyle
    /// or re-caption in the Editor. This component only fills the readout text on a timer and wires the buttons'
    /// clicks; it never creates or destroys a UI element.
    /// </para>
    /// <para>
    /// The readout is one rich-text box per column rather than a cell per number: every box gets the same lines, so the
    /// numbers line up, and a line without columns simply runs over the empty boxes to its right.
    /// </para>
    /// <para>
    /// The live numbers come from a sampler of the panel's own, so they keep going after the calibration has
    /// finished — that is the point of the test bench.
    /// </para>
    /// </remarks>
    public sealed class AdaptivePerformanceTestPanel : MonoBehaviour
    {
        private const string GoodColor = "#7CE38B";
        private const string BadColor = "#FF6B6B";
        private const string AccentColor = "#FFD166";
        private const string DimColor = "#9AA0A6";

        // The columns of the readout, each a text box of its own.
        private const int LabelColumn = 0;
        private const int ValueColumn = 1;
        private const int CpuColumn = 2;
        private const int GpuColumn = 3;
        private const int WorstColumn = 4;
        private const int NoteColumn = 5;
        private const int ColumnCount = 6;

        [Header("Data")]
        [SerializeField] private AdaptivePerformanceService _service;

        [SerializeField]
        [Tooltip("Optional. Without it the load buttons do nothing and the load readout is left out.")]
        private AdaptivePerformanceTestBench _bench;

        [Header("Scene references")]
        [Tooltip("Stretched to Screen.safeArea every refresh. Everything else is anchored inside it.")]
        [SerializeField] private RectTransform _safeArea;

        [Tooltip("The readout boxes from left to right: label, value or FPS, CPU, GPU, worst frame, note. Same font, size " +
                 "and top edge.")]
        [SerializeField] private Text[] _columns = new Text[ColumnCount];

        [Header("Buttons")]
        [Tooltip("Captions are set on each button's own Text child in the scene, not by this script.")]
        [SerializeField] private Button _runFromTopButton;
        [SerializeField] private Button _runAgainButton;
        [SerializeField] private Button _cpuLoadUpButton;
        [SerializeField] private Button _cpuLoadDownButton;
        [SerializeField] private Button _gpuLoadUpButton;
        [SerializeField] private Button _gpuLoadDownButton;

        [Header("Refresh")]
        [Min(0.05f)]
        [SerializeField] private float _refreshInterval = 0.25f;

        [Min(0.1f)]
        [Tooltip("Seconds the live readout averages over.")]
        [SerializeField] private float _liveWindowSeconds = 0.5f;

        private readonly FrameStatsSampler _live = new FrameStatsSampler();
        private readonly StringBuilder[] _texts = new StringBuilder[ColumnCount];

        // The box being written.
        private StringBuilder _text;

        private string[] _levelNames;
        private FrameStats _liveStats;
        private float _refreshLeft;
        private Rect _appliedSafeArea;

        private void Awake()
        {
            _levelNames = QualitySettings.names;
            for (int i = 0; i < _texts.Length; i++)
                _texts[i] = new StringBuilder(512);
            WireButtons();
        }

        private void Update()
        {
            _live.AddFrame(Time.unscaledDeltaTime, FrameTimingReader.GetLatest());
            if (_live.ElapsedSeconds >= _liveWindowSeconds)
            {
                _liveStats = _live.GetStats();
                _live.Reset();
            }

            _refreshLeft -= Time.unscaledDeltaTime;
            if (_refreshLeft > 0f)
                return;

            _refreshLeft = _refreshInterval;
            ApplySafeArea();
            Redraw();
        }

        private void WireButtons()
        {
            // Missing refs just mean that button was left out of this particular layout; nothing to wire.
            if (_runFromTopButton != null)
                _runFromTopButton.onClick.AddListener(RunFromTopLevel);
            if (_runAgainButton != null)
                _runAgainButton.onClick.AddListener(RunAgain);
            if (_cpuLoadUpButton != null)
                _cpuLoadUpButton.onClick.AddListener(() => ChangeCpuLoad(1));
            if (_cpuLoadDownButton != null)
                _cpuLoadDownButton.onClick.AddListener(() => ChangeCpuLoad(-1));
            if (_gpuLoadUpButton != null)
                _gpuLoadUpButton.onClick.AddListener(() => ChangeOverdraw(1));
            if (_gpuLoadDownButton != null)
                _gpuLoadDownButton.onClick.AddListener(() => ChangeOverdraw(-1));
        }

        private void RunFromTopLevel()
        {
            if (_service == null)
                return;

            _service.Run(_levelNames.Length - 1);
            _refreshLeft = 0f;
        }

        private void RunAgain()
        {
            if (_service == null)
                return;

            _service.Run();
            _refreshLeft = 0f;
        }

        private void ChangeCpuLoad(int steps)
        {
            if (_bench == null)
                return;

            _bench.ChangeCpuLoad(steps);
            _refreshLeft = 0f;
        }

        private void ChangeOverdraw(int steps)
        {
            if (_bench == null)
                return;

            _bench.ChangeOverdraw(steps);
            _refreshLeft = 0f;
        }

        #region Text

        private void Redraw()
        {
            foreach (StringBuilder text in _texts)
                text.Clear();
            _text = _texts[LabelColumn];

            if (_service == null)
            {
                _text.Append(Colored("No AdaptivePerformanceService assigned to the panel.", BadColor));
                ShowTexts();
                return;
            }

            AdaptivePerformanceConfig config = _service.Config;

            AppendState();
            AppendQualityLevels();
            AppendRun();
            AppendLimits(config);
            EndLine();

            AppendLive(config);
            AppendWindow(config);
            EndLine();

            AppendHistory(config);

            if (_bench != null)
            {
                EndLine();
                AppendLoad();
            }

            ShowTexts();
        }

        private void ShowTexts()
        {
            for (int i = 0; i < _columns.Length; i++)
                _columns[i].text = _texts[i].ToString();
        }

        // Goes on in another box, on the same line.
        private StringBuilder To(int column) => _text = _texts[column];

        private void EndLine()
        {
            foreach (StringBuilder text in _texts)
                text.Append('\n');
            _text = _texts[LabelColumn];
        }

        private void AppendState()
        {
            AdaptivePerformanceState state = _service.State;
            string color = state == AdaptivePerformanceState.Completed ? GoodColor
                : _service.IsRunning ? AccentColor
                : DimColor;

            _text.Append(Dimmed("State"));
            To(ValueColumn).Append(Colored($"<b>{state}</b>", color));
            if (_service.IsRunning)
                _text.Append("   ").Append(Dimmed($"{_service.StateTimeLeft:0.0} s left"));
            EndLine();
        }

        private void AppendQualityLevels()
        {
            int current = _service.CurrentQualityLevel;
            int floor = _service.MinQualityLevel;

            _text.Append(Dimmed("Quality"));
            To(ValueColumn);
            for (int level = 0; level < _levelNames.Length; level++)
            {
                if (level > 0)
                    _text.Append("   ");

                if (level == current)
                    _text.Append(Colored($"<b>[{_levelNames[level]}]</b>", AccentColor));
                else if (level < floor)
                    _text.Append(Dimmed(_levelNames[level]));
                else
                    _text.Append(_levelNames[level]);
            }

            EndLine();
        }

        private void AppendRun()
        {
            _text.Append(Dimmed("Run"));
            To(ValueColumn);

            if (_service.StartQualityLevel < 0)
            {
                _text.Append(Dimmed("not run yet"));
                EndLine();
                return;
            }

            int downgrades = 0;
            foreach (MeasurementResult result in _service.History)
            {
                if (result.Downgraded)
                    downgrades++;
            }

            _text.Append("started on ").Append(LevelName(_service.StartQualityLevel))
                .Append("  |  floor ").Append(LevelName(_service.MinQualityLevel))
                .Append("  |  downgrades ").Append(downgrades > 0 ? Colored(downgrades.ToString(), BadColor) : "0");
            EndLine();
        }

        private void AppendLimits(AdaptivePerformanceConfig config)
        {
            _text.Append(Dimmed("Limits"));
            To(ValueColumn)
                .Append($"FPS >= {config.MinFps:0}  |  CPU <= {config.MaxCpuFrameMs:0.#} ms  |  " +
                        $"GPU <= {config.MaxGpuFrameMs:0.#} ms  |  warmup {config.WarmupSeconds:0.#} s  |  " +
                        $"window {config.SampleSeconds:0.#} s");
            EndLine();
        }

        private void AppendLive(AdaptivePerformanceConfig config)
        {
            _text.Append("<b>Live</b>");

            if (_liveStats.FrameCount == 0)
            {
                To(ValueColumn).Append(Dimmed("collecting..."));
                EndLine();
                return;
            }

            AppendStats(_liveStats, config);
            To(NoteColumn).Append(Dimmed($"last {_liveWindowSeconds:0.#} s"));
            EndLine();
        }

        private void AppendWindow(AdaptivePerformanceConfig config)
        {
            _text.Append("<b>Window</b>");

            switch (_service.State)
            {
                case AdaptivePerformanceState.WarmingUp:
                    To(ValueColumn)
                        .Append(Dimmed($"warming up on {LevelName(_service.CurrentQualityLevel)}, " +
                                       $"{_service.StateTimeLeft:0.0} s left"));
                    break;

                case AdaptivePerformanceState.Sampling:
                    FrameStats window = _service.CurrentWindow;
                    if (window.FrameCount == 0)
                    {
                        To(ValueColumn).Append(Dimmed("starting..."));
                        break;
                    }

                    AppendStats(window, config);
                    To(NoteColumn)
                        .Append(Dimmed($"{window.DurationSeconds:0.0} / {config.SampleSeconds:0.#} s, " +
                                       $"{window.FrameCount} frames"));
                    break;

                default:
                    To(ValueColumn).Append(Dimmed("not measuring"));
                    break;
            }

            EndLine();
        }

        private void AppendHistory(AdaptivePerformanceConfig config)
        {
            _text.Append("<b>History</b>");
            EndLine();

            var history = _service.History;
            if (history.Count == 0)
            {
                _text.Append(Dimmed("no windows measured yet"));
                EndLine();
                return;
            }

            for (int i = 0; i < history.Count; i++)
            {
                MeasurementResult result = history[i];

                _text.Append(i + 1).Append(". ").Append(LevelName(result.QualityLevel));
                AppendStats(result.Stats, config);
                To(NoteColumn);

                if (result.Passed)
                    _text.Append(Colored("passed", GoodColor));
                else if (result.Downgraded)
                    _text.Append(Colored(result.Issues.ToString(), BadColor))
                        .Append(" -> ").Append(LevelName(result.NextQualityLevel));
                else
                    _text.Append(Colored(result.Issues.ToString(), BadColor)).Append(Dimmed(", at floor"));

                EndLine();
            }

            if (_service.State == AdaptivePerformanceState.Completed)
            {
                string level = LevelName(_service.CurrentQualityLevel);
                _text.Append(history[history.Count - 1].Passed
                        ? Colored($"Finished on {level}.", GoodColor)
                        : Colored($"Finished on {level}, the lowest level allowed, and it still fails.", BadColor));
                EndLine();
            }
        }

        private void AppendLoad()
        {
            _text.Append("<b>Test load</b>");
            To(ValueColumn)
                .Append($"CPU +{_bench.CpuLoadMs:0.#} ms/frame (step {_bench.CpuLoadStepMs:0.#})  |  " +
                        $"overdraw {_bench.OverdrawLayers} layers (step {_bench.OverdrawStep})  |  " +
                        $"target {Application.targetFrameRate} FPS");
            EndLine();
        }

        private void AppendStats(in FrameStats stats, AdaptivePerformanceConfig config)
        {
            To(ValueColumn).Append("FPS ")
                .Append(Judged(stats.AverageFps.ToString("0.0"), stats.AverageFps < config.MinFps));

            To(CpuColumn).Append("CPU ");
            AppendMs(stats.HasCpuTime, stats.CpuFrameMs, config.MaxCpuFrameMs);

            To(GpuColumn).Append("GPU ");
            AppendMs(stats.HasGpuTime, stats.GpuFrameMs, config.MaxGpuFrameMs);

            To(WorstColumn).Append(Dimmed($"worst {stats.WorstFrameMs:0} ms"));
        }

        private void AppendMs(bool reported, float ms, float limit)
        {
            _text.Append(reported ? Judged($"{ms:0.0} ms", ms > limit) : Dimmed("n/a"));
        }

        private string LevelName(int level) =>
            level >= 0 && level < _levelNames.Length ? _levelNames[level] : "-";

        private static string Judged(string value, bool bad) => Colored($"<b>{value}</b>", bad ? BadColor : GoodColor);

        private static string Dimmed(string value) => Colored(value, DimColor);

        private static string Colored(string value, string color) => $"<color={color}>{value}</color>";

        #endregion

        private void ApplySafeArea()
        {
            if (_safeArea == null)
                return;

            Rect area = Screen.safeArea;
            if (area == _appliedSafeArea || Screen.width <= 0 || Screen.height <= 0)
                return;

            _appliedSafeArea = area;
            _safeArea.anchorMin = new Vector2(area.xMin / Screen.width, area.yMin / Screen.height);
            _safeArea.anchorMax = new Vector2(area.xMax / Screen.width, area.yMax / Screen.height);
        }
    }
}
