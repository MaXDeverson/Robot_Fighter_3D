using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Mathematics;
using UnityEngine;

namespace Studio
{
    /// <summary>
    /// The arenas of the game as sets of the studio. Every picture is 10 x 5 metres; the ground of the game begins at its lower edge.
    /// Cables, kerb and ground have the same height at both sides, so the pictures can stand in any order.
    /// </summary>
    public static partial class Arenas
    {
        public const float Wide = 10, High = 5;
        public sealed class Scene { public Action<Kit> Build; public Film Film; public float W = Wide, H = High, Slit, Bottom; public int Px = 2048, Py = 1024; public Func<Kit> Mood; }
        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        private static float3 Lin(string h) => Kit.Lin(h);

        public static readonly Dictionary<string, Scene> All = new Dictionary<string, Scene>
        {
            { "town_market", new Scene { Build = Market, Film = Town, Mood = Night } }, { "town_wall", new Scene { Build = PaintedWall, Film = Town, Mood = Night } }, { "town_ramen", new Scene { Build = Ramen, Film = Town, Mood = Night } }, { "town_street", new Scene { Build = Street, Film = Town, Mood = Night } },
            { "gate", new Scene { Build = Gate, Film = Town, Mood = Night, W = 5, H = 4.1f, Px = 1024, Py = 840 } }, { "far_town", new Scene { Build = k => Skyline(k, 5, 0.30f, "4a4684", "3a2f70"), Film = Haze("6a3ab0", 0.62f, 1.5f), Mood = Night, W = 26, H = 6.4f, Slit = 1, Py = 512 } },
        };

        /// <summary>Renders "name,name" (or "all") into a folder; size = width in pixels, 0 = the real one.</summary>
        public static string Render(string names, string folder, string size, string samples)
        {
            string log = ""; foreach (var p in All) { if (names != "all" && !names.Split(',').Contains(p.Key)) continue; Scene s = p.Value; Kit k = s.Mood(); s.Build(k); int w = int.Parse(size); if (w <= 0) w = s.Px; int h = w * s.Py / s.Px; using (var plate = Plate.Shoot(k, Plate.Stage(s.W, s.H, s.Slit, 0, s.Bottom), w, h, int.Parse(samples))) log += plate.Save(folder + "/" + p.Key + ".png", s.Film) + "\n"; }
            return log;
        }

        /// <summary>The light of the lamps on the ground before a wall: 20 metres wide, 12.2 deep (upper edge = at the wall). Neighbours overlap and are added.</summary>
        public static string Light(string names, string folder, string samples)
        {
            string log = ""; foreach (var p in All) { if (names != "all" && !names.Split(',').Contains(p.Key) || p.Key.StartsWith("far_") || p.Key == "gate") continue; var k = new Kit(); p.Value.Build(k); k.Floor(-14, 14, 0.0f, 15, 0.02f, k.Plain("ffffff", 1, 0, 0, 0, 0)); var v = new View { Eye = new float3(0, 200, 6.1f), Corner = new float3(-10, 0, 12.2f), Right = new float3(20, 0, 0), Up = new float3(0, 0, -12.2f), Near = 199f }; using (var plate = Plate.Shoot(k, v, 320, 196, int.Parse(samples), 2)) plate.SaveLight(folder + "/" + p.Key + ".png", 1f); log += p.Key + " "; }
            return log;
        }

        // ------------------------------------------------------------------------------------------------ downtown

        private static Film Town { get { Film f = Film.Night; f.Exposure = 1.75f; f.Bloom = 0.11f; f.FogFrom = 21f; f.FogDepth = 60f; f.Fog = Lin("5a349a") * 0.42f; f.Saturation = 1.06f; f.Contrast = 1.10f; return f; } }
        private static Kit Night()
        {
            var k = new Kit { Sky = new Sky { Top = Lin("54489c") * 0.95f, Side = Lin("80509e") * 0.90f, Low = Lin("4a2a5c") * 0.7f, Front = Lin("8468bc") * 0.70f } }; k.Sun(V(-0.5f, 0.6f, 0.7f), "a89cff", 0.80f, 0.35f); k.Sun(V(0.8f, 0.35f, 0.6f), "ff8a90", 0.48f, 0.4f); return k;
        }
        /// <summary>Pavement with a kerb, 0.12 high; the street of the game begins in front of it.</summary>
        private static void Pavement(Kit k, float deep = 1.7f, string a = "3c3846", string b = "2a2632")
        {
            int s = k.Asphalt(a, 0.55f), kerb = k.Concrete("6a6470", "46424e", 0.7f, 1.0f, 1f); k.Floor(-9, 9, -deep, -0.16f, 0.12f, s); k.Box(0, 0.05f, -0.09f, 18, 0.15f, 0.16f, kerb, 0.02f); for (float x = -8.5f; x < 9; x += 1.0f) k.Box(x, 0.122f, -deep * 0.5f, 0.012f, 0.004f, deep, k.Plain("0a090c", 0.9f), 0); k.Floor(-20, 20, 0, 9f, 0f, k.Asphalt("201e28", 0.5f));
        }
        private static void Cables(Kit k, float z = -1.35f) { int c = k.Plain("08070c", 0.6f); k.Cable(V(-5.05f, 4.25f, z), V(5.05f, 4.25f, z), 0.34f, 0.013f, c); k.Cable(V(-5.05f, 4.02f, z), V(5.05f, 4.02f, z), 0.24f, 0.011f, c); k.Cable(V(-5.05f, 4.40f, z), V(5.05f, 4.40f, z), 0.14f, 0.009f, c); }

