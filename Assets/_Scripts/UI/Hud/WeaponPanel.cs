using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The weapon in the hands of the player, at the bottom of the fight HUD: its picture, name and damage, and a dot for every use.
/// A dot fades out when its use is spent. The panel is there only while the player holds a weapon.
/// </summary>
public sealed class WeaponPanel : MonoBehaviour
{
    [SerializeField] private CanvasGroup _group;
    [SerializeField] private RectTransform _plate; // slides in from below
    [SerializeField] private Image _icon;
    [SerializeField] private Text _name;
    [SerializeField] private Text _damage;
    [SerializeField] private Image _dot; // the first one, the others are copies of it
    [SerializeField] private Color _ready = Color.yellow, _spent = Color.gray;
    [SerializeField] private float _dotStep = 30f;
    [SerializeField] private float _slide = 40f;
    [Tooltip("Canvas units the joystick and the buttons take at the sides: on a narrow screen the panel shrinks to fit between them.")]
    [SerializeField] private float _takenWidth = 1130f;

    private readonly List<Image> _dots = new List<Image>();
    private readonly List<float> _fades = new List<float>(); // 1 is ready, 0 is spent
    private PlayerCombat _player;
    private Weapon _weapon;
    private RectTransform _area;
    private float _shown;

    private void Awake()
    {
        _area = (RectTransform)transform.parent;
        _dots.Add(_dot);
        _fades.Add(1f);
        Pose();
    }

    private void Update()
    {
        if (_player == null && !Find()) return;

        Weapon weapon = _player.GetCurrentWeapon();
        if (weapon != null && weapon != _weapon) Show(weapon);

        float target = weapon != null ? 1f : 0f;
        if (_shown == 0f && target == 0f) return;

        _shown = Mathf.MoveTowards(_shown, target, Time.deltaTime * 6f);
        Pose();
        FadeDots();
        if (_shown == 0f) _weapon = null;
    }

    private bool Find()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        return player != null && player.TryGetComponent(out _player);
    }

    private void Show(Weapon weapon)
    {
        _weapon = weapon;
        _icon.sprite = weapon.icon;
        _icon.enabled = weapon.icon != null;
        _name.text = weapon.weaponName.ToUpperInvariant();
        _damage.text = weapon.damageObject.damage.ToString();

        while (_dots.Count < weapon.FullUses)
        {
            Image dot = Instantiate(_dot, _dot.transform.parent);
            dot.rectTransform.anchoredPosition = _dot.rectTransform.anchoredPosition + new Vector2(_dotStep * _dots.Count, 0f);
            _dots.Add(dot);
            _fades.Add(1f);
        }
        for (int i = 0; i < _dots.Count; i++)
        {
            _dots[i].gameObject.SetActive(i < weapon.FullUses);
            Paint(i, i < weapon.timesToUse ? 1f : 0f);
        }
    }

    private void FadeDots()
    {
        for (int i = _weapon.timesToUse; i < _weapon.FullUses; i++)
            if (_fades[i] > 0f) Paint(i, Mathf.Max(0f, _fades[i] - Time.deltaTime * 2.5f));
    }

    private void Paint(int dot, float fade)
    {
        _fades[dot] = fade;
        _dots[dot].color = Color.Lerp(_spent, _ready, fade);
        _dots[dot].rectTransform.localScale = Vector3.one * (1f + 0.6f * Mathf.Sin(fade * Mathf.PI)); // swells while it goes out
    }

    private void Pose()
    {
        _group.alpha = _shown;
        _plate.anchoredPosition = new Vector2(0f, (_shown - 1f) * _slide);
        float room = (_area.rect.width - _takenWidth) / _plate.rect.width;
        _plate.localScale = Vector3.one * Mathf.Clamp(room, 0.6f, 1f);
    }
}
