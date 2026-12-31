using System;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
using static Unity.Mathematics.math;
using Random = Unity.Mathematics.Random;

// Offline renderer for the painted pictures of the game (arenas, key art, portraits). It follows the light the way it really
// travels, so neon spreads over bricks and wet metal. Runs in the editor only: the phone gets plain pictures.
// Space of the studio: x to the right of the picture, y up, z towards the viewer, metres, linear colours.
namespace Studio
{
    public struct Tri { public float3 A, U, V; }
    public struct Skin { public float3 Na, Nb, Nc; public float2 Ta, Tb, Tc; public int Surf; }
    public struct Node { public float3 Min; public int First; public float3 Max; public int Count; }
    public struct Pic { public int At, W, H; }

    public enum Pattern { Plain, Brick, Concrete, Plaster, Paint, Planks, Tiles, Windows, Shelves, Picture, Fighter, Asphalt, Cloth, Roof }

    public struct Surface
    {
        public Pattern Kind; public float3 A, B, Glow; public float Rough, Metal, Spec, Scale, Wear, Bump, See; public float4 P;
        public int Tex, TexN, TexM, Print, Prints, Lamp;
    }

    /// <summary>A picture painted on a surface (graffiti, lettering). Rect = left, bottom, width, height in the metres of the surface.</summary>
    public struct Print { public int Tex; public float4 Rect; public float Wear, Glow; }

    public enum LampKind { Rect, Line, Spot, Sun }
    public struct Lamp { public LampKind Kind; public float3 P, U, V, N, Power; public float Size, Cone, Weight; }

    public struct Sky { public float3 Top, Side, Low, Front; }

    /// <summary>Eye and picture rectangle. Slit 1 looks straight ahead in every column (pictures that repeat sideways).</summary>
    public struct View { public float3 Eye, Corner, Right, Up; public float Slit, Near; }

    [BurstCompile(CompileSynchronously = true, DisableSafetyChecks = true, FloatMode = FloatMode.Fast)]
    public struct GrowTree : IJob
    {
        [ReadOnly] public NativeArray<float3> Lo, Hi; public NativeArray<int> Order; public NativeArray<Node> Nodes; public NativeArray<int> Used;

        public void Execute()
        {
            for (int i = 0; i < Order.Length; i++) Order[i] = i;
            Nodes[0] = Around(0, Order.Length); int used = 1; var todo = new NativeArray<int>(256, Allocator.Temp); int top = 0; todo[top++] = 0;
            const int bins = 14; var lo = new NativeArray<float3>(bins, Allocator.Temp); var hi = new NativeArray<float3>(bins, Allocator.Temp); var num = new NativeArray<int>(bins, Allocator.Temp); var right = new NativeArray<float>(bins, Allocator.Temp);
            while (top > 0)
            {
                int at = todo[--top]; Node n = Nodes[at]; if (n.Count <= 3) continue;
                float3 cl = 1e30f, ch = -1e30f; for (int i = n.First; i < n.First + n.Count; i++) { float3 c = Lo[Order[i]] + Hi[Order[i]]; cl = min(cl, c); ch = max(ch, c); }
                float best = n.Count * Area(n.Min, n.Max); int axis = -1, cut = 0;
                for (int a = 0; a < 3; a++)
                {
                    float w = ch[a] - cl[a]; if (w < 1e-7f) continue; for (int b = 0; b < bins; b++) { lo[b] = 1e30f; hi[b] = -1e30f; num[b] = 0; }
                    for (int i = n.First; i < n.First + n.Count; i++) { int k = Order[i], b = min(bins - 1, (int)((Lo[k][a] + Hi[k][a] - cl[a]) / w * bins)); lo[b] = min(lo[b], Lo[k]); hi[b] = max(hi[b], Hi[k]); num[b]++; }
                    float3 l = 1e30f, h = -1e30f; int m = 0; for (int b = bins - 1; b > 0; b--) { l = min(l, lo[b]); h = max(h, hi[b]); m += num[b]; right[b] = m == 0 ? 0 : m * Area(l, h); }
                    l = 1e30f; h = -1e30f; m = 0; for (int b = 0; b < bins - 1; b++) { l = min(l, lo[b]); h = max(h, hi[b]); m += num[b]; if (m == 0 || m == n.Count) continue; float cost = m * Area(l, h) + right[b + 1] + 0.6f * Area(n.Min, n.Max); if (cost < best) { best = cost; axis = a; cut = b; } }
                }
                int mid; if (axis < 0) { if (n.Count <= 8) continue; mid = n.First + n.Count / 2; }
                else
                {
                    float w = ch[axis] - cl[axis]; int i = n.First, j = n.First + n.Count - 1;
                    while (i <= j) { int k = Order[i], b = min(bins - 1, (int)((Lo[k][axis] + Hi[k][axis] - cl[axis]) / w * bins)); if (b <= cut) i++; else { int t = Order[j]; Order[j] = k; Order[i] = t; j--; } }
                    mid = i; if (mid == n.First || mid == n.First + n.Count) { if (n.Count <= 8) continue; mid = n.First + n.Count / 2; }
                }
                Nodes[used] = Around(n.First, mid - n.First); Nodes[used + 1] = Around(mid, n.First + n.Count - mid); n.First = used; n.Count = 0; Nodes[at] = n; todo[top++] = used; todo[top++] = used + 1; used += 2;
            }
            Used[0] = used;
        }

