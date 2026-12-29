using System;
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
    /// <summary>How the finished light becomes a picture.</summary>
    public struct Film
    {
        public float Exposure, Contrast, Saturation, Bloom, BloomFrom, FogFrom, FogDepth, Lift; public float3 Fog, Shade, Tint; public int Smooth;
        public static Film Night => new Film { Exposure = 1f, Contrast = 1.06f, Saturation = 1.18f, Bloom = 0.10f, BloomFrom = 1.1f, FogFrom = 19f, FogDepth = 60f, Fog = Kit.Lin("3b2470") * 0.6f, Shade = Kit.Lin("2a1650") * 0.05f, Tint = 1, Smooth = 4 };
    }

    /// <summary>An exposed but not yet developed picture.</summary>
    public sealed class Plate : IDisposable
    {
        public readonly int W, H; public NativeArray<float4> Light, Base, Normal, Glow; public string Report;
        private Plate(int w, int h) { W = w; H = h; Light = New(); Base = New(); Normal = New(); Glow = New(); }
        private NativeArray<float4> New() => new NativeArray<float4>(W * H, Allocator.TempJob);
        public void Dispose() { Light.Dispose(); Base.Dispose(); Normal.Dispose(); Glow.Dispose(); }

        /// <summary>The place of the arenas: the picture stands at z = 0 on the ground, the eye where the camera of the game is.</summary>
        public static View Stage(float width, float height, float slit = 0, float eyeX = 0, float bottom = 0) => new View { Eye = new float3(eyeX, 1.79f, 17.4f), Corner = new float3(-width * 0.5f, bottom, 0), Right = new float3(width, 0, 0), Up = new float3(0, height, 0), Slit = slit, Near = 14f };

        /// <summary>Usual camera. size = visible height at the target.</summary>
        public static View Camera(Vector3 target, float yaw, float pitch, float size, float fov, float aspect, float roll = 0)
        {
            Quaternion q = Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(-pitch, 0, 0); Vector3 from = q * Vector3.forward, right = q * Quaternion.Euler(0, 0, roll) * Vector3.right, up = q * Quaternion.Euler(0, 0, roll) * Vector3.up; float d = size * 0.5f / Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad); Vector3 r = right * (size * aspect), u = up * size;
            return new View { Eye = target + from * d, Corner = target - r * 0.5f - u * 0.5f, Right = r, Up = u, Near = Mathf.Max(0.05f, d - 6) };
        }

        public static Plate Shoot(Kit kit, View view, int w, int h, int samples, int depth = 3, float fine = 0.0025f, uint seed = 1)
        {
            var clock = System.Diagnostics.Stopwatch.StartNew(); int n = kit.Tris.Count; const Allocator tmp = Allocator.TempJob; var plate = new Plate(w, h);
            var lo = new NativeArray<float3>(n, tmp); var hi = new NativeArray<float3>(n, tmp); for (int i = 0; i < n; i++) { Tri t = kit.Tris[i]; float3 b = t.A + t.U, c = t.A + t.V; lo[i] = min(t.A, min(b, c)) - 1e-5f; hi[i] = max(t.A, max(b, c)) + 1e-5f; }
            var order = new NativeArray<int>(n, tmp); var nodes = new NativeArray<Node>(n * 2 + 2, tmp); var used = new NativeArray<int>(1, tmp); new GrowTree { Lo = lo, Hi = hi, Order = order, Nodes = nodes, Used = used }.Schedule().Complete();
            var tris = new NativeArray<Tri>(n, tmp); var skins = new NativeArray<Skin>(n, tmp); for (int i = 0; i < n; i++) { tris[i] = kit.Tris[order[i]]; skins[i] = kit.Skins[order[i]]; } lo.Dispose(); hi.Dispose(); order.Dispose(); used.Dispose(); long grown = clock.ElapsedMilliseconds;
            NativeArray<T> Copy<T>(System.Collections.Generic.List<T> l) where T : struct => new NativeArray<T>(l.Count == 0 ? new T[1] : l.ToArray(), tmp);
            var surfs = Copy(kit.Surfs); var lamps = kit.Lamps.Count == 0 ? new NativeArray<Lamp>(0, tmp) : Copy(kit.Lamps); var prints = Copy(kit.Prints); var pics = Copy(kit.Pics); var px = new NativeArray<Color32>(Mathf.Max(1, kit.Pixels.Sum(p => p.Length)), tmp); int at = 0; foreach (var p in kit.Pixels) { NativeArray<Color32>.Copy(p, 0, px, at, p.Length); at += p.Length; }
            new Trace { Tris = tris, Skins = skins, Nodes = nodes, Surfs = surfs, Lamps = lamps, Prints = prints, Pics = pics, Pixels = px, View = view, Sky = kit.Sky, W = w, H = h, Samples = samples, Depth = depth, Seed = seed, Fine = fine, Light = plate.Light, Base = plate.Base, Normal = plate.Normal, Glow = plate.Glow }.Schedule(w * h, 48).Complete();
            tris.Dispose(); skins.Dispose(); nodes.Dispose(); surfs.Dispose(); lamps.Dispose(); prints.Dispose(); pics.Dispose(); px.Dispose(); plate.Report = $"{n} triangles, {kit.Lamps.Count} lamps, tree {grown} ms, light {clock.ElapsedMilliseconds - grown} ms"; return plate;
        }

        // ------------------------------------------------------------------------------------------------ developing

        /// <summary>Takes the grain out of the light; edges, joints and folds stay.</summary>
        [BurstCompile(CompileSynchronously = true, DisableSafetyChecks = true, FloatMode = FloatMode.Fast)]
        private struct Calm : IJobParallelFor
        {
            [ReadOnly] public NativeArray<float4> From, Normal, Base; [WriteOnly] public NativeArray<float4> To; public int W, H, Step; public float Power;
            public void Execute(int i)
            {
                float4 c = From[i], n = Normal[i]; if (Base[i].w <= 0) { To[i] = c; return; } int x = i % W, y = i / W; float3 lum = float3(0.3f, 0.59f, 0.11f); float l = dot(c.xyz, lum), var = 0, vw = 0; for (int b = -1; b <= 1; b++) for (int a = -1; a <= 1; a++) { int p = clamp(x + a, 0, W - 1) + clamp(y + b, 0, H - 1) * W; var += From[p].w; vw += 1; } float dev = 1f / (Power * sqrt(max(0, var / vw)) + 0.004f + l * 0.012f);
                float4 sum = 0; float all = 0;
                for (int b = -2; b <= 2; b++) for (int a = -2; a <= 2; a++)
                    {
                        int px = x + a * Step, py = y + b * Step; if (px < 0 || py < 0 || px >= W || py >= H) continue; int p = py * W + px; if (Base[p].w <= 0) continue; float k = (a == 0 ? 0.375f : abs(a) == 1 ? 0.25f : 0.0625f) * (b == 0 ? 0.375f : abs(b) == 1 ? 0.25f : 0.0625f); float4 m = Normal[p], q = From[p];
                        float e = max(0, dot(n.xyz, m.xyz)); e *= e; e *= e; e *= e; e *= e; e *= e; k *= e * exp(-abs(n.w - m.w) * 14f / (Step + 1) - abs(l - dot(q.xyz, lum)) * dev); sum += float4(q.xyz * k, q.w * k * k); all += k;
                    }
                To[i] = all > 1e-6f ? float4(sum.xyz / all, sum.w / (all * all)) : c;
            }
        }

        [BurstCompile(CompileSynchronously = true, DisableSafetyChecks = true, FloatMode = FloatMode.Fast)]
        private struct Mixdown : IJobParallelFor
        {
            [ReadOnly] public NativeArray<float4> Light, Base, Normal, Glow; [WriteOnly] public NativeArray<float4> To; public Film F;
            public void Execute(int i) { float4 b = Base[i]; float3 c = Light[i].xyz * max(b.xyz, 0.035f) + Glow[i].xyz; float fog = 1 - exp(-max(0, Normal[i].w - F.FogFrom) / F.FogDepth); c = lerp(c, F.Fog, fog); To[i] = float4(c * b.w, b.w); }
        }

        /// <summary>Glare around bright spots: a pyramid of blurred copies.</summary>
        [BurstCompile(CompileSynchronously = true, DisableSafetyChecks = true, FloatMode = FloatMode.Fast)]
        private struct Glare : IJob
        {
            [ReadOnly] public NativeArray<float4> From; public NativeArray<float3> To; public int W, H; public float Above;
            public void Execute()
            {
                int levels = 7; var off = new NativeArray<int3>(levels + 1, Allocator.Temp); int all = 0; for (int l = 0, w = W / 2, h = H / 2; l < levels; l++, w = max(2, w / 2), h = max(2, h / 2)) { off[l] = int3(all, w, h); all += w * h; } var px = new NativeArray<float3>(all, Allocator.Temp); var tmp = new NativeArray<float3>(W * H / 4 + 4, Allocator.Temp);
                for (int l = 0; l < levels; l++)
                {
                    int3 o = off[l]; for (int y = 0; y < o.z; y++) for (int x = 0; x < o.y; x++) { float3 s = 0; for (int b = 0; b < 2; b++) for (int a = 0; a < 2; a++) { if (l == 0) { float3 c = From[min(H - 1, y * 2 + b) * W + min(W - 1, x * 2 + a)].xyz; float m = cmax(c); s += c * (max(0, m - Above) / max(m, 1e-4f)); } else { int3 u = off[l - 1]; s += px[u.x + min(u.z - 1, y * 2 + b) * u.y + min(u.y - 1, x * 2 + a)]; } } px[o.x + y * o.y + x] = min(s * 0.25f, 40f); }
                }
                for (int l = 0; l < levels; l++) for (int pass = 0; pass < 2; pass++)
                    {
                        int3 o = off[l]; for (int y = 0; y < o.z; y++) for (int x = 0; x < o.y; x++) { float3 s = 0; for (int k = -2; k <= 2; k++) { float w = k == 0 ? 0.4f : abs(k) == 1 ? 0.24f : 0.06f; int q = pass == 0 ? y * o.y + clamp(x + k, 0, o.y - 1) : clamp(y + k, 0, o.z - 1) * o.y + x; s += px[o.x + q] * w; } tmp[y * o.y + x] = s; } for (int i = 0; i < o.y * o.z; i++) px[o.x + i] = tmp[i];
                    }
                for (int l = levels - 2; l >= 0; l--) { int3 o = off[l], u = off[l + 1]; for (int y = 0; y < o.z; y++) for (int x = 0; x < o.y; x++) px[o.x + y * o.y + x] += At(px, u, (x + 0.5f) / o.y, (y + 0.5f) / o.z) * 0.68f; }
                for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) To[y * W + x] = At(px, off[0], (x + 0.5f) / W, (y + 0.5f) / H) / 4f;
            }
            private static float3 At(NativeArray<float3> px, int3 o, float u, float v) { float x = clamp(u * o.y - 0.5f, 0, o.y - 1.001f), y = clamp(v * o.z - 0.5f, 0, o.z - 1.001f); int a = (int)x, b = (int)y; float2 f = float2(x - a, y - b); int i = o.x + b * o.y + a; return lerp(lerp(px[i], px[i + 1], f.x), lerp(px[i + o.y], px[i + o.y + 1], f.x), f.y); }
        }

        [BurstCompile(CompileSynchronously = true, DisableSafetyChecks = true, FloatMode = FloatMode.Fast)]
        private struct Print : IJobParallelFor
        {
            [ReadOnly] public NativeArray<float4> From; [ReadOnly] public NativeArray<float3> Glare; [WriteOnly] public NativeArray<Color32> To; public Film F;
            private static float3 Curve(float3 x) { x *= 0.72f; return saturate(x * (2.51f * x + 0.03f) / (x * (2.43f * x + 0.59f) + 0.14f)); }
            public void Execute(int i)
            {
                float4 c = From[i]; float3 g = Glare[i] * F.Bloom; float a = c.w, more = saturate(cmax(1 - exp(-g * F.Exposure * 1.1f))) * 0.8f; float all = a + (1 - a) * more; float3 x = (c.xyz + g) / max(all, 0.01f); x = x * F.Tint * F.Exposure + F.Shade; x = Curve(x); x = pow(max(x, 0), 1 / 2.2f);
                x = saturate((x - 0.45f) * F.Contrast + 0.45f + F.Lift); float l = dot(x, float3(0.3f, 0.59f, 0.11f)); x = saturate(lerp(l, x, F.Saturation)); To[i] = new Color32((byte)(x.x * 255 + 0.5f), (byte)(x.y * 255 + 0.5f), (byte)(x.z * 255 + 0.5f), (byte)(saturate(all) * 255 + 0.5f));
            }
        }

        public Texture2D Develop(Film f)
        {
            var a = new NativeArray<float4>(Light, Allocator.TempJob); var b = New(); for (int k = 0; k < f.Smooth; k++) { new Calm { From = a, To = b, Normal = Normal, Base = Base, W = W, H = H, Step = 1 << k, Power = k == 0 ? 3.2f : 2.4f }.Schedule(W * H, 256).Complete(); var c = a; a = b; b = c; }
            new Mixdown { Light = a, Base = Base, Normal = Normal, Glow = Glow, To = b, F = f }.Schedule(W * H, 256).Complete(); var glare = new NativeArray<float3>(W * H, Allocator.TempJob); new Glare { From = b, To = glare, W = W, H = H, Above = f.BloomFrom }.Schedule().Complete();
            var px = new NativeArray<Color32>(W * H, Allocator.TempJob); new Print { From = b, Glare = glare, To = px, F = f }.Schedule(W * H, 256).Complete(); var t = new Texture2D(W, H, TextureFormat.RGBA32, false, true); t.SetPixelData(px, 0); t.Apply(false); px.Dispose(); glare.Dispose(); a.Dispose(); b.Dispose(); return t;
        }

        /// <summary>Only the light that falls on the things of the picture, without their colours; 0.5 = "full".</summary>
        public void SaveLight(string file, float exposure)
        {
            var a = new NativeArray<float4>(Light, Allocator.TempJob); var b = New(); for (int k = 0; k < 4; k++) { new Calm { From = a, To = b, Normal = Normal, Base = Base, W = W, H = H, Step = 1 << k, Power = 3f }.Schedule(W * H, 256).Complete(); var c = a; a = b; b = c; }
            var t = new Texture2D(W, H, TextureFormat.RGB24, false, true); var px = new Color[W * H]; for (int i = 0; i < px.Length; i++) { float3 l = pow(max(a[i].xyz * exposure, 0), 1 / 2.2f) * 0.5f; px[i] = new Color(l.x, l.y, l.z); } t.SetPixels(px); File.WriteAllBytes(file, t.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(t); a.Dispose(); b.Dispose();
        }

        /// <summary>back: colour behind transparent places, or null to keep them.</summary>
        public string Save(string file, Film f, Color? back = null)
        {
            Texture2D t = Develop(f); if (back.HasValue) { Color32[] p = t.GetPixels32(); Color32 k = back.Value; for (int i = 0; i < p.Length; i++) { float q = p[i].a / 255f; p[i] = new Color32((byte)Mathf.Lerp(k.r, p[i].r, q), (byte)Mathf.Lerp(k.g, p[i].g, q), (byte)Mathf.Lerp(k.b, p[i].b, q), 255); } t.SetPixels32(p); t.Apply(); }
            File.WriteAllBytes(file, t.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(t); return Path.GetFileName(file) + ": " + Report;
        }
    }
}