        /// <summary>Steel gate at both ends of a level.</summary>
        private static void Gate(Kit k)
        {
            int wall = k.Concrete("4a4658", "302c3c", 0.7f, 2.5f, 1.4f), steel = k.Paint("3c4458", "5a2c14", 0.4f, 0.5f, 0.45f, 0, k.Put(Props.Pics + "tag_fist.png", 0, 2.0f, 1.9f, 0, 0.34f)), rib = k.Paint("2c3244", "5a2c14", 0.4f, 0.5f, 0.4f), band = k.Paint("d8a020", "4a2413", 0.5f, 0, 0.4f, 0, k.Put(Props.Pics + "hazard.png", -0.95f, 3.36f, 1.9f, 0.3f), k.Put(Props.Pics + "hazard.png", 0.95f, 3.36f, 1.9f, 0.3f)), dark = k.Plain("07070a", 0.8f);
            k.Floor(-5, 5, -2, 3, 0, k.Asphalt("201e28", 0.5f)); k.Openings(-5, 5, 0, 6, 0, wall, 0.4f, Rect.MinMaxRect(-1.95f, 0, 1.95f, 3.56f)); foreach (int s in new[] { -1, 1 }) { k.Wall(s < 0 ? -1.95f : 0.02f, s < 0 ? -0.02f : 1.95f, 0.03f, 3.2f, -0.24f, steel); for (int i = 0; i < 6; i++) k.Box(s * 0.98f, 0.3f + i * 0.54f, -0.22f, 1.86f, 0.09f, 0.07f, rib, 0.012f); k.Box(s * 0.08f, 1.6f, -0.2f, 0.08f, 3.16f, 0.09f, rib, 0.012f); k.Box(s * 1.88f, 1.6f, -0.2f, 0.1f, 3.16f, 0.09f, rib, 0.012f); k.Rod(V(s * 0.26f, 1.15f, -0.1f), V(s * 0.26f, 1.75f, -0.1f), 0.022f, k.Plain("a8a8b4", 0.25f, 0.9f, 0.2f, 0), 10); k.Block(s * 2.08f, 0, 0.02f, 0.24f, 3.8f, 0.24f, rib, 0.02f); k.Neon(new[] { V(s * 2.08f, 0.35f, 0.17f), V(s * 2.08f, 3.62f, 0.17f) }, "30d8ff", 10, 0.018f, 5f); }
            k.Box(0, 1.6f, -0.26f, 0.05f, 3.2f, 0.02f, dark, 0); k.Box(0, 3.36f, -0.12f, 3.86f, 0.32f, 0.2f, band, 0.01f); k.Box(0, 3.72f, 0.02f, 4.4f, 0.26f, 0.28f, rib, 0.02f); k.Shade(0, 3.3f, 0.45f, "ffc888", 14, 0.4f);
        }

        private static void Market(Kit k) { Pavement(k); k.In(0, 0.01f, 0, 0, () => MarketFront(k), 0.92f); }
        private static void MarketFront(Kit k)
        {
            int brick = k.Brick("6a3a4a", "4a2c44", 0.55f, 0.3f, k.Put(Props.Pics + "tag_ko.png", 4.25f, 3.55f, 1.2f, 0, 0.42f)), frame = k.Paint("2a2e38", "4a2413", 0.32f, 0.5f, 0.2f), tile = k.Tiles("8a1c26", "2a1218", 0.15f, 0.15f, 0.22f), white = k.Plain("e8e0d8", 0.6f, 0, 0.15f, 0); const float z = -1.6f, foot = 0.12f; var shop = Rect.MinMaxRect(-3.1f, foot, 3.0f, 2.75f);
            k.Openings(-9, 9, foot, 5.6f, z, brick, 0.32f, shop, Rect.MinMaxRect(-4.75f, 3.15f, -3.75f, 4.6f)); k.Window(Rect.MinMaxRect(-4.75f, 3.15f, -3.75f, 4.6f), z - 0.2f, frame, "ffc070", 0.55f, 3);

            // the shop: shelves, cold light of the refrigerators, counter
            k.In(0, 0, z - 0.32f, 0, () =>
            {
                int shelf = k.Shelves(0.40f, 0.115f, 0.50f), shelf2 = k.Shelves(0.33f, 0.10f, 0.34f), cold = k.Shine("a8e8ff", 2.6f); k.Floor(-3.3f, 3.2f, -3.2f, 0, foot, k.Tiles("d8ccc0", "8a7c70", 0.4f, 0.4f, 0.12f, 0.2f)); k.Floor(-3.3f, 3.2f, -3.2f, 0, 2.8f, white); k.Wall(-3.3f, 3.2f, foot, 2.8f, -3.2f, white); k.Wall(-3.2f, 1.0f, foot + 0.12f, 2.36f, -3.05f, shelf);
                k.Face(V(-3.3f, foot, 0), V(-3.3f, foot, -3.2f), V(-3.3f, 2.8f, -3.2f), V(-3.3f, 2.8f, 0), white); k.Face(V(3.2f, foot, -3.2f), V(3.2f, foot, 0), V(3.2f, 2.8f, 0), V(3.2f, 2.8f, -3.2f), white);
                foreach (float x in new[] { -2.05f, 1.75f }) { k.Block(x, foot, -1.55f, 1.7f, 1.38f, 0.5f, frame, 0.02f); k.Wall(x - 0.82f, x + 0.82f, foot + 0.1f, foot + 1.36f, -1.29f, shelf2); }
                for (int i = 0; i < 3; i++) { float x = 1.32f + i * 0.66f; k.Wall(x - 0.3f, x + 0.3f, foot + 0.2f, 2.2f, -3.0f, k.Shelves(0.32f, 0.09f, 0.7f)); k.Neon(new[] { V(x - 0.31f, foot + 0.2f, -2.96f), V(x - 0.31f, 2.2f, -2.96f) }, "a8e8ff", 6, 0.012f, 1.5f); k.Box(x + 0.32f, 1.2f, -2.95f, 0.05f, 2.2f, 0.08f, frame); }
                int tube = k.Shine("fff0d8", 7f); foreach (float x in new[] { -2.2f, 0, 2.2f }) foreach (float q in new[] { -0.8f, -2.2f }) { k.Box(x, 2.77f, q, 1.3f, 0.03f, 0.16f, tube, 0.004f); k.Panel(V(x, 2.74f, q), V(0.65f, 0, 0), V(0, 0, 0.08f), V(0, -1, 0), Lin("ffe2b8") * 7.5f); }
                k.Panel(V(0, 1.6f, 0.05f), V(3.0f, 0, 0), V(0, 1.0f, 0), V(0, -0.12f, 1), Lin("ffb878") * 0.30f);
            });
            // front: sills, bars, door
            foreach (var s in new[] { new Vector2(-3.1f, -0.78f), new Vector2(0.78f, 3.0f) }) { float m = (s.x + s.y) * 0.5f, w = s.y - s.x; k.Box(m, foot + 0.26f, z - 0.12f, w, 0.52f, 0.16f, tile, 0.01f); k.Box(m, foot + 0.54f, z - 0.10f, w, 0.05f, 0.24f, frame, 0.01f); k.Box(m, 2.18f, z - 0.12f, w, 0.05f, 0.08f, frame, 0.008f); k.Box(m, 2.70f, z - 0.12f, w, 0.09f, 0.1f, frame, 0.008f); foreach (float x in new[] { s.x + 0.04f, m, s.y - 0.04f }) k.Box(x, 1.45f, z - 0.12f, 0.07f, 2.6f, 0.09f, frame, 0.008f); }
            foreach (float x in new[] { -0.72f, 0.72f }) k.Box(x, 1.4f, z - 0.12f, 0.08f, 2.6f, 0.12f, frame, 0.01f); k.Box(0, 2.24f, z - 0.12f, 1.5f, 0.08f, 0.12f, frame, 0.01f); k.Box(0, foot + 0.012f, z + 0.35f, 1.1f, 0.02f, 0.6f, k.Cloth("3a1418"), 0.004f);
            k.Letters("OPEN", 1.9f, 1.95f, z - 0.05f, 0.2f, "ff3a50", 9, 0.009f); k.Card(-1.95f, 1.62f, z - 0.05f, 0.62f, 0.62f, k.Picture(Props.Pics + "tag_fist.png", "ffd070", 0.25f)); 

            // striped awning
            int cloth = k.Cloth("c81c28", "f0e4dc", 0.44f, 0.35f); Vector3 A(float u, float v) => V(-3.35f + u * 6.6f, 3.10f - v * 0.46f - 0.035f * Mathf.Sin(v * 3.14f) , z + 0.02f + v * 1.02f); k.Sheet((u, v) => A(u, 1 - v), 60, 6, cloth, new Vector2(6.6f, 1.1f)); k.Sheet((u, v) => A(u, 1) + V(0, -0.24f * (1 - v) * (0.72f + 0.28f * Mathf.Abs(Mathf.Sin(u * 15 * Mathf.PI))), 0.02f * (1 - v)), 180, 3, cloth, new Vector2(6.6f, 0.24f));
            foreach (float x in new[] { -3.3f, 0, 3.2f }) k.Rod(V(x, 2.63f, z + 1.02f), V(x, 2.72f, z), 0.014f, frame, 6); k.Neon(new[] { V(-3.2f, 2.60f, z + 0.92f), V(3.1f, 2.60f, z + 0.92f) }, "ff5a4a", 5, 0.010f, 2f);
            // sign over it
            k.Box(-0.05f, 3.86f, z + 0.22f, 2.72f, 1.12f, 0.26f, frame, 0.02f); k.Card(-0.05f, 3.86f, z + 0.357f, 2.62f, 1.04f, k.Picture(Props.Pics + "sign_market.png", "ffffff", 2.6f, 0.4f, true)); k.Panel(V(-0.05f, 3.86f, z + 0.38f), V(1.3f, 0, 0), V(0, 0.5f, 0), V(0, 0, 1), Lin("ff4a40") * 1.5f);
            foreach (float x in new[] { -1.5f, 1.4f }) k.Line(V(x, 3.36f, z + 0.2f), V(x, 4.36f, z + 0.2f), Lin("ff3a34") * 0.35f, 0.05f);

            // right: drinks, air conditioner, pipes; left: rubbish
            k.In(0, foot, 0, 0, () => { k.Vending(3.92f, z + 0.42f, "a01e2a", "bfeaff", -4); k.Crate(-3.95f, 0, z + 0.55f, 0.52f, yaw: 8); k.Crate(-3.88f, 0.52f, z + 0.5f, 0.42f, yaw: -14); k.Bag(-4.6f, z + 0.55f, 0.95f, 4); k.Bag(-4.95f, z + 0.85f, 0.7f, 9); k.Bag(4.75f, z + 0.5f, 0.75f, 12); });
            int pipe = k.Paint("5a5468", "5a2c14", 0.35f, 0.5f, 0.5f); k.Pipe(3.28f, z + 0.09f, foot, 5.4f, 0.055f, pipe); k.Pipe(-3.42f, z + 0.08f, foot, 5.4f, 0.045f, pipe); k.PipeAcross(1.5f, 5.4f, 3.02f, z + 0.10f, 0.05f, pipe); k.AirCon(4.1f, 2.18f, z + 0.3f, 0.9f); k.AirCon(2.55f, 3.5f, z + 0.3f, 0.85f);
            k.Neon(new[] { V(-3.62f, 1.1f, z + 0.05f), V(-3.62f, 2.7f, z + 0.05f) }, "b040ff", 9, 0.014f, 5f);
        }