        private Node Around(int first, int count) { var n = new Node { Min = 1e30f, Max = -1e30f, First = first, Count = count }; for (int i = first; i < first + count; i++) { n.Min = min(n.Min, Lo[Order[i]]); n.Max = max(n.Max, Hi[Order[i]]); } return n; }
        private static float Area(float3 a, float3 b) { float3 e = max(b - a, 0); return e.x * e.y + e.y * e.z + e.z * e.x; }
    }

    [BurstCompile(CompileSynchronously = true, DisableSafetyChecks = true, FloatMode = FloatMode.Fast)]
    public struct Trace : IJobParallelFor
    {
        [ReadOnly] public NativeArray<Tri> Tris; [ReadOnly] public NativeArray<Skin> Skins; [ReadOnly] public NativeArray<Node> Nodes; [ReadOnly] public NativeArray<Surface> Surfs; [ReadOnly] public NativeArray<Lamp> Lamps; [ReadOnly] public NativeArray<Print> Prints;
        [ReadOnly] public NativeArray<Color32> Pixels; [ReadOnly] public NativeArray<Pic> Pics;
        public View View; public Sky Sky; public int W, H, Samples, Depth; public uint Seed; public float Fine;
        [WriteOnly] public NativeArray<float4> Light, Base, Normal, Glow;   // light without colour + its noise, colour + coverage, normal + depth, own light

        public void Execute(int i)
        {
            int x = i % W, y = i / W; var r = new Random((Mix((uint)x * 1973u + (uint)y * 9277u + Seed * 26699u) | 1u)); float2 j0 = r.NextFloat2(), j1 = r.NextFloat2(), j2 = r.NextFloat2(); float j3 = r.NextFloat();
            float3 li = 0, al = 0, no = 0, gl = 0; float de = 0, m1 = 0, m2 = 0; int seen = 0;
            for (int s = 0; s < Samples; s++)
            {
                float2 a = frac(j0 + s * float2(0.7548777f, 0.5698403f)); a = float2(Tent(a.x), Tent(a.y)) * 0.85f + 0.5f; float2 b = frac(j1 + s * float2(0.8191725f, 0.6710436f)), c = frac(j2 + s * float2(0.7548777f, 0.5698403f)); float pick = frac(j3 + s * 0.6180340f);
                float3 p = View.Corner + View.Right * ((x + a.x) / W) + View.Up * ((y + a.y) / H), e = View.Eye; e.x = lerp(e.x, p.x, View.Slit); float3 d = normalize(p - e);
                if (!Path(e + d * View.Near, d, ref r, pick, b, c, out float3 l, out float3 k, out float3 n, out float3 g, out float t)) continue;
                l = min(l / max(k, 0.035f), 24f); seen++; li += l; al += k; no += n; gl += min(g, 60f); de += t + View.Near; float q = dot(l, float3(0.3f, 0.59f, 0.11f)); m1 += q; m2 += q * q;
            }
            if (seen == 0) { Light[i] = 0; Base[i] = 0; Normal[i] = float4(0, 0, 1, 1e4f); Glow[i] = 0; return; }
            float f = 1f / seen; m1 *= f; m2 *= f; Light[i] = float4(li * f, max(0, m2 - m1 * m1) * f); Base[i] = float4(al * f, seen / (float)Samples); Normal[i] = float4(normalizesafe(no, float3(0, 0, 1)), de * f); Glow[i] = float4(gl * f, 0);
        }

        private static float Tent(float u) { return u < 0.5f ? sqrt(2 * u) - 1 : 1 - sqrt(2 - 2 * u); }
        private static uint Mix(uint h) { h ^= h >> 16; h *= 0x7feb352du; h ^= h >> 15; h *= 0x846ca68bu; h ^= h >> 16; return h; }

        // ------------------------------------------------------------------------------------------------ light

