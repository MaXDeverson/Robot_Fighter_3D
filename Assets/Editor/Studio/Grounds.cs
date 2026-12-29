using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
using static Unity.Mathematics.math;

namespace Studio
{
    /// <summary>Wet grounds of the arenas; every picture repeats after 6.4 metres. "name" = colour, "name_n" = slope (red, green) and water (blue).</summary>
    public static class Grounds
    {
        public enum Kind { Asphalt, Concrete, Flags, Tiles }
        public static readonly Dictionary<string, Kind> All = new Dictionary<string, Kind> { { "floor_street", Kind.Asphalt }, { "floor_concrete", Kind.Concrete }, { "floor_roof", Kind.Flags }, { "floor_station", Kind.Tiles } };

        [BurstCompile(CompileSynchronously = true, DisableSafetyChecks = true, FloatMode = FloatMode.Fast)]
        private struct Lay : IJobParallelFor
        {
            [WriteOnly] public NativeArray<float4> Paint; [WriteOnly] public NativeArray<float2> Form; public int S; public Kind K;   // paint: colour, -; form: height in metres, water
            private static float Crack(float2 uv, int per, int seed, float wide, float share) { float2 w = uv + (float2(Weave.Fbm(uv, 16, 4, seed + 3), Weave.Fbm(uv, 16, 4, seed + 4)) - 0.5f) * 0.035f; float e = Weave.Cells(w, per, seed).x / per * 6.4f, m = Weave.Fbm(uv, 5, 3, seed + 9); return (1 - smoothstep(wide * 0.4f, wide, e)) * smoothstep(share, share + 0.07f, m); }
            public void Execute(int i)
            {
                float2 uv = float2(i % S + 0.5f, i / S + 0.5f) / S, m = uv * 6.4f; float fine = Weave.Value(uv * 1024, 1024, 1), grit = Weave.Value(uv * 512, 512, 2), mid = Weave.Fbm(uv, 24, 4, 5), wide = Weave.Fbm(uv, 4, 5, 6), pool = Weave.Fbm(uv, 4, 6, 31 + (int)K * 100), h = 0, wet; float3 c;
                switch (K)
                {
                    case Kind.Asphalt:
                        {
                            float2 stone = Weave.Cells(uv, 420, 8); float s = smoothstep(0.02f, 0.30f, stone.x) * lerp(0.35f, 1f, stone.y); c = lerp(float3(0.115f, 0.11f, 0.13f), float3(0.36f, 0.35f, 0.38f), s * s * 0.75f) * (0.72f + 0.55f * mid) * (0.72f + 0.6f * wide); h = s * 0.0030f + mid * 0.004f + wide * 0.01f;
                            float cr = max(Crack(uv, 4, 51, 0.016f, 0.50f), Crack(uv, 9, 63, 0.010f, 0.56f)); c *= 1 - 0.75f * cr; h -= cr * 0.006f;
                            wet = smoothstep(0.500f, 0.565f, pool); break;
                        }
                    case Kind.Concrete:
                        {
                            float2 g = frac(m / 3.2f), e = min(g, 1 - g) * 3.2f; int2 id = (int2)floor(m / 3.2f); float joint = 1 - smoothstep(0.006f, 0.014f, min(e.x, e.y) + (mid - 0.5f) * 0.012f), tone = Weave.Dot(id.x, id.y, 7), cr = max(Crack(uv, 3, 71, 0.012f, 0.50f), Crack(uv, 8, 73, 0.008f, 0.60f)); float drag = Weave.Value(float2(uv.x * 9, uv.y * 420), 4096, 12); c = float3(0.40f, 0.385f, 0.40f) * (0.66f + 0.5f * wide) * (0.80f + 0.34f * mid) * (0.90f + 0.18f * tone) * (0.93f + 0.12f * drag) * (0.90f + 0.2f * grit);
                            float pit = smoothstep(0.80f, 0.90f, Weave.Value(uv * 300, 300, 21)); c *= 1 - 0.35f * pit; float stain = smoothstep(0.55f, 0.72f, Weave.Fbm(uv, 6, 5, 41)); c = lerp(c, c * float3(0.42f, 0.36f, 0.34f), stain * 0.75f); float rust = smoothstep(0.62f, 0.75f, Weave.Fbm(uv, 7, 5, 47)); c = lerp(c, c * float3(1.15f, 0.72f, 0.48f), rust * 0.6f); c *= 1 - 0.8f * max(joint, cr); h = mid * 0.003f + grit * 0.0014f - max(joint, cr) * 0.008f - pit * 0.0016f + wide * 0.01f; wet = smoothstep(0.500f, 0.555f, pool + joint * 0.03f); break;
                        }
                    case Kind.Flags:
                        {
                            float2 q = m / float2(1.28f, 0.80f); int row = (int)floor(q.y); q.x += (row & 1) * 0.5f; int2 id = int2(((int)floor(q.x) % 5 + 5) % 5, row); float2 g = frac(q), e = min(g, 1 - g) * float2(1.28f, 0.80f); float joint = 1 - smoothstep(0.007f, 0.018f, min(e.x, e.y) + (mid - 0.5f) * 0.018f), tone = Weave.Dot(id.x, id.y, 9), warm = Weave.Dot(id.x, id.y, 19), cr = max(Crack(uv, 5, 81, 0.011f, 0.52f), Crack(uv, 11, 83, 0.007f, 0.60f)); c = lerp(float3(0.33f, 0.27f, 0.26f), float3(0.43f, 0.31f, 0.25f), warm) * (0.62f + 0.55f * wide) * (0.80f + 0.34f * mid) * (0.72f + 0.45f * tone) * (0.88f + 0.24f * grit);
                            float moss = joint * smoothstep(0.45f, 0.6f, Weave.Fbm(uv, 9, 4, 91)); c *= 1 - 0.8f * max(joint, cr); c += float3(0.05f, 0.07f, 0.02f) * moss; h = mid * 0.004f + grit * 0.0016f + (tone - 0.5f) * 0.004f - max(joint, cr) * 0.009f + wide * 0.01f; wet = smoothstep(0.495f, 0.550f, pool + joint * 0.035f - (tone - 0.5f) * 0.02f); break;
                        }
                    default:
                        {
                            float2 q = m / 0.64f; int2 id = (int2)floor(q); float2 g = frac(q), e = min(g, 1 - g) * 0.64f; float joint = 1 - smoothstep(0.004f, 0.009f, min(e.x, e.y)), tone = Weave.Dot(id.x, id.y, 9); bool dark = ((id.x + id.y) & 1) == 0; c = (dark ? float3(0.22f, 0.235f, 0.27f) : float3(0.34f, 0.355f, 0.385f)) * (0.82f + 0.3f * tone) * (0.74f + 0.45f * wide) * (0.86f + 0.24f * mid) * (0.95f + 0.1f * fine); float cr = Crack(uv, 6, 87, 0.007f, 0.60f); c *= 1 - 0.85f * max(joint, cr * 0.8f); h = (tone - 0.5f) * 0.0022f - max(joint, cr) * 0.004f + mid * 0.0012f; wet = 0.45f + 0.55f * smoothstep(0.49f, 0.56f, pool); wet *= 1 - 0.7f * joint; break;
                        }
                }
                c *= 1 - 0.42f * wet; Paint[i] = float4(c, 0); Form[i] = float2(h * (1 - wet * 0.96f), wet);
            }
        }

