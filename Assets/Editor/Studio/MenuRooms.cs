using Unity.Mathematics;
using UnityEngine;

namespace Studio
{
    /// <summary>Backgrounds of the menu, built from the sets of the arenas.</summary>
    public static partial class Arenas
    {
        /// <summary>The ring of the character selection: x = to the side, z = towards the camera. The menu stands its fighters here.</summary>
        private static readonly Vector3 Podium = new Vector3(0.38f, 0, 5.45f);

        /// <summary>The fight club with a glowing ring in front of the fence. size = "width x height", 2:1.</summary>
        public static string Garage(string file, string size, string samples)
        {
            Kit k = Cellar(); Hall(k, -11, 11, 3); Fence(k, -7.5f, 7.5f, 2.6f, -0.75f); k.Floor(-20, 20, 0, 12, 0.004f, k.Asphalt("1c1a28", 0.30f, 1.6f));
            Violet(k, -4.6f, 3.3f, -2.4f, 2.4f); Violet(k, 4.9f, 3.45f, -2.8f, 2.4f, "ff40c0"); Violet(k, 0.4f, 3.2f, -5.2f, 2.2f, "ff40c0"); Violet(k, -8f, 3.3f, -4.6f, 2f, "40a0ff"); Violet(k, 8.6f, 3.2f, -4.6f, 2f, "40a0ff"); k.Neon(new[] { V(-7.5f, 0.16f, -0.86f), V(7.5f, 0.16f, -0.86f) }, "b040ff", 7, 0.014f, 3f);
            k.Shade(-3.4f, 3.9f, -0.2f, "ffc888", 14, 0, 1.6f, 1.2f); k.Shade(4.0f, 3.9f, -0.2f, "ffc888", 14, 0, 1.6f, 1.2f);
            k.Crate(-4.3f, 0, -0.35f, 0.7f, yaw: 4, h: 0.6f); SportBag(k, -4.3f, 0.6f, -0.35f); k.Barrel(4.6f, -0.40f, "8a3a2a"); k.Barrel(5.25f, -0.32f, "4a4a78"); k.Crate(3.7f, 0, -0.35f, 0.55f, "7a3a30", "5a2a24", 6);
            foreach (var (r, hex, thick, power) in new[] { (1.27f, "40e0ff", 0.022f, 10f), (1.02f, "ff48d0", 0.012f, 8f) })
            {
                var ring = new Vector3[72]; for (int i = 0; i < ring.Length; i++) { float a = i * Mathf.PI * 2 / ring.Length; ring[i] = Podium + V(Mathf.Cos(a) * r, 0.02f, Mathf.Sin(a) * r); } k.Neon(ring, hex, power, thick, 3f, true);
            }
            k.Spot(Podium + V(0, 7f, 0.4f), V(0, -1, -0.05f), 26, "a8d8ff", 60, 0.2f);
            Film f = Club; f.FogFrom = 15.5f; f.FogDepth = 13f; return Wide2(k, new View { Eye = new float3(0, 1.6f, 14), Corner = new float3(-6.5f, -1.7f, 0), Right = new float3(13, 0, 0), Up = new float3(0, 6.5f, 0), Near = 3 }, f, file, size, samples);
        }

        /// <summary>One of the arenas with more ground in front of it.</summary>
        public static string Front(string arena, string file, string size, string samples)
        {
            Scene s = All[arena]; Kit k = s.Mood(); s.Build(k); k.Floor(-20, 20, 0.02f, 12, 0.004f, k.Asphalt("1c1a28", 0.26f, 1.7f)); return Wide2(k, new View { Eye = new float3(0, 1.6f, 14), Corner = new float3(-4.6f, -0.95f, 0), Right = new float3(9.2f, 0, 0), Up = new float3(0, 4.6f, 0), Near = 3 }, s.Film, file, size, samples);
        }

        private static string Wide2(Kit k, View v, Film f, string file, string size, string samples) { string[] n = size.Split('x'); using (var p = Plate.Shoot(k, v, int.Parse(n[0]), int.Parse(n[1]), int.Parse(samples), 4)) return p.Save(file, f, new Color(0.05f, 0.03f, 0.12f)); }
    }
}