        private bool Path(float3 o, float3 d, ref Random r, float pick, float2 lampAt, float2 bounceAt, out float3 light, out float3 color, out float3 normal, out float3 glow, out float dist)
        {
            light = 0; color = 0; normal = float3(0, 0, 1); glow = 0; dist = 0; float3 left = 1; bool mirror = true;
            for (int k = 0; k <= Depth; k++)
            {
                if (!Hit(o, d, 1e6f, ref r, out float t, out int tri, out float2 bc)) { if (k == 0) return false; light += left * SkyAt(d); break; }
                float3 p = o + d * t; Look q = LookAt(tri, bc, p, d, out float3 ng, out float3 n);
                if (k == 0) { color = lerp(q.C, 1, q.Metal * 0.3f); normal = n; dist = t; glow = q.Glow; } else if (mirror || q.Lamp == 0) light += left * min(q.Glow, 20f);
                if (k == Depth) break;
                float3 v = -d; float nv = max(0.02f, dot(n, v)), a = max(0.03f, q.Rough * q.Rough); float3 f0 = lerp(0.045f * q.Spec, q.C, q.Metal), body = q.C * (1 - q.Metal); o = p + ng * 0.0006f; bool smooth = Surfs[Skins[tri].Surf].Kind == Pattern.Fighter; float3 lit = smooth ? Swollen(tri, bc, p, d) + n * 0.0006f : o;

                // light that comes straight from a lamp
                if (Lamps.Length > 0)
                {
                    float sum = 0, own = 0; int l = -1; float u = k == 0 ? pick : r.NextFloat();
                    for (int m = 0; m < Lamps.Length; m++) { float w = Weigh(Lamps[m], p, n); if (w <= 0) continue; sum += w; float c = w / sum; if (u < c) { l = m; own = w; u /= c; } else u = (u - c) / (1 - c); u = min(u, 0.999999f); }
                    if (l >= 0)
                    {
                        float2 z = k == 0 ? lampAt : r.NextFloat2(); if (Shine(Lamps[l], p, z, ref r, out float3 w, out float far, out float3 e))
                        {
                            float nl = dot(n, w); if (nl > 0 && (smooth || dot(ng, w) > 0))
                            {
                                float3 h = normalize(v + w); float nh = max(0, dot(n, h)), vh = max(0, dot(v, h)); float3 f = f0 + (1 - f0) * Pow5(1 - vh); float3 spec = q.Rough < 0.2f ? 0 : f * (Ggx(nh, a) * Smith(nl, nv, a));
                                float3 add = left * e * nl * (sum / own) * (body * (1 - f) / PI + spec); if (cmax(add) > 1e-5f && !Blocked(lit, w, far - 0.004f, ref r)) light += k == 0 ? add : min(add, 6f);
                            }
                        }
                    }
                }

                // the next leg of the way
                float3 fr = f0 + (1 - f0) * Pow5(1 - nv); float ps = clamp(cmax(fr) / (cmax(fr) + cmax(body) + 1e-4f), 0.06f, 0.94f); if (q.Metal > 0.95f) ps = 1; float2 y = k == 0 ? bounceAt : r.NextFloat2(); float3x3 fm = Frame(n);
                if (r.NextFloat() < ps)
                {
                    float phi = 2 * PI * y.x, ct = sqrt((1 - y.y) / (1 + (a * a - 1) * y.y)), st = sqrt(max(0, 1 - ct * ct)); float3 h = mul(fm, float3(st * cos(phi), st * sin(phi), ct)); d = reflect(d, h); float nl = dot(n, d); if (nl <= 0 || dot(ng, d) <= 0) break;
                    float vh = max(0.02f, dot(v, h)), nh = max(0.02f, dot(n, h)); left *= min((f0 + (1 - f0) * Pow5(1 - vh)) * (Smith(nl, nv, a) * 4 * nl * vh / nh), 1.4f) / ps; mirror = q.Rough < 0.2f;
                }
                else { float phi = 2 * PI * y.x, rr = sqrt(y.y); d = mul(fm, float3(rr * cos(phi), rr * sin(phi), sqrt(max(0, 1 - y.y)))); if (dot(ng, d) <= 0) break; left *= body * (1 - fr) / (1 - ps); mirror = false; }
                if (k > 1) { float go = clamp(cmax(left), 0.05f, 0.95f); if (r.NextFloat() > go) break; left /= go; }
            }
            return true;
        }

        /// <summary>The point on the round body the flat triangle stands for: shadows that start there do not show the facets.</summary>
        private float3 Swollen(int tri, float2 bc, float3 p, float3 d)
        {
            Tri t = Tris[tri]; Skin k = Skins[tri]; float side = dot(k.Na + k.Nb + k.Nc, d) > 0 ? -1 : 1; float3 a = p - t.A, b = a - t.U, c = a - t.V, na = k.Na * side, nb = k.Nb * side, nc = k.Nc * side;
            return p - na * (min(0, dot(a, na)) * (1 - bc.x - bc.y)) - nb * (min(0, dot(b, nb)) * bc.x) - nc * (min(0, dot(c, nc)) * bc.y);
        }

        private float3 SkyAt(float3 d) { float3 c = d.y > 0 ? lerp(Sky.Side, Sky.Top, sqrt(d.y)) : lerp(Sky.Side * 0.6f, Sky.Low, saturate(-d.y * 3)); return c + Sky.Front * max(0, d.z); }
        private static float Pow5(float x) { x = saturate(x); float y = x * x; return y * y * x; }
        private static float Ggx(float nh, float a) { float q = nh * nh * (a * a - 1) + 1; return a * a / (PI * q * q); }
        private static float Smith(float nl, float nv, float a) { float g = a * 0.5f; return 0.25f / ((nl * (1 - g) + g) * (nv * (1 - g) + g)); }
        private static float3x3 Frame(float3 n) { float s = n.z >= 0 ? 1f : -1f, a = -1f / (s + n.z), b = n.x * n.y * a; return float3x3(float3(1 + s * n.x * n.x * a, s * b, -s * n.x), float3(b, s + n.y * n.y * a, -n.y), n); }

        private static float Weigh(in Lamp l, float3 p, float3 n)
        {
            if (l.Kind == LampKind.Sun) return dot(n, l.N) > -0.1f ? l.Weight : 0;
            float3 c = l.Kind == LampKind.Line ? l.P + l.U * saturate(dot(p - l.P, l.U) / max(1e-6f, dot(l.U, l.U))) : l.P, w = c - p; float d = dot(w, w); if (l.Kind == LampKind.Rect && dot(-w, l.N) < -0.02f - l.Size * 0) return 0;
            if (l.Kind == LampKind.Spot && dot(-w, l.N) < l.Cone * sqrt(d) * 0.9f) return 0; return l.Weight / (d + l.Size * l.Size * 0.3f + 0.002f);
        }