        private static void PaintedWall(Kit k)
        {
            Pavement(k); const float z = -1.6f, foot = 0.12f; int wall = k.Plaster("6e6484", "6a3444", "4a2840", 0.80f, 0.75f, k.Put(Props.Pics + "graf_urban.png", -0.35f, 1.86f, 6.5f, 3.25f, 0.24f), k.Put(Props.Pics + "tag_arrows.png", 4.1f, 0.62f, 0.9f, 0, 0.4f)), cap = k.Concrete("7a7288", "565064", 0.7f, 0.9f, 1f), pipe = k.Paint("4e4860", "5a2c14", 0.35f, 0.5f, 0.55f);
            k.Wall(-9, 9, foot, 3.5f, z, wall); k.Dice(3); for (float x = -8.6f; x < 9; x += 0.92f) k.Box(x, 3.55f + k.Rnd(-0.012f, 0.012f), z - 0.12f, 0.9f, 0.12f, 0.42f, cap, 0.018f);
            // broken glass and wire on top
            int wire = k.Plain("6a6880", 0.3f, 0.8f, 0.3f, 0); for (int q = 0; q < 2; q++) k.Tube(Enumerable.Range(0, 260).Select(i => V(-5.2f + i * 0.04f, 3.86f + 0.17f * Mathf.Sin(i * 0.62f + q * 3), z - 0.12f + 0.17f * Mathf.Cos(i * 0.62f + q * 3))).ToArray(), 0.006f, wire, 5); for (float x = -4.5f; x < 5.5f; x += 1.5f) k.Rod(V(x, 3.6f, z - 0.12f), V(x, 4.1f, z - 0.12f), 0.014f, wire, 6);

            k.In(0, foot, 0, 0, () => { k.Dumpster(-3.95f, z + 0.72f, "2c5a6a", 3, true, k.Put(Props.Pics + "tag_riot.png", 0.05f, 0.45f, 1.5f, 0, 0.4f)); k.Bag(-2.62f, z + 0.5f, 1.0f, 2); k.Bag(-2.15f, z + 0.72f, 0.78f, 6); k.Bag(-2.45f, z + 0.95f, 0.62f, 8); k.Bag(-4.2f, z + 0.65f, 0.7f, 15, 1.0f); k.Box2(-1.62f, 0, z + 0.45f, 0.5f, 0.34f, 0.4f, 20); k.Box2(3.2f, 0, z + 0.4f, 0.55f, 0.42f, 0.45f, -12); k.Box2(3.25f, 0.42f, z + 0.38f, 0.4f, 0.28f, 0.35f, 10); k.Barrel(4.55f, z + 0.42f, "8a3a2a"); });
            // light: lamps over the picture, a vertical sign, tubes
            k.Shade(-1.9f, 3.28f, z + 0.52f, "ffd2a0", 11f, 0.5f); k.Shade(1.7f, 3.28f, z + 0.52f, "ffd2a0", 11f, 0.5f); int box = k.Paint("30283e", "4a2413", 0.4f, 0.4f, 0.3f);
            k.Box(4.05f, 2.55f, z + 0.34f, 0.62f, 2.3f, 0.2f, box, 0.02f); k.Card(4.05f, 2.55f, z + 0.448f, 0.5f, 2.0f, k.Picture(Props.Pics + "sign_vertical.png", "ff60d0", 7f, 0.4f, true)); k.Neon(new[] { V(3.77f, 1.43f, z + 0.46f), V(4.33f, 1.43f, z + 0.46f), V(4.33f, 3.67f, z + 0.46f), V(3.77f, 3.67f, z + 0.46f) }, "ff4ad0", 9, 0.013f, 3f, true); k.Panel(V(4.05f, 2.55f, z + 0.48f), V(0.28f, 0, 0), V(0, 1.1f, 0), V(0, 0, 1), Lin("ff50c8") * 2.2f); k.Line(V(4.05f, 1.45f, z + 0.18f), V(4.05f, 3.65f, z + 0.18f), Lin("ff40c0") * 0.5f, 0.05f);
            k.Neon(new[] { V(-4.86f, 1.45f, z + 0.05f), V(-4.86f, 3.1f, z + 0.05f) }, "30e0ff", 9, 0.014f, 5f); k.Pipe(3.42f, z + 0.08f, foot, 3.5f, 0.05f, pipe); k.Pipe(-4.6f, z + 0.07f, foot, 3.5f, 0.04f, pipe); k.Box(2.92f, 1.5f, z + 0.1f, 0.42f, 0.6f, 0.18f, k.Paint("6a6478", "5a2c14", 0.4f, 0.3f, 0.5f), 0.015f); k.Box(2.92f, 1.58f, z + 0.2f, 0.06f, 0.06f, 0.02f, k.Shine("ff3040", 10, false), 0.004f); k.Tube(new[] { V(2.92f, 1.2f, z + 0.1f), V(2.92f, 0.7f, z + 0.08f), V(3.0f, 0.4f, z + 0.08f), V(3.42f, 0.36f, z + 0.08f) }, 0.02f, pipe, 8); Cables(k);
        }

