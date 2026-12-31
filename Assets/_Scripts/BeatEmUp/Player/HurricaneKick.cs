using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Spins forward with a stretched leg; every enemy the leg touches goes down as from an uppercut.</summary>
[CreateAssetMenu(menuName = "Fight/Ultimate/Hurricane Kick")]
public sealed class HurricaneKick : UltimateAbility
{
    [Header("Move")]
    [SerializeField, Min(0.1f)] private float _duration = 2f;
    [Tooltip("Units per second; walking is 3, running 6.")]
    [SerializeField, Min(0f)] private float _speed = 3f;

    [Header("Hit")]
    [Tooltip("The damage is that of the fighter's first kick times this.")]
    [SerializeField, Min(1)] private int _kickDamageMultiplier = 3;
    [Tooltip("Thickness of the leg.")]
    [SerializeField, Min(0.05f)] private float _legThickness = 0.5f;
    [Tooltip("Reach across the street, both ways together. Common attacks have 2.2, this one takes everybody the leg passes on the screen.")]
    [SerializeField, Min(0.1f)] private float _depth = 3.6f;
    [SerializeField] private string _hitSFX = "HeavyHit";

    [Header("Spin")]
    [SerializeField] private string _trigger = "HurricaneKick";
    [SerializeField] private string _spinSFX = "Whoosh";
    [Tooltip("Turns during the whole move, for the sound. The animator state is sped up so that they fit.")]
    [SerializeField, Min(1)] private int _spins = 7;
    [Tooltip("The effect on the leg, optional.")]
    [SerializeField] private HurricaneEffect _effect;

    public override IEnumerator Perform(PlayerCombat fighter, UnitAnimator animator)
    {
        Transform leg = animator.animator.GetBoneTransform(HumanBodyBones.LeftFoot);
        var struck = new HashSet<GameObject>();
        var attack = new DamageObject(fighter.KickDamage * _kickDamageMultiplier, fighter.gameObject)
        {
            knockDown = true,
            DefenceOverride = true, // cannot be blocked
            hitSFX = _hitSFX,
        };

        animator.SetAnimatorTrigger(_trigger);
        animator.ShowDustEffectJump();
        HurricaneEffect effect = _effect != null ? _effect.Play(fighter.transform, leg) : null;

        float time = 0f;
        int spin = 0;
        while (time < _duration)
        {
            if (time >= spin * _duration / _spins)
            {
                spin++;
                animator.PlaySFX(_spinSFX);
            }

            fighter.MoveForward(_speed);

            // the leg, from the body to the foot
            Vector3 body = fighter.transform.position, foot = leg.position;
            attack.collHeight = foot.y - body.y;
            var center = new Vector3((body.x + foot.x) / 2f, foot.y, body.z);
            var size = new Vector3(Mathf.Abs(foot.x - body.x) + _legThickness, _legThickness, _depth);
            fighter.Strike(center, size, attack, struck);

            yield return new WaitForFixedUpdate();
            time += Time.fixedDeltaTime;
        }

        if (effect != null) effect.End();
        animator.SetAnimatorTrigger("Idle");
        animator.ShowDustEffectLand();
    }
}