        private static bool Shine(in Lamp l, float3 p, float2 z, ref Random r, out float3 w, out float far, out float3 e)
        {
            w = 0; far = 0; e = 0;
            if (l.Kind == LampKind.Sun) { float3x3 f = Frame(l.N); float a = 2 * PI * z.x, q = sqrt(z.y) * l.Size; w = normalize(l.N + f.c0 * (cos(a) * q) + f.c1 * (sin(a) * q)); far = 1e5f; e = l.Power; return true; }
            float3 s; if (l.Kind == LampKind.Rect) s = l.P + l.U * (z.x * 2 - 1) + l.V * (z.y * 2 - 1); else if (l.Kind == LampKind.Line) s = l.P + l.U * z.x + r.NextFloat3Direction() * (l.Size * 0.8f); else s = l.P + r.NextFloat3Direction() * (l.Size * z.x);
            w = s - p; float d = lengthsq(w); if (d < 1e-7f) return false; far = sqrt(d); w /= far;
            if (l.Kind == LampKind.Rect) { float c = -dot(w, l.N); if (c <= 0) return false; e = l.Power * (c * 4 * length(l.U) * length(l.V) / max(d, 0.0004f)); }
            else if (l.Kind == LampKind.Line) { float len = length(l.U); float c = dot(w, l.U) / len; e = l.Power * (len * sqrt(max(0, 1 - c * c)) / max(d, 0.0004f)); }
            else { float c = -dot(w, l.N); if (c < l.Cone) return false; e = l.Power * (smoothstep(l.Cone, lerp(l.Cone, 1, 0.45f), c) / max(d, 0.0004f)); }
            return true;
        }

        // ------------------------------------------------------------------------------------------------ geometry

        private static float Enter(in Node n, float3 o, float3 inv, float far) { float3 a = (n.Min - o) * inv, b = (n.Max - o) * inv; float t0 = cmax(min(a, b)), t1 = cmin(max(a, b)); return t1 >= max(t0, 0) && t0 < far ? max(t0, 0) : 1e30f; }

        private bool Through(int i, float u, float v, ref Random r) { int s = Skins[i].Surf; float see = Surfs[s].See; if (see <= 0) return false; if (see < 1) return r.NextFloat() < see; Skin k = Skins[i]; return r.NextFloat() > Tex(Surfs[s].Tex, k.Ta * (1 - u - v) + k.Tb * u + k.Tc * v, false).w; }

        private bool Hit(float3 o, float3 d, float far, ref Random r, out float t, out int tri, out float2 bc)
        {
            d = select(d, 1e-9f, abs(d) < 1e-9f); float3 inv = 1f / d; Span<int> todo = stackalloc int[64]; int top = 0, n = 0; t = far; tri = -1; bc = 0; if (Enter(Nodes[0], o, inv, far) > 1e29f) return false;
            while (true)
            {
                Node q = Nodes[n];
                if (q.Count > 0)
                {
                    for (int i = q.First; i < q.First + q.Count; i++)
                    {
                        Tri k = Tris[i]; float3 pv = cross(d, k.V); float det = dot(k.U, pv); if (abs(det) < 1e-14f) continue; float id = 1f / det; float3 tv = o - k.A; float u = dot(tv, pv) * id; if (u < 0 || u > 1) continue; float3 qv = cross(tv, k.U); float v = dot(d, qv) * id; if (v < 0 || u + v > 1) continue;
                        float w = dot(k.V, qv) * id; if (w <= 1e-4f || w >= t || Through(i, u, v, ref r)) continue; t = w; tri = i; bc = float2(u, v);
                    }
                }
                else
                {
                    int a = q.First, b = a + 1; float ta = Enter(Nodes[a], o, inv, t), tb = Enter(Nodes[b], o, inv, t); if (ta > tb) { int c = a; a = b; b = c; float f = ta; ta = tb; tb = f; }
                    if (tb < 1e29f && top < 63) todo[top++] = b; if (ta < 1e29f) { n = a; continue; }
                }
                bool more = false; while (top > 0) { n = todo[--top]; if (Enter(Nodes[n], o, inv, t) < 1e29f) { more = true; break; } }
                if (!more) return tri >= 0;
            }
        }

        private bool Blocked(float3 o, float3 d, float far, ref Random r)
        {
            d = select(d, 1e-9f, abs(d) < 1e-9f); float3 inv = 1f / d; Span<int> todo = stackalloc int[64]; int top = 0; todo[top++] = 0;
            while (top > 0)
            {
                Node q = Nodes[todo[--top]]; if (Enter(q, o, inv, far) > 1e29f) continue; if (q.Count == 0) { if (top < 62) { todo[top++] = q.First; todo[top++] = q.First + 1; } continue; }
                for (int i = q.First; i < q.First + q.Count; i++)
                {
                    Tri k = Tris[i]; float3 pv = cross(d, k.V); float det = dot(k.U, pv); if (abs(det) < 1e-14f) continue; float id = 1f / det; float3 tv = o - k.A; float u = dot(tv, pv) * id; if (u < 0 || u > 1) continue; float3 qv = cross(tv, k.U); float v = dot(d, qv) * id; if (v < 0 || u + v > 1) continue;
                    float w = dot(k.V, qv) * id; if (w > 1e-4f && w < far && Surfs[Skins[i].Surf].Lamp == 0 && !Through(i, u, v, ref r)) return true;
                }
            }
            return false;
        }