        [BurstCompile(CompileSynchronously = true, DisableSafetyChecks = true, FloatMode = FloatMode.Fast)]
        private struct Write : IJobParallelFor
        {
            [ReadOnly] public NativeArray<float4> Paint; [ReadOnly] public NativeArray<float2> Form; [WriteOnly] public NativeArray<Color32> Colour, Slope; public int S;
            private float High(int x, int y) => Form[(y + S) % S * S + (x + S) % S].x;
            public void Execute(int i)
            {
                float3 c = pow(max(Paint[i].xyz, 0), 1 / 2.2f); Colour[i] = new Color32((byte)(saturate(c.x) * 255 + 0.5f), (byte)(saturate(c.y) * 255 + 0.5f), (byte)(saturate(c.z) * 255 + 0.5f), 255); int x = i % S, y = i / S; float cell = 6.4f / S; float2 g = float2(High(x - 1, y) - High(x + 1, y), High(x, y - 1) - High(x, y + 1)) / (2 * cell); g = clamp(g * 1.1f, -1, 1); float w = Form[i].y;
                Slope[i] = new Color32((byte)(g.x * 127 + 128), (byte)(g.y * 127 + 128), (byte)(w * 255 + 0.5f), 255);
            }
        }

        public static string Render(string names, string folder, string size)
        {
            string log = ""; int s = int.Parse(size); foreach (var p in All)
            {
                if (names != "all" && !names.Split(',').Contains(p.Key)) continue; int n = s * s; var paint = new NativeArray<float4>(n, Allocator.TempJob); var form = new NativeArray<float2>(n, Allocator.TempJob); var a = new NativeArray<Color32>(n, Allocator.TempJob); var b = new NativeArray<Color32>(n, Allocator.TempJob); new Lay { Paint = paint, Form = form, S = s, K = p.Value }.Schedule(n, 512).Complete(); new Write { Paint = paint, Form = form, Colour = a, Slope = b, S = s }.Schedule(n, 1024).Complete();
                foreach (var q in new[] { (a, ""), (b, "_n") }) { var t = new Texture2D(s, s, TextureFormat.RGBA32, false, true); t.SetPixelData(q.Item1, 0); t.Apply(); File.WriteAllBytes(folder + "/" + p.Key + q.Item2 + ".png", t.EncodeToPNG()); Object.DestroyImmediate(t); } paint.Dispose(); form.Dispose(); a.Dispose(); b.Dispose(); log += p.Key + " ";
            }
            if (names == "all" || names.Split(',').Contains("floor_ring")) { Ring(folder + "/floor_ring.png"); log += "floor_ring"; }
            return log;
        }

        /// <summary>Worn chalk circle.</summary>
        private static void Ring(string file)
        {
            const int s = 1024; var px = new Color32[s * s]; System.Threading.Tasks.Parallel.For(0, s, y => { for (int x = 0; x < s; x++) { float2 uv = float2(x + 0.5f, y + 0.5f) / s, d = uv - 0.5f; float r = length(d) * 6.4f + (Weave.Fbm(uv, 6, 3, 3) - 0.5f) * 0.05f, line = max(1 - smoothstep(0.035f, 0.05f, abs(r - 2.85f)), 0.55f * (1 - smoothstep(0.012f, 0.022f, abs(r - 2.66f)))), rub = smoothstep(0.34f, 0.62f, Weave.Fbm(uv, 11, 5, 7)), grain = smoothstep(0.25f, 0.6f, Weave.Value(uv * 340, 340, 9) * 0.6f + Weave.Value(uv * 128, 128, 11) * 0.4f); float a = line * lerp(0.12f, 1f, rub) * lerp(0.35f, 1f, grain); px[y * s + x] = new Color32(255, 255, 255, (byte)(saturate(a) * 235)); } });
            var t = new Texture2D(s, s, TextureFormat.RGBA32, false); t.SetPixels32(px); t.Apply(); File.WriteAllBytes(file, t.EncodeToPNG()); Object.DestroyImmediate(t);
        }
    }
}