        private static void Ramen(Kit k) { Pavement(k); k.In(0, 0.012f, 0, 0, () => RamenFront(k), 0.90f); }
        private static void RamenFront(Kit k)
        {
            const float z = -1.6f, foot = 0.12f; int brick = k.Brick("5c3650", "40283f", 0.6f, 0.25f), frame = k.Paint("2a2a36", "4a2413", 0.35f, 0.4f, 0.3f), wood = k.Planks("7a4a28", "5a331c", 0.13f, 3f), dark = k.Planks("3a2216", "2a170f", 0.16f, 5f, true), pipe = k.Paint("4e4860", "5a2c14", 0.35f, 0.5f, 0.55f), plaster = k.Plain("d8a870", 0.8f, 0, 0.4f, 0.2f);
            var bar = Rect.MinMaxRect(-4.55f, 1.02f, 0.55f, 2.45f); var win = Rect.MinMaxRect(2.05f, 3.0f, 3.2f, 4.5f); var door = Rect.MinMaxRect(2.0f, foot, 4.4f, 2.4f); k.Openings(-9, 9, foot, 5.6f, z, brick, 0.3f, bar, win, door); k.Window(win, z - 0.18f, frame, "ff9ad8", 0.5f, 12);
            // kitchen
            k.In(0, 0, z - 0.3f, 0, () =>
            {
                k.Wall(-5.2f, 1.2f, 0.4f, 2.9f, -2.0f, plaster); k.Floor(-5.2f, 1.2f, -2.0f, 0, 2.6f, k.Plain("6a4a30", 0.8f)); k.Floor(-5.2f, 1.2f, -2.0f, 0, 0.98f, wood); k.Face(V(-4.7f, 0.4f, 0), V(-4.7f, 0.4f, -2), V(-4.7f, 2.9f, -2), V(-4.7f, 2.9f, 0), plaster); k.Face(V(0.7f, 0.4f, -2), V(0.7f, 0.4f, 0), V(0.7f, 2.9f, 0), V(0.7f, 2.9f, -2), plaster); k.Wall(-4.4f, 0.4f, 1.55f, 2.35f, -1.9f, k.Shelves(0.27f, 0.1f, 0.55f)); k.Box(-2f, 1.52f, -1.85f, 5f, 0.04f, 0.3f, wood);
                int steel = k.Plain("a8a8b4", 0.28f, 0.9f, 0.3f, 0); foreach (float x in new[] { -3.7f, -2.9f, -0.6f }) { k.Lathe(x, 1.0f, -1.45f, steel, 0.24f, 0, 0.25f, 0.02f, 0.25f, 0.34f, 0.265f, 0.35f, 0.24f, 0.36f, 0f, 0.38f); k.Lathe(x, 1.36f, -1.45f, steel, 0.03f, 0, 0.035f, 0.04f, 0, 0.05f); } k.Dice(5); for (int i = 0; i < 9; i++) k.Lathe(-4.2f + i * 0.56f, 1.0f, -0.35f, k.Plain(i % 2 == 0 ? "b02a20" : "e8e0d0", 0.3f, 0, 0.2f, 0), 0.04f, 0, 0.045f, 0.01f, 0.09f, 0.07f, 0.1f, 0.09f, 0.092f, 0.09f, 0.06f, 0.04f, 0, 0.04f);
                int glow = k.Shine("ffd090", 9); foreach (float x in new[] { -3.7f, -2.0f, -0.3f }) { k.Box(x, 2.57f, -0.9f, 1.1f, 0.03f, 0.1f, glow, 0.004f); k.Panel(V(x, 2.54f, -0.9f), V(0.55f, 0, 0), V(0, 0, 0.05f), V(0, -1, 0), Lin("ffc070") * 13f); } k.Panel(V(-2f, 1.75f, 0.03f), V(2.5f, 0, 0), V(0, 0.6f, 0), V(0, -0.1f, 1), Lin("ffa050") * 0.55f);
            });
            // counter, little roof with tiles, curtain, stools, lanterns
            k.Box(-2f, 0.55f, z + 0.03f, 5.3f, 0.86f, 0.1f, dark, 0.01f); k.Box(-2f, 1.03f, z + 0.16f, 5.4f, 0.07f, 0.52f, wood, 0.015f); foreach (float x in new[] { -4.62f, 0.62f }) k.Box(x, 1.6f, z + 0.05f, 0.16f, 3.0f, 0.16f, dark, 0.012f); k.Box(-2f, 2.52f, z + 0.08f, 5.4f, 0.16f, 0.2f, dark, 0.012f);
            int roof = k.Roof("3a3a52", "2c2c40", 0.2f, 0.16f); k.Sheet((u, v) => V(-4.95f + u * 5.9f, 2.66f + v * 0.52f, z + 0.95f - v * 0.95f + 0.02f * Mathf.Abs(Mathf.Sin(u * 5.9f / 0.2f * Mathf.PI))), 240, 6, roof, new Vector2(5.9f, 1.05f)); k.Box(-2f, 2.64f, z + 0.93f, 5.9f, 0.06f, 0.05f, dark, 0.008f); k.Box(-2f, 3.2f, z + 0.06f, 5.9f, 0.1f, 0.14f, roof, 0.03f);
            int noren = k.Cloth("b01c24", null, 0, 0.25f); int text = k.Picture(Props.Pics + "sign_noren.png", "fff0e0", 0.10f); for (int i = 0; i < 6; i++) { float x0 = -4.5f + i * 0.84f; int q = i; k.Sheet((u, v) => V(x0 + u * 0.81f, 1.98f + v * 0.48f, z + 0.10f + 0.03f * Mathf.Sin(u * 9 + q * 1.7f) * (1.2f - v)), 20, 6, noren, new Vector2(0.81f, 0.48f)); } foreach (int i in new[] { 0, 1 }) k.Card(-3.24f + i * 2.52f, 2.2f, z + 0.14f, 1.9f, 0.5f * 0.95f, text);
            k.In(0, foot, 0, 0, () => { foreach (float x in new[] { -4.0f, -3.05f, -2.0f, -0.95f, 0.0f }) k.Stool(x, z + 0.72f, "b02030"); }); foreach (float x in new[] { -4.72f, -3.35f, -0.65f, 0.75f }) k.Lantern(x, 1.98f, z + 0.98f, "ff4a20", 3.2f, 0.82f);
            // neon bowl
            int box = k.Paint("241a34", "4a2413", 0.4f, 0.3f, 0.2f); k.Box(-2.0f, 3.92f, z + 0.12f, 2.5f, 1.15f, 0.14f, box, 0.02f); k.Neon(new[] { V(-3.2f, 3.38f, z + 0.22f), V(-0.8f, 3.38f, z + 0.22f), V(-0.8f, 4.46f, z + 0.22f), V(-3.2f, 4.46f, z + 0.22f) }, "ff48d8", 9, 0.013f, 3f, true); k.NeonBowl(-2.72f, 3.98f, z + 0.23f, 0.72f); k.Letters("ラーメン", -1.55f, 3.68f, z + 0.23f, 0.42f, "ff70e0", 10, 0.014f, 3f);
            // roller door with a tag, tubes, unit
            k.In(3.2f, 0, z - 0.28f, 0, () => { int sh = k.Paint("4a5a78", "5a2c14", 0.4f, 0.4f, 0.5f, 0.3f, k.Put(Props.Pics + "tag_riot.png", 1.2f, 1.25f, 2.1f, 0.84f, 0.3f)); k.Sheet((u, v) => V(-1.2f + u * 2.4f, foot + v * 2.3f, 0.022f * Mathf.Abs(Mathf.Sin(v * 2.3f / 0.10f * Mathf.PI))), 2, 280, sh, new Vector2(2.4f, 2.3f)); });
            k.Box(3.2f, 2.52f, z + 0.12f, 2.7f, 0.28f, 0.3f, frame, 0.02f); k.Letters("GARAGE", 3.2f, 2.72f, z + 0.12f, 0.2f, "40e8ff", 9, 0.009f, 3f); k.Pipe(1.45f, z + 0.09f, foot, 5.4f, 0.06f, pipe); k.Pipe(1.2f, z + 0.07f, foot, 5.4f, 0.035f, pipe); k.AirCon(3.95f, 3.35f, z + 0.3f, 0.9f); k.Neon(new[] { V(4.72f, 0.9f, z + 0.05f), V(4.72f, 2.5f, z + 0.05f) }, "ff3ad0", 9, 0.014f, 5f); k.In(0, foot, 0, 0, () => { k.Bag(4.75f, z + 0.5f, 0.85f, 21); k.Crate(1.45f, 0, z + 0.5f, 0.46f, yaw: 12); k.Pot(0.98f, 0, z + 0.6f, 1.15f, 8); k.Pot(-4.88f, 0, z + 0.75f, 1.1f, 4); });
        }