        // ------------------------------------------------------------------------------------------------ surfaces

        private struct Look { public float3 C, Glow; public float Rough, Metal, Spec; public int Lamp; }

        private Look LookAt(int tri, float2 bc, float3 p, float3 d, out float3 ng, out float3 n)
        {
            Tri t = Tris[tri]; Skin k = Skins[tri]; Surface m = Surfs[k.Surf]; float w = 1 - bc.x - bc.y; ng = normalize(cross(t.U, t.V)); n = normalize(k.Na * w + k.Nb * bc.x + k.Nc * bc.y); if (dot(ng, d) > 0) ng = -ng; float lean = dot(n, ng); if (lean < 0) n = dot(n, d) < 0 ? normalize(n + ng * (0.05f - lean)) : -n; // a crease seen from outside is no back side
            float2 uv = k.Ta * w + k.Tb * bc.x + k.Tc * bc.y; var q = new Look { C = m.A, Glow = m.Glow, Rough = m.Rough, Metal = m.Metal, Spec = m.Spec, Lamp = m.Lamp };
            if (m.Kind == Pattern.Plain && m.Lamp != 0 && m.Wear > 0) { float f = abs(dot(n, d)); q.Glow *= lerp(1, f * f * 1.15f, m.Wear); return q; }
            if (m.Kind == Pattern.Picture) { float4 c = Tex(m.Tex, uv, false); float3 z = c.xyz * c.xyz; q.C = z * m.A; q.Glow = z * m.Glow; }
            else if (m.Kind == Pattern.Fighter) Fighter(m, uv, t, k, ref q, ref n);
            else
            {
                Colour(m, uv, p, ref q);
                for (int i = m.Print; i < m.Print + m.Prints; i++)
                {
                    Print b = Prints[i]; float2 s = (uv - b.Rect.xy) / b.Rect.zw; if (any(s < 0) || any(s > 1)) continue; float4 c = Tex(b.Tex, s, false); float a = c.w; if (a <= 0.003f) continue;
                    if (b.Wear > 0) a *= smoothstep(b.Wear - 0.18f, b.Wear + 0.1f, Fbm(uv * 9f + 31, 4) * 0.7f + 0.5f * Noise(uv * 60f)); float3 z = c.xyz * c.xyz; q.C = lerp(q.C, z * (0.86f + 0.14f * Noise(uv * 45f)), a); q.Glow += z * (b.Glow * a); q.Rough = lerp(q.Rough, 0.55f, a * 0.6f); q.Metal *= 1 - a;
                }
                if (m.Bump > 0)
                {
                    float2 ua = k.Tb - k.Ta, ub = k.Tc - k.Ta; float det = ua.x * ub.y - ub.x * ua.y; if (abs(det) > 1e-12f)
                    {
                        float3 tu = normalizesafe((t.U * ub.y - t.V * ua.y) * sign(det)), tv = normalizesafe((t.V * ua.x - t.U * ub.x) * sign(det)); float e = Fine, h = High(m, uv);
                        float3 b = n - (tu * (High(m, uv + float2(e, 0)) - h) + tv * (High(m, uv + float2(0, e)) - h)) * (m.Bump / e); b = normalize(b); if (dot(b, d) < 0) n = b;
                    }
                }
            }
            return q;
        }

        private float4 Tex(int id, float2 uv, bool wrap)
        {
            Pic p = Pics[id]; if (wrap) uv = frac(uv); float x = clamp(uv.x * p.W - 0.5f, 0, p.W - 1.001f), y = clamp(uv.y * p.H - 0.5f, 0, p.H - 1.001f); int xi = (int)x, yi = (int)y; float fx = x - xi, fy = y - yi; int a = p.At + yi * p.W + xi, up = min(yi + 1, p.H - 1) == yi ? 0 : p.W, rt = min(xi + 1, p.W - 1) == xi ? 0 : 1;
            return lerp(lerp(To(Pixels[a]), To(Pixels[a + rt]), fx), lerp(To(Pixels[a + up]), To(Pixels[a + up + rt]), fx), fy);
        }
        private static float4 To(Color32 c) { return float4(c.r, c.g, c.b, c.a) * (1f / 255f); }

        // skin lets a little light through: softer, redder shadows
        private void Fighter(in Surface m, float2 uv, in Tri t, in Skin k, ref Look q, ref float3 n)
        {
            float3 c = Tex(m.Tex, uv, true).xyz; q.C = c * c * m.A; q.Metal = 0; q.Rough = 0.6f; q.Spec = 1;
            if (m.TexM >= 0) { float4 s = Tex(m.TexM, uv, true); q.Metal = s.x * 0.85f; q.Rough = clamp(1 - s.y * 0.92f, 0.16f, 0.95f); q.Glow = q.C * (s.w * m.B); q.C = lerp(q.C, q.C * float3(1.10f, 0.97f, 0.93f), s.z); }
            if (m.TexN < 0) return; float3 b = Tex(m.TexN, uv, true).xyz * 2 - 1; b.xy *= m.Bump; float2 ua = k.Tb - k.Ta, ub = k.Tc - k.Ta; float det = ua.x * ub.y - ub.x * ua.y; if (abs(det) < 1e-14f) return;
            float3 tu = normalizesafe((t.U * ub.y - t.V * ua.y) * sign(det)), tv = normalizesafe((t.V * ua.x - t.U * ub.x) * sign(det)); n = normalize(n * max(0.2f, b.z) + tu * b.x + tv * b.y);
        }

