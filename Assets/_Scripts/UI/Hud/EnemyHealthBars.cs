using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Small slanted health bars over the heads of the enemies. A bar appears together with its enemy (its health system reports
/// itself on start) and goes away with it.
/// </summary>
[DefaultExecutionOrder(200)] // after the CinemachineBrain (100), or the bars trail the enemies by a frame
public sealed class EnemyHealthBars : MonoBehaviour
{
    private sealed class Bar
    {
        public RectTransform Root;
        public Image Fill, Lag;
        public Text Name;
        public GameObject Unit;
        public Collider Body;
        public float Health, Shown;
        public float HideAt, NameUntil;
    }

    [Tooltip("Inactive example bar; copied for every enemy. Children: Lag, Fill, Name.")]
    [SerializeField] private RectTransform _template;
    [SerializeField] private float _heightOverHead = 0.35f;
    [Tooltip("The name is shown for this time after a hit, so that the names of a crowd do not cover each other.")]
    [SerializeField, Min(0f)] private float _nameTime = 1.2f;
    [SerializeField] private Color _high = new Color(1f, 0.85f, 0.12f);
    [SerializeField] private Color _low = new Color(1f, 0.2f, 0.25f);

    private readonly List<Bar> _active = new List<Bar>();
    private readonly Stack<Bar> _free = new Stack<Bar>();
    private RectTransform _rect;
    private Camera _camera;
    private float _fullWidth;

    private void Awake()
    {
        _rect = (RectTransform)transform;
        _fullWidth = ((RectTransform)_template.Find("Fill")).sizeDelta.x;
        _template.gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        HealthSystem.onHealthChange += OnHealthChange;
    }

    private void OnDisable()
    {
        HealthSystem.onHealthChange -= OnHealthChange;
    }

    private void OnHealthChange(float percentage, GameObject unit)
    {
        if (!unit.CompareTag("Enemy")) return;

        Bar bar = null;
        foreach (Bar b in _active) if (b.Unit == unit) { bar = b; break; }
        if (bar == null)
        {
            if (percentage <= 0f) return;
            bar = Take(unit);
            bar.Shown = bar.Health = percentage;
            bar.NameUntil = 0f;
        }

        if (percentage < bar.Health) bar.NameUntil = Time.time + _nameTime;
        bar.Health = percentage;
        bar.Fill.color = Color.Lerp(_low, _high, Mathf.InverseLerp(0.25f, 0.55f, percentage));
        SetWidth(bar.Fill, percentage);
        bar.HideAt = percentage <= 0f ? Time.time + 0.4f : float.MaxValue;
    }

    private Bar Take(GameObject unit)
    {
        Bar bar;
        if (_free.Count > 0) bar = _free.Pop();
        else
        {
            RectTransform root = Instantiate(_template, _rect);
            bar = new Bar { Root = root, Fill = root.Find("Fill").GetComponent<Image>(), Lag = root.Find("Lag").GetComponent<Image>(), Name = root.Find("Name").GetComponent<Text>() };
        }

        bar.Unit = unit;
        bar.Body = unit.GetComponent<Collider>();
        bar.Name.text = unit.TryGetComponent(out EnemyActions enemy) ? enemy.enemyName : string.Empty;
        _active.Add(bar);
        return bar;
    }

    private void LateUpdate()
    {
        if (_active.Count == 0) return;
        if (_camera == null) _camera = Camera.main;
        if (_camera == null) return;

        for (int i = _active.Count - 1; i >= 0; i--)
        {
            Bar bar = _active[i];
            if (bar.Unit == null || Time.time > bar.HideAt)
            {
                bar.Root.gameObject.SetActive(false);
                bar.Unit = null;
                bar.Body = null;
                _active.RemoveAt(i);
                _free.Push(bar);
                continue;
            }

            Vector3 head = bar.Unit.transform.position;
            head.y = (bar.Body != null ? bar.Body.bounds.max.y : head.y + 2f) + _heightOverHead;
            Vector3 view = _camera.WorldToViewportPoint(head);
            view.y = Mathf.Min(view.y, 0.93f);
            bool visible = bar.Unit.activeInHierarchy && view.z > 0f && view.x > -0.1f && view.x < 1.1f;
            if (bar.Root.gameObject.activeSelf != visible) bar.Root.gameObject.SetActive(visible);
            if (!visible) continue;
            bool named = Time.time < bar.NameUntil;
            if (bar.Name.enabled != named) bar.Name.enabled = named;

            Vector2 screen = _camera.ViewportToScreenPoint(view);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_rect, screen, null, out Vector2 place);
            bar.Root.localPosition = place;
            if (bar.Shown > bar.Health)
            {
                bar.Shown = Mathf.MoveTowards(bar.Shown, bar.Health, Time.deltaTime * 0.7f);
                SetWidth(bar.Lag, bar.Shown);
            }
            else if (bar.Shown < bar.Health)
            {
                bar.Shown = bar.Health;
                SetWidth(bar.Lag, bar.Shown);
            }
        }
    }

    private void SetWidth(Image image, float part)
    {
        image.rectTransform.sizeDelta = new Vector2(_fullWidth * Mathf.Clamp01(part), image.rectTransform.sizeDelta.y);
        image.enabled = part > 0.02f;
    }
}