        private static void Street(Kit k)
        {
            Pavement(k, 1.5f); const float foot = 0.12f; int road = k.Asphalt("24222c", 0.45f); k.Box(0, 0.05f, -1.56f, 30, 0.14f, 0.14f, k.Concrete("6a6470", "46424e", 0.7f, 1f, 1f), 0.02f); k.Floor(-40, 40, -60, -1.6f, 0f, road); int paint = k.Plain("d8d0d8", 0.6f, 0, 0.6f); for (float x = -20; x < 20; x += 2.4f) k.Box(x, 0.003f, -5.1f, 1.3f, 0.004f, 0.12f, paint, 0);
            // houses across the street and further back
            k.Dice(11); void House(float x, float z, float w, float h, float d, string wall, float lit, float glow, int seed, float cw = 0.9f, float ch = 1.25f) { int s = k.Windows(wall, "1a1c30", cw, ch, lit, glow, seed); k.Block(x, 0, z - d * 0.5f, w, h, d, s, 0.02f); k.Block(x, h, z - d * 0.5f, w + 0.2f, 0.25f, d + 0.2f, k.Concrete("4a4458", "302c3c"), 0.02f); if (h < 9) { k.Block(x + w * 0.2f, h + 0.2f, z - 1.5f, 1.2f, 0.9f, 1f, k.Concrete("4a4458", "302c3c"), 0.02f); k.Rod(V(x - w * 0.3f, h, z - 1f), V(x - w * 0.3f, h + 2.2f, z - 1f), 0.03f, k.Plain("15131c"), 5); } }
            void Dress(float x, float z, float w, int n) { int m = k.Paint("5a566a", "5a3218", 0.4f, 0.4f, 0.4f); for (int i = 0; i < n; i++) k.AirCon(x + k.Rnd(-w, w) * 0.42f, 2.9f + k.Rnd(0, 3) * 1.1f, z + 0.18f, 0.8f); k.Pipe(x + w * 0.46f, z + 0.08f, 0, 9f, 0.07f, m, 2.2f); k.Box(x, 2.95f, z + 0.1f, w + 0.1f, 0.18f, 0.24f, k.Concrete("6a6480", "484258"), 0.02f); } Dress(-7.6f, -8.5f, 6.4f, 3); Dress(9.6f, -9.0f, 6.4f, 3);
            House(-7.6f, -8.5f, 6.4f, 7.5f, 7, "5a3a5e", 0.5f, 1.4f, 3); House(-13f, -9f, 5f, 11f, 7, "3a3468", 0.45f, 1.3f, 4); House(9.6f, -9.0f, 6.4f, 9.5f, 7, "4a3a74", 0.5f, 1.4f, 5); House(-3.2f, -24f, 5.5f, 15f, 7, "4a4478", 0.5f, 1.8f, 6, 0.8f, 1.05f); House(4.2f, -27f, 6.5f, 19f, 7, "563e72", 0.55f, 1.8f, 7, 0.75f, 1.0f); House(12f, -25f, 6f, 13f, 7, "303a70", 0.5f, 1.8f, 8); House(-11f, -27f, 6f, 17f, 7, "4a2f64", 0.5f, 1.8f, 9); House(0.6f, -44f, 8f, 27f, 8, "3a2f74", 0.5f, 2.4f, 10, 1.4f, 1.7f); House(-9f, -46f, 8f, 22f, 8, "35307a", 0.5f, 2.4f, 12, 1.4f, 1.7f); House(10f, -48f, 9f, 25f, 8, "40307a", 0.5f, 2.4f, 13, 1.4f, 1.7f);
            // shop fronts over there
            foreach (var q in new[] { new Vector3(-8.6f, 1.45f, 0), new Vector3(-6.2f, 1.45f, 1), new Vector3(8.3f, 1.45f, 2) }) { string c = new[] { "ffb060", "60d8ff", "ff70c8" }[(int)q.z]; k.Wall(q.x - 1f, q.x + 1f, 0.35f, 2.5f, -8.42f, k.Shelves(0.6f, 0.2f, 1.2f)); k.Panel(V(q.x, 1.45f, -8.35f), V(1f, 0, 0), V(0, 1f, 0), V(0, 0, 1), Lin(c) * 1.6f); k.Box(q.x, 2.75f, -8.2f, 2.3f, 0.35f, 0.4f, k.Shine(c, 3.2f), 0.02f); }
            k.Letters("HOTEL", -8.3f, 3.6f, -8.3f, 0.7f, "ff3a60", 10, 0.035f); k.Letters("BAR", 8.4f, 3.4f, -8.8f, 0.75f, "40e0ff", 10, 0.035f); k.Box(5.9f, 5.4f, -23.2f, 1.3f, 5.4f, 0.4f, k.Shine("ff40c0", 1.2f, false), 0.02f); k.Card(5.9f, 5.4f, -22.95f, 1.1f, 5.0f, k.Picture(Props.Pics + "sign_hotel.png", "ffffff", 5f)); k.Box(-1.2f, 7.4f, -23.4f, 1.2f, 4.6f, 0.4f, k.Shine("30c0ff", 1.0f, false), 0.02f); k.Card(-1.2f, 7.4f, -23.15f, 1.0f, 4.2f, k.Picture(Props.Pics + "sign_vertical.png", "e0ffff", 5f));
            // elevated railway with a lit train
            int steel = k.Paint("3e3a5a", "4a2413", 0.45f, 0.3f, 0.4f), beam = k.Concrete("585070", "3a3450", 0.6f, 3f, 2f); k.At = Matrix4x4.Translate(V(0, -2.35f, 0)); k.Box(0, 5.15f, -14.6f, 60, 0.7f, 3.4f, beam, 0.03f); k.Box(0, 5.62f, -12.95f, 60, 0.28f, 0.08f, steel, 0.02f); for (float x = -11.2f; x < 13; x += 6.4f) { k.Block(x, 1.75f, -14.6f, 0.75f, 3.05f, 0.9f, beam, 0.04f); k.Box(x, 4.6f, -14.6f, 2.0f, 0.5f, 1.2f, beam, 0.04f); } for (float x = -14; x < 15; x += 0.85f) k.Box(x, 5.95f, -12.95f, 0.04f, 0.5f, 0.04f, steel, 0.004f); k.Box(0, 6.18f, -12.95f, 60, 0.05f, 0.06f, steel, 0.004f); k.Neon(new[] { V(-20, 4.75f, -12.88f), V(20, 4.75f, -12.88f) }, "3a80ff", 5, 0.035f, 2f);
            int car = k.Paint("8a90b8", "4a3a3a", 0.3f, 0.5f, 0.2f), glass = k.Shine("ffb860", 0.95f), shape = k.Plain("1a1420", 0.9f); for (int i = -2; i < 3; i++) { float x = i * 9.2f + 2f; k.Box(x, 7.05f, -14.8f, 9f, 2.0f, 2.2f, car, 0.14f); for (int j = 0; j < 6; j++) { float q = x - 3.75f + j * 1.5f; k.Box(q, 7.28f, -13.70f, 1.05f, 0.72f, 0.03f, glass, 0.06f); k.Box(q, 7.28f, -13.67f, 0.05f, 0.72f, 0.03f, shape, 0.01f); k.Box(q, 7.48f, -13.67f, 1.05f, 0.035f, 0.03f, shape, 0.01f); for (int m = 0; m < 2; m++) if (k.Rnd(0, 1) < 0.6f) { float o = q - 0.26f + m * 0.52f + k.Rnd(-0.08f, 0.08f); k.Box(o, 6.99f, -13.675f, 0.40f, 0.24f, 0.02f, shape, 0.09f); k.Box(o, 7.11f, -13.675f, 0.10f, 0.12f, 0.02f, shape, 0.01f); k.Blob(o, 7.24f, -13.675f, 0.15f, 0.20f, 0.02f, shape, 0.05f, 2f, j, 10); } } k.Box(x, 6.55f, -13.69f, 9f, 0.12f, 0.02f, k.Shine("ff3a80", 1.8f, false), 0.004f); } k.Panel(V(0, 7.2f, -13.6f), V(9f, 0, 0), V(0, 0.36f, 0), V(0, 0, 1), Lin("ffd890") * 1.6f); k.At = Matrix4x4.identity;
            // parked car, railing, lamp post, sign, plants
            k.In(1.15f, 0, -3.35f, 0, () => MuscleCar(k, "b0141c")); int rail = k.Paint("d8a020", "4a2413", 0.4f, 0.1f, 0.4f), post = k.Paint("38344a", "4a2413", 0.35f, 0.5f, 0.4f); k.In(0, foot, 0, 0, () => { foreach (float x in new[] { -4.4f, -3.2f, 4.1f }) { k.Rod(V(x, 0, -1.2f), V(x, 0.85f, -1.2f), 0.045f, rail, 12); k.Lathe(x, 0.85f, -1.2f, rail, 0.045f, 0, 0.05f, 0.01f, 0.03f, 0.05f, 0, 0.055f); k.Rod(V(x, 0.6f, -1.2f), V(x, 0.7f, -1.2f), 0.048f, k.Plain("f0f0f0", 0.4f), 12); } });
            k.Pipe(-3.8f, -1.15f, foot, 3.75f, 0.075f, post, 2.1f); k.Tube(new[] { V(-3.8f, 3.2f, -1.15f), V(-3.5f, 3.68f, -1.05f), V(-2.9f, 3.82f, -0.95f), V(-2.5f, 3.80f, -0.9f) }, 0.035f, post, 10); k.Box(-2.35f, 3.76f, -0.9f, 0.62f, 0.09f, 0.24f, post, 0.03f); k.Box(-2.35f, 3.71f, -0.9f, 0.5f, 0.03f, 0.18f, k.Shine("ffe0b0", 20), 0.004f); k.Spot(V(-2.35f, 3.66f, -0.9f), V(0.05f, -1, -0.15f), 116, "ffd8a8", 26, 0.12f);
            k.Block(-4.5f, foot, -0.95f, 0.8f, 0.45f, 0.5f, k.Concrete("6a6474", "484452"), 0.02f); k.Blob(-4.5f, 0.85f, -0.95f, 0.95f, 0.7f, 0.6f, k.Plain("2a4a2c", 0.6f, 0, 0.9f, 1.5f), 0.5f, 6f, 3); k.In(0, foot, 0, 0, () => { k.Bag(4.6f, -1.05f, 0.85f, 31); k.Bag(4.95f, -0.8f, 0.65f, 33); }); Cables(k, -1.15f);
        }