        private static float Hash(int2 p, uint s) { return (Mix((uint)p.x * 374761393u + (uint)p.y * 668265263u + s * 1274126177u) & 0xFFFFFF) / 16777215f; }
        private static float Noise(float2 p) { int2 i = (int2)floor(p); float2 f = p - i; f = f * f * (3 - 2 * f); return lerp(lerp(Hash(i, 0), Hash(i + int2(1, 0), 0), f.x), lerp(Hash(i + int2(0, 1), 0), Hash(i + int2(1, 1), 0), f.x), f.y); }
        private static float Fbm(float2 p, int o) { float s = 0, a = 0.5f, n = 0; for (int i = 0; i < o; i++) { s += Noise(p) * a; n += a; p = p * 2.03f + float2(17.1f, 9.2f); a *= 0.5f; } return s / n; }

        /// <summary>Colour of a painted surface without any light (linear); for things that are lit by the game.</summary>
        public static float3 Flat(in Surface m, float2 uv) { var q = new Look { C = m.A }; default(Trace).Colour(m, uv, 0, ref q); return q.C; }

        // place inside a brick: xy = distance to the joint, zw = number of the brick
        private static float4 Course(float2 uv, float2 size) { float row = floor(uv.y / size.y); float x = uv.x / size.x + (((int)row & 1) == 0 ? 0f : 0.5f); float col = floor(x); float2 f = float2(x - col, uv.y / size.y - row); return float4(min(f, 1 - f) * size, col, row); }

