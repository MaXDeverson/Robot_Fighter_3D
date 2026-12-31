using System.Collections;
using UnityEngine;

/// <summary>
/// The ultimate of a fighter: an asset that is set on <see cref="PlayerUltimate"/> of the fighter's prefab.
/// A new ultimate is a new subclass, or another asset of an existing one with other numbers.
/// The asset is shared, so everything that changes during a use belongs into <see cref="Perform"/>, not into fields.
/// </summary>
public abstract class UltimateAbility : ScriptableObject
{
    [SerializeField] private string _title = "";
    [Tooltip("The picture of the button on the touch screen.")]
    [SerializeField] private Sprite _button;
    [Tooltip("Seconds from one use to the next.")]
    [SerializeField, Min(0f)] private float _cooldown = 20f;

    public string Title => _title;
    public Sprite Button => _button;
    public float Cooldown => _cooldown;

    /// <summary>The move itself. The fighter is in the state ULTIMATE until this ends: no control, cannot be hit.</summary>
    public abstract IEnumerator Perform(PlayerCombat fighter, UnitAnimator animator);
}
