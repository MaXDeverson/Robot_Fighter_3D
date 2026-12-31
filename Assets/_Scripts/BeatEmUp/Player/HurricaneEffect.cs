using UnityEngine;

/// <summary>
/// The effect on the leg during the Hurricane Kick: a short swoosh behind the foot and sparks.
/// Built by NeonEffects (Tools > Neon Stages > Rebuild the hurricane effect).
/// </summary>
public sealed class HurricaneEffect : MonoBehaviour
{
    [Tooltip("Turns with the leg; its front edge is at local +Z.")]
    [SerializeField] private Transform _swoosh;
    [SerializeField] private ParticleSystem[] _particles;
    [SerializeField, Min(0.01f)] private float _fadeTime = 0.18f;

    private Transform _leg;
    private float _size;
    private bool _ending;

    /// <summary>Puts a copy of this effect around the fighter.</summary>
    public HurricaneEffect Play(Transform fighter, Transform leg)
    {
        HurricaneEffect effect = Instantiate(this, fighter.position, Quaternion.identity, fighter);
        effect._leg = leg;
        effect.Follow();
        return effect;
    }

    /// <summary>The swoosh shrinks away, the particles in the air live out their time.</summary>
    public void End()
    {
        if (_ending) return;
        _ending = true;
        foreach (ParticleSystem particles in _particles) particles.Stop(false, ParticleSystemStopBehavior.StopEmitting);
        Destroy(gameObject, 1f);
    }

    private void LateUpdate()
    {
        Follow();
    }

    private void Follow()
    {
        _size = Mathf.MoveTowards(_size, _ending ? 0f : 1f, Time.deltaTime / _fadeTime);

        if (_leg != null)
        {
            Vector3 leg = _leg.position - transform.position;
            _swoosh.localPosition = new Vector3(0f, leg.y, 0f);
            _swoosh.rotation = Quaternion.Euler(0f, Mathf.Atan2(leg.x, leg.z) * Mathf.Rad2Deg, 0f);
        }
        _swoosh.localScale = new Vector3(_size, _size, _size);
    }
}
