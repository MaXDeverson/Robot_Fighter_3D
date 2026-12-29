using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using UnityEngine.UI;

namespace Game.AdaptivePerformance.TestScene
{
    /// <summary>
    /// Sets the test scene up the way the game runs, and loads the device on purpose, so a downgrade can be watched
    /// happening without waiting for a slow phone.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>CPU load</b> is a busy wait on the main thread every frame.
    /// </para>
    /// <para>
    /// <b>GPU load</b> is overdraw: full-screen, nearly transparent layers stacked on one overlay canvas. They share
    /// a material, so the canvas draws them in one batch and the CPU barely notices, but every layer is blended over
    /// every pixel of the screen. The screen darkens as layers are added.
    /// </para>
    /// </remarks>
    public sealed class AdaptivePerformanceTestBench : MonoBehaviour
    {
        [Header("Frame rate")]
        [Tooltip("Same as GameBoot. Left at the mobile default of 30, every window would fail the FPS threshold.")]
        [SerializeField] private int _targetFrameRate = 120;

        [Header("Synthetic load")]
        [Min(0f)]
        [Tooltip("Main thread busy wait per frame, in milliseconds.")]
        [SerializeField] private float _cpuLoadMs;

        [Min(0)]
        [Tooltip("Full-screen transparent layers drawn over the scene.")]
        [SerializeField] private int _overdrawLayers;

        [Min(0.1f)]
        [SerializeField] private float _cpuLoadStepMs = 2f;

        [Min(1)]
        [SerializeField] private int _overdrawStep = 10;

        private static readonly Color LayerColor = new Color(0f, 0f, 0f, 0.01f);

        private readonly Stopwatch _stopwatch = new Stopwatch();
        private readonly List<GameObject> _layers = new List<GameObject>();
        private RectTransform _overdrawRoot;

        public float CpuLoadMs => _cpuLoadMs;

        public float CpuLoadStepMs => _cpuLoadStepMs;

        public int OverdrawLayers => _overdrawLayers;

        public int OverdrawStep => _overdrawStep;

        public void ChangeCpuLoad(int steps)
        {
            _cpuLoadMs = Mathf.Max(0f, _cpuLoadMs + steps * _cpuLoadStepMs);
        }

        public void ChangeOverdraw(int steps)
        {
            _overdrawLayers = Mathf.Max(0, _overdrawLayers + steps * _overdrawStep);
            ApplyOverdraw();
        }

        private void Awake()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = _targetFrameRate;
        }

        private void Start() => ApplyOverdraw();

        private void Update()
        {
            if (_cpuLoadMs <= 0f)
                return;

            _stopwatch.Restart();
            while (_stopwatch.Elapsed.TotalMilliseconds < _cpuLoadMs)
            {
            }
        }

        // Lets the layer count be dragged in the inspector during play.
        private void OnValidate()
        {
            if (Application.isPlaying && _overdrawRoot != null)
                ApplyOverdraw();
        }

        private void ApplyOverdraw()
        {
            if (_overdrawRoot == null)
                _overdrawRoot = CreateOverdrawCanvas();

            while (_layers.Count < _overdrawLayers)
                _layers.Add(CreateLayer(_layers.Count));

            for (int i = 0; i < _layers.Count; i++)
                _layers[i].SetActive(i < _overdrawLayers);
        }

        private RectTransform CreateOverdrawCanvas()
        {
            var root = new GameObject("OverdrawLoad", typeof(RectTransform), typeof(Canvas));
            root.transform.SetParent(transform, false);

            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            // Under the test panel, so the numbers stay readable however dark the layers get.
            canvas.sortingOrder = -100;

            return (RectTransform)root.transform;
        }

        private GameObject CreateLayer(int index)
        {
            var layer = new GameObject($"Layer {index}", typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)layer.transform;
            rect.SetParent(_overdrawRoot, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var image = layer.GetComponent<Image>();
            image.color = LayerColor;
            image.raycastTarget = false;

            return layer;
        }
    }
}
