using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// "27 HITS": counts the player's hits in a row. The row ends when nothing was hit for a while or when the player is hit.
/// Listens to <see cref="HealthSystem.onHealthChange"/> only, so nothing in the combat code has to know about it.
/// </summary>
public sealed class ComboCounter : MonoBehaviour
{
    [SerializeField] private RectTransform _content;
    [SerializeField] private CanvasGroup _group;
    [SerializeField] private Image[] _digits; // units first
    [SerializeField] private Sprite[] _digitSprites; // 0..9
    [Tooltip("Seconds without a hit after which the row is over.")]
    [SerializeField, Min(0.1f)] private float _timeout = 2.2f;
    [Tooltip("The counter is shown from this number of hits on.")]
    [SerializeField, Min(1)] private int _showFrom = 2;
    [SerializeField] private float _digitWidth = 92f;

    private readonly Dictionary<GameObject, float> _health = new Dictionary<GameObject, float>();
    private float _playerHealth = 1f;
    private int _hits;
    private float _lastHit;
    private float _punch;

    private void OnEnable()
    {
        HealthSystem.onHealthChange += OnHealthChange;
        _group.alpha = 0f;
    }

    private void OnDisable()
    {
        HealthSystem.onHealthChange -= OnHealthChange;
    }

    private void OnHealthChange(float percentage, GameObject unit)
    {
        if (unit.CompareTag("Player"))
        {
            if (percentage < _playerHealth) _hits = 0;
            _playerHealth = percentage;
            return;
        }

        if (!unit.CompareTag("Enemy")) return;

        bool hit = percentage < (_health.TryGetValue(unit, out float before) ? before : 1f);
        if (percentage <= 0f) _health.Remove(unit);
        else _health[unit] = percentage;
        if (!hit) return;

        _hits++;
        _lastHit = Time.time;
        if (_hits < _showFrom) return;
        _punch = 1f;
        Show(_hits);
    }

    private void Update()
    {
        if (_hits > 0 && Time.time - _lastHit > _timeout) _hits = 0;

        bool visible = _hits >= _showFrom;
        if (!visible && _group.alpha <= 0f) return;

        // the last number stays readable while it fades away
        _group.alpha = visible ? 1f : Mathf.MoveTowards(_group.alpha, 0f, Time.deltaTime * 4f);
        _punch = Mathf.MoveTowards(_punch, 0f, Time.deltaTime * 6f);
        _content.localScale = Vector3.one * (1f + 0.35f * _punch * _punch);
    }

    private void Show(int number)
    {
        number = Mathf.Min(number, 999);
        int used = number >= 100 ? 3 : number >= 10 ? 2 : 1;
        for (int i = 0; i < _digits.Length; i++)
        {
            bool on = i < used;
            if (_digits[i].gameObject.activeSelf != on) _digits[i].gameObject.SetActive(on);
            if (!on) continue;
            _digits[i].sprite = _digitSprites[number % 10];
            _digits[i].rectTransform.anchoredPosition = new Vector2(-i * _digitWidth, 0f);
            number /= 10;
        }
    }
}
