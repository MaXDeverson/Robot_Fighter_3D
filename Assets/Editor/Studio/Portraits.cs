using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Studio
{
    /// <summary>Pictures of the fighters for the interface: lit in the studio with neon from behind, transparent around them.</summary>
    public static class Portraits
    {
        public sealed class Look
        {
            public string Clip = "Player/Char1@Idle 0.2"; public float Turn = -34, Pitch = 1, Size = 0.47f, Up = -0.012f, Side = -0.01f; public string Left = "28b4ff", Right = "bfe0ff", Key = "ffe4d0"; public (string, float)[] Fix = { ("Head Nod Down-Up", 0.30f), ("Neck Nod Down-Up", 0.25f), ("Head Turn Left-Right", 0.10f) };
            /// <summary>Seen from the left side of the body, then mirrored: all portraits look to the right.</summary>
            public bool Mirrored;
            /// <summary>Kit.Round: 1 for the bodies of the generator, 0 for heads made by hand (dense enough, rounding leaves scratches in their creases).</summary>
            public int Round = 1;
        }

        public static readonly Dictionary<string, Look> Looks = new Dictionary<string, Look>
        {
            { "Kai", new Look { Left = "2a7cff", Right = "bfe0ff", Mirrored = true, Size = 0.42f, Up = -0.016f, Round = 0 } }, { "Rick", new Look { Left = "ffb020", Right = "7fb8ff" } }, { "Alex", new Look { Left = "ff8a30", Right = "7fb8ff" } }, { "Jin", new Look { Left = "30e890", Right = "ff8a30" } },
            { "Riot", new Look { Left = "ff3a50", Right = "8fb4ff", Size = 0.54f, Up = 0.02f } }, { "Jax", new Look { Left = "ff8a40", Right = "3a7cff" } }, { "Kao", new Look { Left = "ff5a30", Right = "ffc080" } }, { "Brick", new Look { Left = "6fb0ff", Right = "ff4040", Size = 0.52f } }, { "Blaze", new Look { Left = "ff7a10", Right = "ff2a40" } },
            { "Vexa", new Look { Left = "40e0ff", Right = "c8d8ff" } }, { "Krane", new Look { Left = "40d0ff", Right = "ff8030", Size = 0.52f } }, { "Zero", new Look { Left = "30ffe0", Right = "7fa8ff" } },
        };

        private static Vector3 Mirror(Vector3 v) => new Vector3(-v.x, v.y, v.z); // Unity to studio

        /// <summary>Place and direction of the face of a posed fighter, in the studio.</summary>
        public static (Vector3 at, Vector3 to) Face(string fighter, GameObject go)
        {
            Transform head = go.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.Head); var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(FighterAssets.PrefabOf(fighter)); Transform rest = prefab.GetComponentsInChildren<Transform>().First(t => t.name == head.name); Quaternion bind = Quaternion.Inverse(prefab.transform.rotation) * rest.rotation;
            return (Mirror(go.transform.InverseTransformPoint(head.position)), Mirror(go.transform.InverseTransformDirection(head.rotation * (Quaternion.Inverse(bind) * Vector3.forward))).normalized);
        }

        private static void Flip(string file)
        {
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false); t.LoadImage(System.IO.File.ReadAllBytes(file)); Color32[] a = t.GetPixels32(), b = new Color32[a.Length]; int w = t.width; for (int i = 0; i < a.Length; i++) b[i] = a[i / w * w + w - 1 - i % w];
            t.SetPixels32(b); System.IO.File.WriteAllBytes(file, t.EncodeToPNG()); Object.DestroyImmediate(t);
        }

        /// <summary>Their icons are painted pictures (Tools/UiArt/src/portraits), not shots of the models: Install leaves them alone.</summary>
        private static readonly string[] Painted = { "Kai", "Rick", "Alex" };

        /// <summary>Head and shoulders, looking to the right.</summary>
        /// <summary>Paints the portraits of the health bars and gives them to the prefabs of the game.</summary>
        public static string Install(string names, string samples)
        {
            const string to = "Assets/Art/UI/Neon/Portraits/", tmp = "Temp/Portraits"; System.IO.Directory.CreateDirectory(tmp); string log = Faces(names, tmp, "256", samples);
            foreach (var r in FighterCasting.Roles.Where(r => !Painted.Contains(r.Fighter) && (names == "all" || names.Split(',').Contains(r.Fighter)))) { string file = to + System.IO.Path.GetFileNameWithoutExtension(r.Prefab) + ".png"; System.IO.File.Copy(tmp + "/" + r.Fighter + ".png", file, true); AssetDatabase.ImportAsset(file); NeonUiSprites.ImportSprite(file, Vector4.zero, 256); }
            return log + FighterCasting.Cast(names);
        }

        public static string Faces(string names, string folder, string pixels, string samples)
        {
            string log = ""; int px = int.Parse(pixels); foreach (var p in Looks)
            {
                if (names != "all" && !names.Split(',').Contains(p.Key)) continue; Look l = p.Value; GameObject go = Cast.Pose(p.Key, l.Clip, l.Fix);
                try
                {
                    var k = new Kit { Round = l.Round, Sky = new Sky { Top = Kit.Lin("4c5868") * 0.55f, Side = Kit.Lin("465364") * 0.5f, Low = Kit.Lin("2a323e") * 0.45f, Front = Kit.Lin("7c8898") * 0.62f } }; k.Actor(go, Matrix4x4.identity, 2048); var face = Face(p.Key, go); float yaw = Mathf.Atan2(face.to.x, face.to.z) * Mathf.Rad2Deg + (l.Mirrored ? -l.Turn : l.Turn); Quaternion q = Quaternion.Euler(0, yaw, 0); Vector3 f = q * Vector3.forward, r = q * (l.Mirrored ? Vector3.left : Vector3.right), u = Vector3.up;
                    k.Sun(f * 0.85f + r * 0.50f + u * 0.50f, l.Key, 3.1f, 0.22f); k.Sun(-f * 0.95f - r * 0.75f + u * 0.40f, l.Left, 6.5f, 0.12f); k.Sun(-f * 0.90f + r * 0.80f + u * 0.25f, l.Right, 6.0f, 0.12f); k.Sun(f * 0.1f - r * 1f + u * 0.05f, l.Left, 0.30f, 0.4f);
                    Vector3 target = face.at + u * (0.075f + l.Up) + r * l.Side + new Vector3(face.to.x, 0, face.to.z) * 0.03f; Film film = Film.Night; film.Exposure = 1.15f; film.FogFrom = 1000; film.Bloom = 0.05f; film.Contrast = 1.08f; film.Saturation = 1.10f; film.Shade = Kit.Lin("10161e") * 0.03f;
                    using (var plate = Plate.Shoot(k, Plate.Camera(target, yaw, l.Pitch, l.Size, 18, 1), px, px, int.Parse(samples), 3, 0.0006f)) log += plate.Save(folder + "/" + p.Key + ".png", film) + "\n"; if (l.Mirrored) Flip(folder + "/" + p.Key + ".png");
                }
                finally { Object.DestroyImmediate(go); }
            }
            return log;
        }
    }
}
