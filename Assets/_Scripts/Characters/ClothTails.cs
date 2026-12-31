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
        [Tooltip("Share of gravity that the chain feels. Above 1 the cloth is heavy: it flies less when the fighter runs."), Range(0f, 3f)] public float Weight;
        [Tooltip("Wind, metres per second squared."), Range(0f, 8f)] public float Wind;
        [Tooltip("Largest bend of a bone, degrees."), Range(5f, 120f)] public float Limit;
        [Tooltip("Share of the movement of the body that the chain takes over at once. Heavy cloth: 0.6, it does not fly up in jumps and stops."), Range(0f, 0.95f)] public float Follow;
    }

    /// <summary>A round part of the body that the cloth lies on: a ball or a capsule.</summary>
    [Serializable]
    public struct Ball
    {
        public Transform Bone;
        [Tooltip("Centre in the space of the bone.")] public Vector3 Centre;
        [Tooltip("From the centre to one end, in the space of the bone: a wide part such as the shoulders. Zero: a ball.")] public Vector3 Half;
        [Tooltip("Metres, before the scale of the fighter.")] public float Radius;
        [Tooltip("Where the chest looks, in the space of the bone. The cloth never slips to that side of the ball, between the neck and the hood. Zero: the ball pushes to all sides.")] public Vector3 Front;
    }

    private struct Link
    {
        public Transform Bone; public Quaternion Rest; public float Length; public Vector3 Origin, Tip, Speed;
        public float Stiffness, Weight, Wind, Limit, Follow, Phase;
    }

    [SerializeField] private Tail[] _tails = Array.Empty<Tail>();
    [SerializeField, Tooltip("Head, hood, back. Without them wide bends go through the body.")] private Ball[] _body = Array.Empty<Ball>();
    private Link[] _links; private bool _placed;

    /// <summary>Used by the fighter builder.</summary>
    public void Setup(Tail[] tails) => _tails = tails;

    private void Build()
    {
        var links = new List<Link>();
        foreach (Tail t in _tails)
        {
            float length = 0.08f;
            for (Transform b = t.Root; b != null; b = b.childCount > 0 ? b.GetChild(0) : null)
            {
                if (b.childCount > 0) length = b.GetChild(0).localPosition.magnitude;
                links.Add(new Link { Bone = b, Rest = b.localRotation, Length = length, Stiffness = t.Stiffness, Weight = t.Weight, Wind = t.Wind, Limit = t.Limit, Follow = t.Follow, Phase = links.Count * 0.37f });
            }
        }
        _links = links.ToArray();
    }

    private void OnEnable() => _placed = false;

    // after the animation has moved the body
    private void LateUpdate()
    {
        float dt = Mathf.Min(Time.deltaTime, 0.04f); if (dt > 0f) Simulate(dt, Time.time);
    }

    /// <summary>One step of the cloth. Editor tools call it to see the ribbons without Play mode.</summary>
    public void Simulate(float dt, float time)
    {
        if (_links == null) Build();
        float scale = transform.lossyScale.y, drag = Mathf.Exp(-5.5f * dt);
        for (int i = 0; i < _links.Length; i++)
        {
            ref Link l = ref _links[i]; if (l.Bone == null) continue;
            l.Bone.localRotation = l.Rest;
            Vector3 origin = l.Bone.position, forward = l.Bone.forward; float length = l.Length * scale; Vector3 rest = origin + forward * length;
            l.Tip += (origin - l.Origin) * l.Follow; l.Origin = origin;
            // the first frame, a new place in the level
            if (!_placed || (l.Tip - origin).sqrMagnitude > length * length * 16f) { l.Tip = rest; l.Speed = Vector3.zero; continue; }

            float gust = Mathf.PerlinNoise(time * 0.9f, l.Phase) - 0.35f, sway = Mathf.PerlinNoise(l.Phase, time * 1.3f) - 0.5f;
            Vector3 force = (rest - l.Tip) * l.Stiffness + Vector3.down * (9.81f * l.Weight) + new Vector3(gust, sway * 0.4f, sway) * l.Wind;
            l.Speed = (l.Speed + force * dt) * drag;
            Vector3 way = l.Tip + l.Speed * dt - origin; if (way.sqrMagnitude < 1e-8f) way = forward;
            way = Vector3.RotateTowards(forward, way.normalized, l.Limit * Mathf.Deg2Rad, 0f) * length;       // cloth does not stretch and does not go through the head
            Vector3 tip = OutOfBody(origin, origin + way, length, scale); way = tip - origin; l.Speed = Vector3.ClampMagnitude((tip - l.Tip) / dt, 12f); l.Tip = tip;
            l.Bone.rotation = Quaternion.FromToRotation(forward, way) * l.Bone.rotation;
        }
        _placed = true;
    }

    private Vector3 OutOfBody(Vector3 origin, Vector3 tip, float length, float scale)
    {
        // twice, because one ball can push the cloth into the next one
        for (int n = 0; n < _body.Length * 2; n++)
        {
            ref Ball ball = ref _body[n % _body.Length]; if (ball.Bone == null) continue;
            Vector3 centre = ball.Bone.TransformPoint(ball.Centre), off = tip - centre, front = ball.Bone.TransformDirection(ball.Front); float radius = ball.Radius * scale;
            Vector3 half = ball.Bone.TransformVector(ball.Half); if (half.sqrMagnitude > 1e-8f) { half *= Mathf.Clamp(Vector3.Dot(off, half) / half.sqrMagnitude, -1f, 1f); centre += half; off -= half; }
            float ahead = Vector3.Dot(off, front);
            if (ahead > 0f)
            {
                // in front of the ball: back over the side that the chain comes from
                off -= front * ahead; Vector3 side = origin - centre; side = (side - front * Vector3.Dot(side, front)).normalized;
                float below = Vector3.Dot(off, side); if (below < 0f) off -= side * below; if (off.sqrMagnitude < 1e-6f) off = side * 0.001f;
                if (below >= radius) continue;
            }
            if (off.sqrMagnitude >= radius * radius || off.sqrMagnitude < 1e-8f) continue;
            tip = centre + off.normalized * radius; Vector3 way = tip - origin; if (way.sqrMagnitude > 1e-8f) tip = origin + way.normalized * length;
        }
        return tip;
    }
}