        private static Film Haze(string colour, float power, float exposure, float depth = 3.4f) { Film f = Film.Night; f.Exposure = exposure; f.Bloom = 0.16f; f.FogFrom = 17.6f; f.FogDepth = depth; f.Fog = Lin(colour) * power; f.Saturation = 1.05f; return f; }
        /// <summary>Towers in three rows; 26 metres that repeat sideways.</summary>
        private static void Skyline(Kit k, int seed, float lit, string near, string far)
        {
            k.Dice(seed); string[] neon = { "ff40c0", "30d8ff", "ff5a40", "a050ff" }; for (int row = 0; row < 4; row++)
            {
                float z = -0.4f - row * 1.6f, x = -13f; while (x < 13f)
                {
                    float w = k.Rnd(0.8f, 2.1f) * (row == 3 ? 1.2f : 1f), h = row == 0 ? k.Rnd(1.0f, 2.4f) : row == 1 ? k.Rnd(1.8f, 3.6f) : row == 2 ? k.Rnd(2.6f, 5.0f) : k.Rnd(3.4f, 6.6f), d = k.Rnd(0.8f, 1.3f); if (x + w > 13f) w = 13.001f - x; int s = k.Windows(row < 2 ? near : far, "141430", 0.085f, 0.125f, lit, 1.1f + row * 0.7f, seed * 100 + (int)(x * 9) + row), dark = k.Concrete("3c3856", "2a2640"); float mid = x + w * 0.5f, kind = k.Rnd(0, 1), lamp = k.Rnd(0, 1); string c = neon[(int)k.Rnd(0, 3.99f)]; float at = k.Rnd(0.2f, 0.8f), len = k.Rnd(0.5f, 1.3f);
                    foreach (float o in new[] { -26f, 0f, 26f })
                    {
                        float m = mid + o; if (Mathf.Abs(m) > 16) continue; k.Block(m, 0, z - d * 0.5f, w * 0.97f, h, d, s, 0.008f); k.Block(m, h, z - d * 0.5f, w * 1.0f, 0.05f, d * 1.02f, dark, 0.008f);
                        if (kind < 0.35f) { k.Block(m, h + 0.05f, z - d * 0.5f, w * 0.6f, h * 0.16f, d * 0.6f, s, 0.008f); k.Rod(V(m, h, z - d * 0.5f), V(m, h * 1.16f + 0.7f, z - d * 0.5f), 0.012f, dark, 5); k.Box(m, h * 1.16f + 0.7f, z - d * 0.5f, 0.035f, 0.035f, 0.035f, k.Shine("ff2030", 14, false), 0); } else if (kind < 0.6f) { k.Block(m - w * 0.2f, h + 0.05f, z - 0.3f, 0.28f, 0.2f, 0.25f, dark, 0.01f); k.Rod(V(m + w * 0.25f, h, z - 0.2f), V(m + w * 0.25f, h + 0.45f, z - 0.2f), 0.008f, dark, 5); }
                        if (lamp < 0.30f && row > 0) { k.Neon(new[] { V(m - w * 0.5f, h * 0.35f, z + 0.03f), V(m - w * 0.5f, h, z + 0.03f) }, c, 9, 0.016f, 2f); } else if (lamp < 0.55f && row > 0) { float sx = m + (at - 0.5f) * w * 0.6f, sy = h - len * 0.62f; k.Box(sx, sy, z + 0.05f, 0.26f, len, 0.06f, k.Shine(c, 1.3f, false), 0.01f); k.Card(sx, sy, z + 0.085f, 0.22f, len * 0.94f, k.Picture(Props.Pics + (at > 0.5f ? "sign_hotel.png" : "sign_vertical.png"), "ffffff", 6f)); }
                    }
                    x += w + (row < 2 ? 0f : k.Rnd(0f, 0.7f));
                }
            }
            k.Floor(-30, 30, -30, 1, 0, k.Plain("14101e", 0.8f)); 
        }

