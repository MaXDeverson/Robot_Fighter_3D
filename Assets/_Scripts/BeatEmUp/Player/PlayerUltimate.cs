using System.Collections;
using UnityEngine;

/// <summary>Starts the ultimate of this fighter on the "Ultimate" input and counts its cooldown.</summary>
[RequireComponent(typeof(PlayerCombat))]
public sealed class PlayerUltimate : MonoBehaviour
{
    public const string InputAction = "Ultimate";

    [SerializeField] private UltimateAbility _ability;

    private PlayerCombat _combat;
    private UnitAnimator _animator;
    private float _readyAt;

    public UltimateAbility Ability => _ability;
    /// <summary>Seconds until the next use, 0 when it is ready.</summary>
    public float CooldownLeft => Mathf.Max(0f, _readyAt - Time.time);

    private void Awake()
    {
        _combat = GetComponent<PlayerCombat>();
        _animator = GetComponentInChildren<UnitAnimator>();
    }

    private void OnEnable()
    {
        InputManager.onInputEvent += OnInputEvent;
    }

    private void OnDisable()
    {
        InputManager.onInputEvent -= OnInputEvent;
    }

    private void OnInputEvent(string action, BUTTONSTATE buttonState)
    {
        if (action == InputAction && buttonState == BUTTONSTATE.PRESS) TryUse();
    }

    public bool TryUse()
    {
        if (_ability == null || CooldownLeft > 0f || !_combat.TryBeginUltimate()) return false;
        _readyAt = Time.time + _ability.Cooldown;
        StartCoroutine(Use());
        return true;
    }

    private IEnumerator Use()
    {
        // the ability moves the fighter, the way travelled inside its animation is dropped
        Animator animator = _animator.animator;
        bool rootMotion = animator.applyRootMotion;
        animator.applyRootMotion = false;

        yield return _ability.Perform(_combat, _animator);
        _combat.EndUltimate();

        // that way still counts while the animation fades out
        yield return null;
        yield return null;
        while (animator.IsInTransition(0)) yield return null;
        animator.applyRootMotion = rootMotion;
    }
}
