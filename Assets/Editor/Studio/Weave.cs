using Unity.Mathematics;
using static Unity.Mathematics.math;

namespace Studio
{
    /// <summary>Noise that repeats without a seam. "per" = cells until it starts again.</summary>
    internal static class Weave
    {
        public static uint Mix(int x, int y, int z) { uint h = (uint)x * 374761393u + (uint)y * 668265263u + (uint)z * 2246822519u; h = (h ^ (h >> 13)) * 1274126177u; h = (h ^ (h >> 15)) * 3266489917u; return h ^ (h >> 16); }
        public static float Dot(int x, int y, int z) => (Mix(x, y, z) & 0xffffff) / 16777215f;
        private static int Mod(int a, int b) { int m = a % b; return m < 0 ? m + b : m; }

        public static float Value(float2 p, int per, int seed)
        {
            int2 i = (int2)floor(p); float2 f = p - i; f = f * f * f * (f * (f * 6 - 15) + 10); int x0 = Mod(i.x, per), x1 = Mod(i.x + 1, per), y0 = Mod(i.y, per), y1 = Mod(i.y + 1, per);
            return lerp(lerp(Dot(x0, y0, seed), Dot(x1, y0, seed), f.x), lerp(Dot(x0, y1, seed), Dot(x1, y1, seed), f.x), f.y);
        }
        /// <summary>uv 0..1 over the whole tile.</summary>
        public static float Fbm(float2 uv, int per, int octaves, int seed) { float s = 0, a = 0.5f, all = 0; for (int i = 0; i < octaves; i++) { s += a * Value(uv * per, per, seed + i * 17); all += a; a *= 0.5f; per *= 2; } return s / all; }

        /// <summary>Cells: x = distance to the nearest edge, y = random number of the cell.</summary>
        public static float2 Cells(float2 uv, int per, int seed)
        {
            float2 p = uv * per; int2 i = (int2)floor(p); float2 f = p - i, best = 0; float d1 = 9, id = 0; int2 at = 0;
            for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) { int cx = Mod(i.x + x, per), cy = Mod(i.y + y, per); float2 q = float2(x, y) + float2(Dot(cx, cy, seed), Dot(cx, cy, seed + 1)) - f; float d = dot(q, q); if (d < d1) { d1 = d; best = q; id = Dot(cx, cy, seed + 2); at = int2(x, y); } }
            float edge = 9; for (int y = -2; y <= 2; y++) for (int x = -2; x <= 2; x++) { int2 c = at + int2(x, y); int cx = Mod(i.x + c.x, per), cy = Mod(i.y + c.y, per); float2 q = float2(c.x, c.y) + float2(Dot(cx, cy, seed), Dot(cx, cy, seed + 1)) - f; float2 r = q - best; if (dot(r, r) > 1e-5f) edge = min(edge, dot(0.5f * (q + best), normalize(r))); }
            return float2(edge, id);
        }

        public static float Value(float3 p, int3 per, int seed)
        {
            int3 i = (int3)floor(p); float3 f = p - i; f = f * f * (3 - 2 * f); int x0 = Mod(i.x, per.x), x1 = Mod(i.x + 1, per.x), y0 = Mod(i.y, per.y), y1 = Mod(i.y + 1, per.y), z0 = Mod(i.z, per.z) * 131 + seed, z1 = Mod(i.z + 1, per.z) * 131 + seed;
            return lerp(lerp(lerp(Dot(x0, y0, z0), Dot(x1, y0, z0), f.x), lerp(Dot(x0, y1, z0), Dot(x1, y1, z0), f.x), f.y), lerp(lerp(Dot(x0, y0, z1), Dot(x1, y0, z1), f.x), lerp(Dot(x0, y1, z1), Dot(x1, y1, z1), f.x), f.y), f.z);
        }
        /// <summary>1 in the middle of round lumps, 0 between them.</summary>
        public static float Lumps(float3 p, int3 per, int seed)
        {
            int3 i = (int3)floor(p); float3 f = p - i; float d = 9; for (int z = -1; z <= 1; z++) for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) { int cx = Mod(i.x + x, per.x), cy = Mod(i.y + y, per.y), cz = Mod(i.z + z, per.z) * 131 + seed; float3 q = float3(x, y, z) + float3(Dot(cx, cy, cz), Dot(cx, cy, cz + 41), Dot(cx, cy, cz + 83)) - f; d = min(d, dot(q, q)); }
            return saturate(1 - sqrt(d));
        }
    }
}
