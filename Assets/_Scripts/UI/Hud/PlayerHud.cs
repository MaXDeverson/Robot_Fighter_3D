using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The parts of the player's panel that <see cref="UIHUDHealthBar"/> does not know: health in numbers, the red trail behind the
/// bar, and the progress of the level: how many enemies are down and which waves are over.
/// </summary>
public sealed class PlayerHud : MonoBehaviour
{
    [Header("Health")]
    [SerializeField] private Slider _health;
    [SerializeField] private RectTransform _trail; // stretched like the fill of the slider
    [SerializeField] private Text _healthText;

    [Header("Level")]
    [SerializeField] private Text _progressText;
    [SerializeField] private Image[] _waves;
    [SerializeField] private Sprite _waveDone, _waveAhead;

    private EnemyWaveSystem _system;
    private int _total;
    private int _shownLeft = -1, _shownWave = -1;
    private float _trailValue = 1f;

    private void OnEnable()
    {
        HealthSystem.onHealthChange += OnHealthChange;
    }

    private void OnDisable()
    {
        HealthSystem.onHealthChange -= OnHealthChange;
    }

    private void Start()
    {
        Manager manager = Manager.instance;
        if (manager != null && General.CurrentLevel < manager.levels.Length)
            _system = manager.levels[General.CurrentLevel].GetComponentInChildren<EnemyWaveSystem>(true);

        if (_system != null) _total = Left();
        for (int i = 0; i < _waves.Length; i++)
            _waves[i].gameObject.SetActive(_system != null && i < _system.EnemyWaves.Length);

        // the player may have reported the health before this panel was shown
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null) OnHealthChange(1f, player);
    }

    private void OnHealthChange(float percentage, GameObject unit)
    {
        if (!unit.CompareTag("Player") || !unit.TryGetComponent(out HealthSystem health)) return;
        _healthText.text = health.CurrentHp + " / " + health.MaxHp;
    }

    private void Update()
    {
        float value = _health.normalizedValue;
        if (!Mathf.Approximately(_trailValue, value))
        {
            _trailValue = _trailValue < value ? value : Mathf.MoveTowards(_trailValue, value, Time.deltaTime * 0.45f);
            _trail.anchorMax = new Vector2(_trailValue, 1f);
        }

        if (_system == null) return;
        int left = Left(), wave = _system.currentWave;
        if (left == _shownLeft && wave == _shownWave) return;

        _shownLeft = left;
        _shownWave = wave;
        _progressText.text = (_total > 0 ? Mathf.RoundToInt(100f * (_total - left) / _total) : 100) + "%";
        for (int i = 0; i < _waves.Length; i++)
            _waves[i].sprite = i < wave ? _waveDone : _waveAhead;
    }

    private int Left()
    {
        int left = 0;
        foreach (EnemyWave wave in _system.EnemyWaves) left += wave.EnemyList.Count;
        return left;
    }
}
