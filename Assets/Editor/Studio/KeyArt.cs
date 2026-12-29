using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Studio
{
    /// <summary>Big pictures with fighters: title art, garage, shop.</summary>
    public static class KeyArt
    {
        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        private static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);

        /// <summary>"muscle=value;muscle=value"; "fists" closes both hands, "fist L"/"fist R" one of them.</summary>
        public static (string, float)[] Muscles(string text)
        {
            var l = new List<(string, float)>(); foreach (string part in text.Split(';'))
            {
                string p = part.Trim(); if (p == "" || p.StartsWith("wind")) continue; if (p.StartsWith("fists")) l.AddRange(p.Length > 6 ? Cast.Fists(F(p.Substring(6))) : Cast.Fists()); else if (p == "fist L") l.AddRange(Cast.Fists().Where(q => q.Item1.StartsWith("Left"))); else if (p == "fist R") l.AddRange(Cast.Fists().Where(q => q.Item1.StartsWith("Right"))); else { string[] kv = p.Split('='); l.Add((kv[0].Trim(), F(kv[1]))); }
            }
            return l.ToArray();
        }

        public struct Shot { public float Yaw, Pitch, Size, Fov, X, Y, Z, Roll; public static Shot Parse(string s) { float[] v = s.Split(',').Select(F).ToArray(); return new Shot { Yaw = v[0], Pitch = v[1], Size = v[2], Fov = v[3], X = v[4], Y = v[5], Z = v.Length > 6 ? v[6] : 0, Roll = v.Length > 7 ? v[7] : 0 }; } }

        /// <summary>One fighter, transparent around. The lamps stand relative to the camera.</summary>
        /// <summary>"wind x y z wave turns" in the text of the muscles: how the ribbons fly.</summary>
        private static void Wind(GameObject go, string text) { foreach (string p in text.Split(';').Select(q => q.Trim()).Where(q => q.StartsWith("wind "))) { float[] v = p.Split(' ').Skip(1).Select(F).ToArray(); Cast.Blow(go, V(v[0], v[1], v[2]), v.Length > 3 ? v[3] : 0.35f, v.Length > 4 ? v[4] : 0.9f); } }
        public static Plate Figure(string fighter, string clip, string fix, float turn, Shot c, string key, string left, string right, int w, int h, int samples, float keyPower = 2.4f, float rim = 6.5f)
        {
            GameObject go = Cast.Pose(fighter, clip == "" ? null : clip, Muscles(fix)); Wind(go, fix); try
            {
                var k = new Kit { Round = 1, Sky = new Sky { Top = Kit.Lin("5a5090") * 0.5f, Side = Kit.Lin("604a88") * 0.5f, Low = Kit.Lin("4a2a68") * 0.55f, Front = Kit.Lin("7a6ea8") * 0.55f } }; k.Actor(go, Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(0, turn, 0), Vector3.one), 2048); Quaternion q = Quaternion.Euler(0, c.Yaw, 0); Vector3 f = q * Vector3.forward, r = q * Vector3.right, u = Vector3.up;
                k.Sun(f * 1.00f - r * 0.30f + u * 0.34f, key, keyPower, 0.20f); k.Sun(f * 0.9f + r * 0.6f + u * 0.1f, "c8b0ff", keyPower * 0.22f, 0.4f); k.Sun(-f * 0.80f - r * 0.85f + u * 0.35f, left, rim, 0.12f); k.Sun(-f * 1.05f + r * 0.70f + u * 0.40f, right, rim * 0.9f, 0.10f); k.Sun(f * 0.1f - r - u * 0.25f, left, rim * 0.08f, 0.4f); k.Sun(f * 0.05f + r - u * 0.35f, right, rim * 0.05f, 0.4f);
                return Plate.Shoot(k, Plate.Camera(V(c.X, c.Y, c.Z), c.Yaw, c.Pitch, c.Size, c.Fov, w / (float)h, c.Roll), w, h, samples, 3, 0.0006f);
            }
            finally { Object.DestroyImmediate(go); }
        }
        public static Film Ink { get { Film f = Film.Night; f.Exposure = 1.15f; f.FogFrom = 1000; f.Bloom = 0.05f; f.Contrast = 1.10f; f.Saturation = 1.10f; f.Shade = Kit.Lin("201038") * 0.03f; return f; } }

        /// <summary>One figure for a picture that is put together later. colours = "key,left,right".</summary>
        public static string Layer(string file, string fighter, string clip, string muscles, string turn, string shot, string size, string colours)
        {
            int[] s = size.Split('x').Select(int.Parse).ToArray(); string[] c = colours.Split(','); using (var p = Figure(fighter, clip, muscles, F(turn), Shot.Parse(shot), c[0], c[1], c[2], s[0], s[1], s[2])) return p.Save(file, Ink);
        }

        /// <summary>A wet street between towers full of neon, the background of the title picture.</summary>
        public static string Street(string file, string size, string seed)
        {
            int[] n = size.Split('x').Select(int.Parse).ToArray(); var k = new Kit { Sky = new Sky { Top = Kit.Lin("1a1450") * 0.5f, Side = Kit.Lin("4a1e78") * 0.6f, Low = Kit.Lin("120a20") * 0.4f, Front = Kit.Lin("2a1c50") * 0.4f } }; k.Dice(int.Parse(seed)); k.Floor(-60, 60, -140, 14, 0, k.Asphalt("17141f", 0.34f, 1.6f));
            string[] panes = { "ff3cc0", "3a7cff", "9a48ff", "ff5a90", "38c8ff", "c04aff", "ffb060" };
            foreach (int side in new[] { -1, 1 })
            {
                float z = 6; int i = 0; while (z > -120)
                {
                    float deep = k.Rnd(7, 12), high = k.Rnd(13, 34) + (z < -50 ? 14 : 0), x = side * (k.Rnd(6.6f, 8.4f) + 6); string pane = panes[(int)k.Rnd(0, 6.99f)]; int wall = k.Windows("171228", pane, k.Rnd(1.1f, 1.7f), k.Rnd(1.6f, 2.3f), k.Rnd(0.30f, 0.55f), k.Rnd(1.6f, 3.0f), 11 + i * 7 + side);
                    k.Block(x, 0, z - deep * 0.5f, 12, high, deep - 0.4f, wall, 0.05f); float front = x - side * 6.05f; string neon = panes[(int)k.Rnd(0, 5.99f)];
                    k.Neon(new[] { V(front, 3.4f, z - 0.6f), V(front, 3.4f, z - deep + 0.8f) }, neon, 9, 0.05f, 9f); if (k.Rnd(0, 1) > 0.35f) { float y = k.Rnd(5, 9), h = k.Rnd(2.6f, 5f), zz = z - k.Rnd(0.8f, deep - 1.5f); string sign = panes[(int)k.Rnd(0, 6.99f)]; k.Box(front - side * 0.8f, y + h * 0.5f, zz, 1.3f, h, 0.24f, k.Plain("0c0a14", 0.5f), 0.03f); k.Box(front - side * 0.8f, y + h * 0.5f, zz + 0.13f, 1.05f, h - 0.3f, 0.02f, k.Shine(sign, 2.6f), 0.01f); }
                    if (k.Rnd(0, 1) > 0.5f) k.Neon(new[] { V(front, 1.0f, z - 0.4f), V(front, high * 0.7f, z - 0.4f) }, panes[(int)k.Rnd(0, 5.99f)], 8, 0.05f, 9f); z -= deep; i++;
                }
            }
            k.Block(0, 0, -128, 26, 46, 8, k.Windows("1a1430", "ff50c8", 1.6f, 2.4f, 0.5f, 2.4f, 5), 0.05f); k.Block(-14, 0, -140, 20, 62, 8, k.Windows("151230", "4a8aff", 1.8f, 2.6f, 0.45f, 2.2f, 9), 0.05f); k.Block(15, 0, -146, 18, 70, 8, k.Windows("151230", "a050ff", 1.8f, 2.6f, 0.45f, 2.2f, 19), 0.05f);
            for (int i = 0; i < 9; i++) foreach (int side in new[] { -1, 1 }) k.Cable(V(side * 7f, 9 + i % 3, -8 - i * 9), V(-side * 7f, 10 + i % 2, -13 - i * 9), 1.1f, 0.03f, k.Plain("08070c", 0.6f));
            Film f = Film.Night; f.Exposure = 1.5f; f.FogFrom = 24; f.FogDepth = 95; f.Fog = Kit.Lin("5a2a90") * 0.55f; f.Bloom = 0.16f; f.Saturation = 1.15f; using (var p = Plate.Shoot(k, Plate.Camera(V(0, 3.0f, -10), 0, -3, 13f, 46, n[0] / (float)n[1]), n[0], n[1], n[2], 4)) return p.Save(file, f, new Color(0.06f, 0.05f, 0.18f));
        }

        /// <summary>Trial of a pose. shots = "yaw,pitch,size,fov,x,y,z;…" side by side in files name_0, name_1 …</summary>
        public static string Try(string file, string fighter, string clip, string muscles, string turn, string shots, string size)
        {
            int[] s = size.Split('x').Select(int.Parse).ToArray(); int n = 0; foreach (string shot in shots.Split(';')) using (var p = Figure(fighter, clip, muscles, F(turn), Shot.Parse(shot), "ffe4d0", "2a7cff", "ff48d8", s[0], s[1], s[2])) p.Save(file + "_" + n++ + ".png", Ink, new Color(0.16f, 0.11f, 0.26f)); return n + " shots";
        }
    }
}
