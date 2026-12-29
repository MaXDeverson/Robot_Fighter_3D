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
    /// <summary>Skies with real clouds: a layer of vapour is marched through and lit by a low sun. They repeat sideways.</summary>
    public static class Skies
    {
        public struct Air { public float3 High, Mid, Low, Sun, Top, Under; public float3 Ray; public float2 Disc; public float Cover, Glow, Stars, Exposure, Streaks; public int Seed; }
        private static float3 L(string h) => Kit.Lin(h);

        public static readonly Dictionary<string, Air> All = new Dictionary<string, Air>
        {
            // city at night: the clouds are lit from below
            { "sky_town", new Air { High = L("0d1038") * 0.9f, Mid = L("2a2070") * 0.9f, Low = L("a04a98") * 0.95f, Sun = L("e868c0") * 0.75f, Top = L("2c2c78") * 0.34f, Under = L("7a3a90") * 0.42f, Ray = normalize(float3(-0.35f, -0.65f, 0.35f)), Disc = float2(0.62f, -0.1f), Cover = 0.46f, Glow = 0.35f, Stars = 1, Exposure = 1.25f, Streaks = 0.10f, Seed = 11 } },
            { "sky_harbor", new Air { High = L("33307c") * 0.95f, Mid = L("8a4a98") * 0.95f, Low = L("ff9060") * 1.10f, Sun = L("ff7a50") * 5.0f, Top = L("4a3f98") * 0.50f, Under = L("7a4490") * 0.50f, Ray = normalize(float3(-0.60f, 0.12f, 0.45f)), Disc = float2(0.30f, 0.06f), Cover = 0.49f, Glow = 0.9f, Stars = 0.15f, Exposure = 1.2f, Streaks = 0.30f, Seed = 23 } },
            { "sky_night", new Air { High = L("080c2c") * 0.9f, Mid = L("1c2468") * 0.9f, Low = L("5a3a94") * 0.9f, Sun = L("90a8ff") * 1.7f, Top = L("3a4a98") * 0.40f, Under = L("4a3488") * 0.45f, Ray = normalize(float3(0.4f, 0.55f, 0.35f)), Disc = float2(0.72f, 0.72f), Cover = 0.47f, Glow = 0.25f, Stars = 1, Exposure = 1.2f, Streaks = 0.15f, Seed = 37 } },
            { "sky_old", new Air { High = L("5a4a98") * 0.95f, Mid = L("e8706a") * 0.95f, Low = L("ffb45c") * 1.25f, Sun = L("ffa050") * 5.4f, Top = L("6a4a90") * 0.60f, Under = L("a8506a") * 0.55f, Ray = normalize(float3(-0.60f, 0.12f, 0.42f)), Disc = float2(0.36f, 0.05f), Cover = 0.48f, Glow = 1.0f, Stars = 0, Exposure = 1.15f, Streaks = 0.35f, Seed = 5 } },
        };

        private const int NX = 256, NY = 32, NZ = 256; private const float Wide = 26f;

        [BurstCompile(CompileSynchronously = true, DisableSafetyChecks = true, FloatMode = FloatMode.Fast)]
        private struct Brew : IJobParallelFor
        {
            [WriteOnly] public NativeArray<float> To; public int Seed;
            public void Execute(int i)
            {
                float3 p = float3(i % NX, i / NX % NY, i / (NX * NY)) / float3(NX, NY, NZ); int3 a = int3(9, 1, 9), b = int3(24, 2, 24), c = int3(56, 5, 56), d = int3(124, 11, 124);
                float big = Weave.Value(p * float3(5, 1, 5), int3(5, 1, 5), Seed) * 0.55f + Weave.Value(p * float3(11, 2, 11), int3(11, 2, 11), Seed + 3) * 0.45f, l = Weave.Lumps(p * a, a, Seed + 7) * 0.50f + Weave.Lumps(p * b, b, Seed + 13) * 0.28f + Weave.Lumps(p * c, c, Seed + 19) * 0.15f + Weave.Lumps(p * d, d, Seed + 29) * 0.07f; To[i] = big * 0.55f + l * 0.62f;
            }
        }

        [BurstCompile(CompileSynchronously = true, DisableSafetyChecks = true, FloatMode = FloatMode.Fast)]
        private struct March : IJobParallelFor
        {
            [ReadOnly] public NativeArray<float> Fog; [WriteOnly] public NativeArray<Color32> To; public Air A; public int W, H;
            private const float Y0 = 0.50f, Y1 = 2.70f;
            private float Dense(float3 p)
            {
                float h = (p.y - Y0) / (Y1 - Y0); if (h <= 0 || h >= 1) return 0; float3 q = float3(p.x / Wide, h * 0.96875f, p.z / Wide); q.xz -= floor(q.xz); float fx = q.x * NX, fy = q.y * (NY - 1), fz = q.z * NZ; int x0 = (int)fx, y0 = (int)fy, z0 = (int)fz; float3 f = float3(fx - x0, fy - y0, fz - z0); x0 %= NX; z0 %= NZ; int x1 = (x0 + 1) % NX, y1 = min(y0 + 1, NY - 1), z1 = (z0 + 1) % NZ; const int s = NX * NY;
                float n = lerp(lerp(lerp(Fog[x0 + y0 * NX + z0 * s], Fog[x1 + y0 * NX + z0 * s], f.x), lerp(Fog[x0 + y1 * NX + z0 * s], Fog[x1 + y1 * NX + z0 * s], f.x), f.y), lerp(lerp(Fog[x0 + y0 * NX + z1 * s], Fog[x1 + y0 * NX + z1 * s], f.x), lerp(Fog[x0 + y1 * NX + z1 * s], Fog[x1 + y1 * NX + z1 * s], f.x), f.y), f.z);
                float form = smoothstep(0f, 0.20f, h) * (1 - 0.50f * h - 0.50f * h * h); return saturate((n - (1 - A.Cover) - (1 - form) * 0.42f) * 7f);
            }
            public void Execute(int i)
            {
                float u = (i % W + 0.5f) / W, v = (i / W + 0.5f) / H; float3 sky = lerp(A.Low, A.Mid, smoothstep(0, 0.42f, v)); sky = lerp(sky, A.High, smoothstep(0.30f, 1.05f, v)); float du = abs(u - A.Disc.x); du = min(du, 1 - du) * 4f; float dv = v - A.Disc.y, far = du * du + dv * dv * 1.8f; float3 glow = A.Sun * (0.16f * exp(-far * 3.2f) + 0.35f * exp(-far * 26f)) * A.Glow; sky += glow;
                if (A.Stars > 0 && v > 0.25f) { int sx = i % W, sy = i / W; float r = Weave.Dot(sx, sy, A.Seed + 77); if (r > 0.9988f) sky += float3(0.8f, 0.85f, 1f) * ((r - 0.9988f) * 700f * A.Stars * smoothstep(0.25f, 0.8f, v)); }
                // thin streaks high above
                float2 st = float2(u, v); float cir = Weave.Fbm(st * float2(1, 1) + float2(0, 0), 6, 1, A.Seed) * 0.35f + Weave.Value(float3(u * 14, v * 30 + u * 0f, 0.5f), int3(14, 64, 4), A.Seed + 5) * 0.4f + Weave.Value(float3(u * 34, v * 85, 0.5f), int3(34, 128, 4), A.Seed + 9) * 0.25f; float thin = smoothstep(0.50f, 0.85f, cir) * A.Streaks * smoothstep(0.2f, 0.5f, v); sky = lerp(sky, A.Sun * 0.16f + A.Top, thin);
                // four banks of clouds, the highest one is the nearest
                float3 c = 0; float pass = 1; float look = saturate(A.Ray.z), hg = 0.55f + 0.9f * look * exp(-far * 1.6f);
                for (int bank = 0; bank < 4 && pass > 0.02f; bank++)
                {
                    float scale = bank < 2 ? 1 : bank == 2 ? 2 : 4, foot = bank == 0 ? 0.66f : bank == 1 ? 0.26f : bank == 2 ? 0.10f : 0.025f, air = bank == 0 ? 0.04f : bank == 1 ? 0.14f : bank == 2 ? 0.40f : 0.66f; float3 p0 = float3(u * Wide * scale + bank * 7.3f, Y0 + (v - foot) * 6.5f * scale, bank * 6.5f); int sc = (int)scale; p0.y += (Weave.Value(float2(u * 3 * scale, bank), 3 * sc, A.Seed + bank) - 0.5f) * 0.55f + (Weave.Value(float2(u * 13 * scale, bank), 13 * sc, A.Seed + bank + 5) - 0.5f) * 0.30f + (Weave.Value(float2(u * 41 * scale, bank), 41 * sc, A.Seed + bank + 9) - 0.5f) * 0.14f; if (p0.y <= Y0 || p0.y >= Y1) continue; const int steps = 44; const float ds = 3.4f / steps;
                    float t = ds * Weave.Dot(i % W, i / W, bank); for (int k = 0; k < steps && pass > 0.02f; k++, t += ds)
                    {
                        float3 p = p0 + float3(0, 0, t); float d = Dense(p); if (d <= 0.001f) continue; float sum = 0, wob = 0.6f + 0.8f * Weave.Dot(i % W, i / W, 100 + k); for (int q = 1; q <= 5; q++) sum += Dense(p + A.Ray * (0.055f * q * q * wob)) * (0.11f * (q - 0.4f)); float h = saturate((p.y - Y0) / (Y1 - Y0)), sun = exp(-sum * 6.5f) * 0.88f + 0.12f * exp(-sum * 1.5f), powder = 1 - 0.5f * exp(-d * 3f);
                        float3 light = A.Sun * (sun * hg * powder) + lerp(A.Under, A.Top, smoothstep(0, 0.6f, h)) * (0.55f + 0.45f * h); light = lerp(light, lerp(A.Low, A.Mid, saturate(v * 2.4f)) + glow * 0.7f, air); float a = 1 - exp(-d * ds * 5.5f); c += light * (a * pass); pass *= 1 - a;
                    }
                }
                c += sky * pass; c *= A.Exposure; c = saturate(c * (2.51f * c * 0.52f + 0.03f) / (c * (2.43f * c * 0.52f + 0.59f) + 0.14f) * 1.02f); c = pow(max(c, 0), 1 / 2.2f); float grain = (Weave.Dot(i % W, i / W, 9) - 0.5f) / 255f; c = saturate(c + grain); To[i] = new Color32((byte)(c.x * 255 + 0.5f), (byte)(c.y * 255 + 0.5f), (byte)(c.z * 255 + 0.5f), 255);
            }
        }

        /// <summary>"name,name" or "all"; width in pixels (0 = 2048).</summary>
        public static string Render(string names, string folder, string width)
        {
            string log = ""; int w = int.Parse(width); if (w <= 0) w = 2048; int h = w / 4;
            foreach (var p in All) { if (names != "all" && !names.Split(',').Contains(p.Key)) continue; var clock = System.Diagnostics.Stopwatch.StartNew(); var fog = new NativeArray<float>(NX * NY * NZ, Allocator.TempJob); new Brew { To = fog, Seed = p.Value.Seed }.Schedule(fog.Length, 256).Complete(); var px = new NativeArray<Color32>(w * h, Allocator.TempJob); new March { Fog = fog, To = px, A = p.Value, W = w, H = h }.Schedule(w * h, 64).Complete(); var t = new Texture2D(w, h, TextureFormat.RGBA32, false); t.SetPixelData(px, 0); t.Apply(); File.WriteAllBytes(folder + "/" + p.Key + ".png", t.EncodeToPNG()); Object.DestroyImmediate(t); px.Dispose(); fog.Dispose(); log += p.Key + " " + clock.ElapsedMilliseconds + " ms\n"; }
            return log;
        }
    }
}