        private void Colour(in Surface m, float2 uv, float3 p, ref Look q)
        {
            float2 s = uv * m.Scale; float wide = Fbm(uv * 0.55f + 7.3f, 4), small = Fbm(uv * 14f, 3);
            switch (m.Kind)
            {
                case Pattern.Plain: q.C *= 1 + (wide - 0.5f) * m.Wear * 1.2f + (small - 0.5f) * m.Wear * 0.7f; q.Rough = saturate(q.Rough + (small - 0.5f) * m.Wear * 0.5f); break;
                case Pattern.Brick: case Pattern.Plaster:
                {
                    float4 c = Course(s + (Noise(s * 23f) - 0.5f) * 0.004f, m.P.xy); float id = Hash((int2)c.zw, 5), id2 = Hash((int2)c.zw, 9), joint = smoothstep(0.003f, 0.0085f, min(c.x, c.y)); float3 brick = lerp(m.A, m.B, id) * (0.62f + 0.7f * id2 * id2) * (0.72f + 0.56f * small);
                    float3 col = lerp(float3(0.10f, 0.095f, 0.10f) * (0.5f + m.P.z), brick, joint); float drip = Fbm(float2(uv.x * 5f, uv.y * 0.35f + 3), 4); col *= 0.55f + 0.95f * smoothstep(0.22f, 0.72f, wide); col *= 1 - m.Wear * 0.55f * smoothstep(0.48f, 0.72f, drip); q.C = col; q.Rough = lerp(0.95f, m.Rough, joint) - 0.1f * wide;
                    if (m.Kind == Pattern.Plaster) { float a = Coat(m, uv); float3 coat = m.Glow * (0.62f + 0.6f * Fbm(uv * 2.4f + 3, 5)) * (1 - 0.5f * smoothstep(0.5f, 0.75f, drip)); coat *= 1 - 0.75f * smoothstep(0.60f, 0.97f, 1 - abs(a - 0.5f) * 2); q.C = lerp(col, coat, smoothstep(0.44f, 0.5f, a)); q.Rough = 0.9f; q.Glow = 0; }
                    break;
                }
                case Pattern.Concrete:
                {
                    float drip = Fbm(float2(uv.x * 6f, uv.y * 0.3f + 9), 4), crack = abs(Fbm(uv * 1.1f + 51, 5) - 0.5f); q.C = lerp(m.B, m.A, smoothstep(0.25f, 0.7f, wide)) * (0.72f + 0.56f * small) * (1 - m.Wear * 0.6f * smoothstep(0.45f, 0.75f, drip)); q.C *= lerp(0.35f, 1, smoothstep(0.0f, 0.006f, crack + (Noise(uv * 0.8f) > 0.55f ? 0 : 1)));
                    if (m.P.x > 0) { float2 f = frac(uv / m.P.xy); float e = min(min(f.x, 1 - f.x) * m.P.x, min(f.y, 1 - f.y) * m.P.y); q.C *= lerp(0.3f, 1, smoothstep(0.002f, 0.007f, e)); } break;
                }
                case Pattern.Paint:
                {
                    float rust = smoothstep(1 - m.Wear * 0.72f, 1.08f - m.Wear * 0.62f, Fbm(uv * 2.6f + 5, 6) * 0.72f + Fbm(float2(uv.x * 13f, uv.y * 0.7f), 3) * 0.55f), scuff = Fbm(uv * float2(3f, 40f), 3); q.C = m.A * (0.74f + 0.5f * wide) * (0.88f + 0.24f * scuff); q.C *= 1 - 0.30f * smoothstep(0.55f, 0.8f, Fbm(float2(uv.x * 9f, uv.y * 0.5f + 2), 3));
                    q.C = lerp(q.C, m.B * (0.5f + 1.0f * small), rust); q.Rough = lerp(m.Rough + (scuff - 0.5f) * 0.18f, 0.92f, rust); q.Metal = m.Metal * (1 - rust); break;
                }
                case Pattern.Planks:
                {
                    float2 g = m.P.z > 0 ? uv.yx : uv; float row = floor(g.y / m.P.x), f = g.y / m.P.x - row, e = min(f, 1 - f) * m.P.x, id = Hash(int2((int)row, (int)floor(g.x / max(0.2f, m.P.y) + row * 0.37f)), 3); float grain = Fbm(float2(g.x * 2.2f + id * 40, g.y * 46f), 4), ring = Noise(float2(g.x * 3f + id * 90, g.y * 14f + grain * 3));
                    q.C = lerp(m.A, m.B, id) * (0.55f + 0.75f * grain) * (0.82f + 0.36f * ring) * lerp(1, 0.55f + 0.9f * wide, m.Wear); q.C *= lerp(0.12f, 1, smoothstep(0.0015f, 0.006f, e)); q.Rough = 0.72f + 0.2f * grain; break;
                }
                case Pattern.Tiles: { float2 c = floor(uv / m.P.xy), f = frac(uv / m.P.xy); float2 e2 = min(f, 1 - f) * m.P.xy; float e = min(e2.x, e2.y), id = Hash((int2)c, 3); float in1 = smoothstep(0.0015f, 0.004f, e); q.C = lerp(m.B * 0.6f, m.A * (0.78f + 0.4f * id), in1) * (0.65f + 0.7f * wide); q.C *= 1 - m.Wear * 0.5f * smoothstep(0.5f, 0.8f, Fbm(float2(uv.x * 4f, uv.y * 0.4f), 4)); q.Rough = lerp(0.95f, m.Rough + 0.15f * id * small, in1); break; }
                case Pattern.Windows:
                {
                    float2 c = floor(uv / m.P.xy), f = frac(uv / m.P.xy); float id = Hash((int2)c, (uint)m.P.w), id2 = Hash((int2)c, (uint)m.P.w + 7), id3 = Hash(int2((int)c.x, (int)(c.y / 3)), (uint)m.P.w + 3); float2 e = abs(f - 0.5f); bool frame = e.x < 0.36f && e.y < 0.34f, pane = e.x < 0.31f && e.y < 0.30f && abs(f.x - 0.5f) > 0.018f && abs(f.y - 0.56f) > 0.014f; q.C = m.A * (0.62f + 0.6f * wide + 0.25f * small); q.C *= 1 - 0.45f * smoothstep(0.5f, 0.78f, Fbm(float2(uv.x * 2.2f, uv.y * 0.25f), 4)); q.Glow = 0;
                    if (frame && !pane) q.C *= f.y < 0.22f ? 1.7f : 0.55f; else if (!frame && f.y < 0.05f && ((int)c.y % 3) == 0) q.C *= 1.5f; else if (!frame && f.x < 0.03f) q.C *= 0.6f;
                    if (pane) { q.C = m.B * 0.4f; q.Rough = 0.25f; if (id * 0.7f + id3 * 0.3f < m.P.z) { float3 tone = id2 < 0.62f ? float3(1f, 0.58f, 0.22f) : id2 < 0.8f ? float3(1f, 0.80f, 0.55f) : id2 < 0.9f ? float3(0.35f, 0.75f, 1f) : float3(1f, 0.30f, 0.75f); float curtain = id2 * 7 % 1, drop = 0.80f - 0.55f * curtain; q.Glow = m.Glow * tone * (0.25f + 1.1f * id * id2 + 0.5f * id2) * (0.55f + 0.7f * f.y) * (id > 0.3f && f.y > drop ? 0.45f + 0.2f * sin(f.y * 90) : 1) * (abs(f.x - 0.5f) > 0.31f - 0.2f * curtain && id2 > 0.4f ? 0.5f : 1); } } break;
                }
                case Pattern.Shelves:
                {
                    float row = floor(uv.y / m.P.x), fy = uv.y / m.P.x - row; float seed = 0, x = uv.x / m.P.y; float col = floor(x + Hash(int2((int)row, 1), 2) * 5), fx = frac(x + Hash(int2((int)row, 1), 2) * 5); float id = Hash(int2((int)col, (int)row), 11), tall = 0.45f + 0.4f * Hash(int2((int)(col / 3), (int)row), 13), wd = 0.36f + 0.12f * id; float3 tone = Hue(Hash(int2((int)(col / 3), (int)row), 17)); tone = lerp(tone, float3(1f, 0.55f, 0.25f), 0.38f) * (0.35f + 0.65f * Hash(int2((int)(col / 3), (int)row), 23)); seed = Hash(int2((int)(col / 3), (int)row), 19);
                    bool item = fy < tall && abs(fx - 0.5f) < wd * (fy > tall * 0.8f && seed > 0.5f ? 0.5f : 1f), board = fy > 0.94f || fy < 0.03f; float3 back = float3(1f, 0.52f, 0.20f) * 0.42f, c = item ? lerp(tone, float3(1f, 0.9f, 0.8f), fy > tall * 0.3f && fy < tall * 0.55f ? 0.65f : 0.08f) * (0.55f + 0.5f * (1 - abs(fx - 0.5f) * 1.6f)) : back * (0.35f + 0.65f * fy); if (board) c = float3(1f, 0.82f, 0.6f) * (fy > 0.94f ? 1.1f : 0.35f);
                    q.C = c * 0.5f; q.Glow = m.Glow * c; break;
                }
                case Pattern.Asphalt: { float grit = Noise(uv * 110f), g2 = Noise(uv * 47f); q.C = m.A * (0.45f + 0.75f * grit * g2 + 0.6f * wide); float wet = smoothstep(0.46f, 0.6f, wide); q.Rough = lerp(m.Rough, 0.08f, wet * m.Wear); q.C *= 1 - 0.55f * wet * m.Wear; break; }
                case Pattern.Cloth: { float w = Noise(uv * float2(210f, 160f)); q.C = (m.P.x > 0 && frac(uv.x / m.P.x) > 0.5f ? m.B : m.A) * (0.7f + 0.3f * w + 0.35f * (wide - 0.4f)); q.C *= 1 - m.Wear * 0.5f * smoothstep(0.5f, 0.75f, Fbm(uv * 2.2f + 71, 4)); break; }
                case Pattern.Roof: { float row = floor(uv.y / m.P.y), id = Hash(int2((int)floor(uv.x / m.P.x), (int)row), 3), f = frac(uv.y / m.P.y); q.C = lerp(m.A, m.B, id) * (0.6f + 0.6f * small) * lerp(0.45f, 1, smoothstep(0f, 0.16f, f)); break; }
            }
            if (m.P.w > 0 && m.Kind != Pattern.Windows && m.Kind != Pattern.Plaster) q.C *= lerp(1 - m.P.w, 1, smoothstep(0f, 0.9f, p.y + 0.35f * wide)); // dirt near the ground
        }