        /// <summary>Old American coupé, seen from its side; the lights are on. Lofted from a side view.</summary>
        private static void MuscleCar(Kit k, string colour)
        {
            float L(float x, params float[] t) { for (int i = 0; i + 3 < t.Length; i += 2) if (x <= t[i + 2]) return Mathf.Lerp(t[i + 1], t[i + 3], Mathf.SmoothStep(0, 1, Mathf.InverseLerp(t[i], t[i + 2], x))); return t[t.Length - 1]; }
            float Belt(float x) => L(x, -2.42f, 0.78f, -2.2f, 0.93f, -1.0f, 0.95f, 0.6f, 0.92f, 2.1f, 0.86f, 2.42f, 0.74f); float Roof(float x) => L(x, -1.75f, 0f, -0.75f, 0.42f, 0.1f, 0.44f, 0.95f, 0f, 2f, 0f); float Half(float x) => L(x, -2.42f, 0.80f, -1.9f, 0.93f, 0f, 0.92f, 1.9f, 0.93f, 2.42f, 0.78f);
            int paint = k.Plain(colour, 0.16f, 0.1f, 0.05f, 0, 2.2f), glass = k.Plain("06070c", 0.06f, 0, 0, 0, 2.5f), dark = k.Plain("08080a", 0.6f), chrome = k.Plain("d8d8e0", 0.12f, 1f, 0.1f, 0), tyre = k.Plain("0a0a0c", 0.8f); const int nx = 96;
            for (int side = -1; side <= 1; side += 2) for (int i = 0; i < nx; i++)
                {
                    Vector3[] Cut(float x) { float b = Belt(x), h = Half(x), r = Roof(x); return new[] { V(x, 0.24f, h * 0.90f), V(x, 0.32f, h * 0.97f), V(x, 0.55f, h), V(x, 0.66f, h * 0.995f), V(x, b - 0.05f, h * 0.975f), V(x, b, h * 0.93f), V(x, b + r * 0.9f, h * (0.90f - 0.18f * Mathf.Min(1, r * 2.4f))), V(x, b + r + 0.02f, h * 0.60f), V(x, b + r + 0.035f, 0) }; }
                    float xa = Mathf.Lerp(-2.42f, 2.42f, i / (float)nx), xb = Mathf.Lerp(-2.42f, 2.42f, (i + 1f) / nx); Vector3[] a = Cut(xa), c = Cut(xb); for (int j = 0; j + 1 < a.Length; j++) { Vector3 M(Vector3 p) => V(p.x, p.y, p.z * side); float mid = (xa + xb) * 0.5f; bool win = Roof(mid) > 0.06f && j == 5 && !(mid > -0.62f && mid < -0.5f), wind = (j == 6 || j == 7) && Roof(mid) > 0.03f && Roof(mid) < 0.36f; Vector3 n = Vector3.Cross(c[j] - a[j], a[j + 1] - a[j]).normalized; n.z *= side; Vector3 no = V(0, n.y, n.z); Vector3 N(int q, Vector3[] cut) { Vector3 t = cut[Mathf.Min(q + 1, cut.Length - 1)] - cut[Mathf.Max(q - 1, 0)]; var m = V(0, -t.z, t.y); if (m.z < 0 && q < 6) m = -m; if (q >= 6 && m.y < 0) m = -m; m.Normalize(); m.x = -(Roof(xb) - Roof(xa) + Belt(xb) - Belt(xa)) / (xb - xa) * Mathf.Max(0, m.y); m.z *= side; return m.normalized; } int s = win || wind ? glass : paint; k.Tri(M(a[j]), M(c[j]), M(c[j + 1]), N(j, a), N(j, c), N(j + 1, c), default, default, default, s); k.Tri(M(a[j]), M(c[j + 1]), M(a[j + 1]), N(j, a), N(j + 1, c), N(j + 1, a), default, default, default, s); }
                }
            foreach (float x in new[] { -1.52f, 1.50f }) { k.Rod(V(x, 0.33f, 0.945f), V(x, 0.33f, -0.945f), 0.415f, dark, 32); k.Rod(V(x, 0.32f, 0.965f), V(x, 0.32f, -0.965f), 0.325f, tyre, 32); k.Rod(V(x, 0.32f, 0.972f), V(x, 0.32f, 0.9f), 0.215f, chrome, 32); k.Rod(V(x, 0.32f, 0.976f), V(x, 0.32f, 0.9f), 0.185f, dark, 32); for (int i = 0; i < 5; i++) { float a = i * 1.2566f; k.Rod(V(x, 0.32f, 0.972f), V(x + Mathf.Cos(a) * 0.195f, 0.32f + Mathf.Sin(a) * 0.195f, 0.972f), 0.024f, chrome, 8); } }
            k.Box(-2.43f, 0.48f, 0, 0.10f, 0.13f, 1.62f, chrome, 0.03f); k.Box(2.43f, 0.46f, 0, 0.10f, 0.13f, 1.6f, chrome, 0.03f); k.Box(0, 0.50f, 0.936f, 3.0f, 0.022f, 0.01f, chrome, 0.004f); foreach (float x in new[] { -0.56f, 0.72f }) k.Box(x, 0.62f, 0.925f, 0.010f, 0.58f, 0.012f, dark, 0); k.Box(-0.36f, 0.76f, 0.925f, 0.17f, 0.024f, 0.02f, chrome, 0.006f); k.Box(0.62f, 1.0f, 0.95f, 0.17f, 0.11f, 0.1f, paint, 0.03f);
            foreach (int q in new[] { -1, 1 }) { k.Box(2.40f, 0.66f, q * 0.62f, 0.06f, 0.15f, 0.24f, k.Shine("fff0c8", 22), 0.02f); k.Box(-2.40f, 0.72f, q * 0.55f, 0.05f, 0.12f, 0.42f, k.Shine("ff1a20", 9), 0.02f); } k.Spot(V(2.46f, 0.66f, 0.55f), V(1, -0.10f, 0.05f), 70, "ffe8c0", 16, 0.08f); k.Line(V(-2.46f, 0.72f, 0.35f), V(-2.46f, 0.72f, 0.75f), Lin("ff2020") * 1.6f, 0.05f);
            k.Box(2.36f, 0.72f, 0.80f, 0.1f, 0.05f, 0.1f, k.Shine("ffa030", 8), 0.01f); k.Box(0, 0.2f, 0, 4.2f, 0.12f, 1.5f, dark, 0.02f);
        }
    }
}
