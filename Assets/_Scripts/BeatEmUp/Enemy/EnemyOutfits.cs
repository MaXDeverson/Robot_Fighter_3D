using System.Collections.Generic;
using UnityEngine;

/// <summary>The looks an enemy can appear in: materials of the same body in other colours. EnemyWaveSystem deals them out when a level starts.</summary>
public class EnemyOutfits : MonoBehaviour
{
    [SerializeField] private Renderer _body;
    [Tooltip("One of them is worn, the painted one is in the list too")]
    [SerializeField] private Material[] _outfits;

    /// <summary>Random looks for all waves. Enemies of the same kind get their looks in turn, so that those of one wave differ as long as there are enough of them.</summary>
    public static void Deal(EnemyWave[] waves)
    {
        var next = new Dictionary<Material, int>(); // by the first look: it is the same for all enemies of a kind
        foreach (EnemyWave wave in waves)
        {
            next.Clear();
            foreach (GameObject enemy in wave.EnemyList)
            {
                if (enemy == null || !enemy.TryGetComponent(out EnemyOutfits o) || o._body == null || o._outfits == null || o._outfits.Length == 0) continue;
                Material kind = o._outfits[0];
                if (!next.TryGetValue(kind, out int look)) look = Random.Range(0, o._outfits.Length);
                o._body.sharedMaterial = o._outfits[look % o._outfits.Length];
                next[kind] = look + 1;
            }
        }
    }

#if UNITY_EDITOR
    public void Setup(Renderer body, Material[] outfits) { _body = body; _outfits = outfits; }
#endif
}