        private float Coat(in Surface m, float2 uv) { return smoothstep(m.P.w - 0.035f, m.P.w + 0.035f, Fbm(uv * 0.85f + 13.7f, 6) * 0.8f + 0.2f * Fbm(uv * 7f, 3)); }
        private static float3 Hue(float h) { float3 c = saturate(abs(frac(h + float3(0, 0.667f, 0.333f)) * 6 - 3) - 1); return lerp(1, c, 0.86f) * float3(1f, 0.8f, 0.85f); }

        private float High(in Surface m, float2 uv)
        {
            switch (m.Kind)
            {
                case Pattern.Brick: case Pattern.Plaster:
                { float2 s = uv * m.Scale; float4 c = Course(s + (Noise(s * 23f) - 0.5f) * 0.004f, m.P.xy); float h = smoothstep(0.001f, 0.010f, min(c.x, c.y)) * 0.0055f + Hash((int2)c.zw, 21) * 0.0022f + Noise(uv * 75f) * 0.0014f; if (m.Kind == Pattern.Plaster) { float a = smoothstep(0.42f, 0.54f, Coat(m, uv)); h = lerp(h, 0.013f + Fbm(uv * 16f, 3) * 0.004f, a); } return h; }
                case Pattern.Concrete: { float h = Fbm(uv * 11f, 4) * 0.006f + Noise(uv * 90f) * 0.0011f; if (m.P.x > 0) { float2 f = frac(uv / m.P.xy); float e = min(min(f.x, 1 - f.x) * m.P.x, min(f.y, 1 - f.y) * m.P.y); h += smoothstep(0.001f, 0.008f, e) * 0.005f; } return h; }
                case Pattern.Planks: { float2 g = m.P.z > 0 ? uv.yx : uv; float row = floor(g.y / m.P.x), f = g.y / m.P.x - row, e = min(f, 1 - f) * m.P.x; return smoothstep(0f, 0.007f, e) * 0.006f + Fbm(float2(g.x * 2.2f + row * 7, g.y * 46f), 3) * 0.003f; }
                case Pattern.Tiles: { float2 f = frac(uv / m.P.xy), e = min(f, 1 - f) * m.P.xy; return smoothstep(0f, 0.004f, min(e.x, e.y)) * 0.003f + Hash((int2)floor(uv / m.P.xy), 5) * 0.0004f * (f.x + f.y); }
                case Pattern.Paint: return Fbm(uv * 3f, 3) * 0.010f + Noise(uv * 60f) * 0.0007f;
                case Pattern.Asphalt: return Noise(uv * 110f) * 0.0022f + Fbm(uv * 5f, 3) * 0.004f;
                case Pattern.Cloth: return Fbm(uv * 6f, 4) * 0.012f;
                case Pattern.Roof: return frac(uv.y / m.P.y) * -0.02f;
                default: return Fbm(uv * 8f, 3) * 0.004f + Noise(uv * 70f) * 0.0006f;
            }
        }
    }
}
