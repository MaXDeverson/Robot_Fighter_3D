using UnityEngine;
using UnityEngine.UI;

/// <summary>The look of the ultimate's button: the picture of the fighter's ability, the cooldown over it and a pop when it is ready.</summary>
public sealed class UltimateButton : MonoBehaviour
{
    [SerializeField] private Image _picture;
    [SerializeField] private Image _shade; // radial, empties during the cooldown
    [SerializeField] private Text _seconds;
    [SerializeField] private RectTransform _pop; // grows for a moment when the ultimate is ready

    private PlayerUltimate _ultimate;
    private int _shown = -1;
    private float _popLeft;

    private void OnEnable()
    {
        _popLeft = 0f;
        _pop.localScale = Vector3.one;
    }

    private void Update()
    {
        if (_ultimate == null && !Find()) return;

        float left = _ultimate.CooldownLeft, cooldown = _ultimate.Ability.Cooldown;
        _shade.fillAmount = cooldown > 0f ? left / cooldown : 0f;

        int seconds = Mathf.CeilToInt(left);
        if (seconds != _shown)
        {
            if (seconds == 0 && _shown > 0) _popLeft = 1f;
            _shown = seconds;
            _seconds.text = seconds > 0 ? seconds.ToString() : "";
        }

        if (_popLeft <= 0f) return;
        _popLeft = Mathf.Max(0f, _popLeft - Time.deltaTime * 3f);
        _pop.localScale = Vector3.one * (1f + 0.25f * Mathf.Sin(_popLeft * Mathf.PI));
    }

    private bool Find()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null || !player.TryGetComponent(out _ultimate) || _ultimate.Ability == null)
        {
            _ultimate = null;
            return false;
        }
        if (_ultimate.Ability.Button != null) _picture.sprite = _ultimate.Ability.Button;
        return true;
    }
}
