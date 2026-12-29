using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Ribbons of a headband, the ends of a sash, a pony tail: short chains of bones that lag behind the body, fall with gravity
/// and stir a little in the wind. Every bone of a chain looks along its own Z axis at the next one.
/// </summary>
public sealed class ClothTails : MonoBehaviour
{
    [Serializable]
    public struct Tail
    {
        public Transform Root;
        [Tooltip("How strongly the chain wants back to its modelled shape."), Range(10f, 400f)] public float Stiffness;
        [Tooltip("Share of gravity that the chain feels."), Range(0f, 1f)] public float Weight;
        [Tooltip("Wind, metres per second squared."), Range(0f, 8f)] public float Wind;
        [Tooltip("Largest bend of a bone, degrees."), Range(5f, 120f)] public float Limit;
    }

    private struct Link
    {
        public Transform Bone; public Quaternion Rest; public float Length; public Vector3 Tip, Speed;
        public float Stiffness, Weight, Wind, Limit, Phase;
    }

    [SerializeField] private Tail[] _tails = Array.Empty<Tail>();
    private Link[] _links = Array.Empty<Link>(); private bool _placed;

    /// <summary>Used by the fighter builder.</summary>
    public void Setup(Tail[] tails) => _tails = tails;

    private void Awake()
    {
        var links = new List<Link>();
        foreach (Tail t in _tails)
        {
            float length = 0.08f;
            for (Transform b = t.Root; b != null; b = b.childCount > 0 ? b.GetChild(0) : null)
            {
                if (b.childCount > 0) length = b.GetChild(0).localPosition.magnitude;
                links.Add(new Link { Bone = b, Rest = b.localRotation, Length = length, Stiffness = t.Stiffness, Weight = t.Weight, Wind = t.Wind, Limit = t.Limit, Phase = links.Count * 0.37f });
            }
        }
        _links = links.ToArray();
    }

    private void OnEnable() => _placed = false;

    // after the animation has moved the body
    private void LateUpdate()
    {
        float dt = Mathf.Min(Time.deltaTime, 0.04f); if (dt <= 0f) return;
        float scale = transform.lossyScale.y, time = Time.time, drag = Mathf.Exp(-5.5f * dt);
        for (int i = 0; i < _links.Length; i++)
        {
            ref Link l = ref _links[i]; if (l.Bone == null) continue;
            l.Bone.localRotation = l.Rest;
            Vector3 origin = l.Bone.position, forward = l.Bone.forward; float length = l.Length * scale; Vector3 rest = origin + forward * length;
            // the first frame, a new place in the level
            if (!_placed || (l.Tip - origin).sqrMagnitude > length * length * 16f) { l.Tip = rest; l.Speed = Vector3.zero; continue; }

            float gust = Mathf.PerlinNoise(time * 0.9f, l.Phase) - 0.35f, sway = Mathf.PerlinNoise(l.Phase, time * 1.3f) - 0.5f;
            Vector3 force = (rest - l.Tip) * l.Stiffness + Vector3.down * (9.81f * l.Weight) + new Vector3(gust, sway * 0.4f, sway) * l.Wind;
            l.Speed = (l.Speed + force * dt) * drag;
            Vector3 way = l.Tip + l.Speed * dt - origin; if (way.sqrMagnitude < 1e-8f) way = forward;
            way = Vector3.RotateTowards(forward, way.normalized, l.Limit * Mathf.Deg2Rad, 0f) * length;       // cloth does not stretch and does not go through the head
            Vector3 tip = origin + way; l.Speed = Vector3.ClampMagnitude((tip - l.Tip) / dt, 12f); l.Tip = tip;
            l.Bone.rotation = Quaternion.FromToRotation(forward, way) * l.Bone.rotation;
        }
        _placed = true;
    }
}
