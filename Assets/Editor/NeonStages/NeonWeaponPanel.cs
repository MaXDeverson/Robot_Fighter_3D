using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>The panel of the weapon in the fight HUD, and the pictures of the weapons on it, which are shot from the prefabs held in the hand.</summary>
public static partial class NeonInterfaceBuilder
{
    private const string Pickups = "Assets/_Prefabs/BeatEmUp/Pickups/";

    // the pickup and its picture
    private static readonly Dictionary<string, string> WeaponIcons = new Dictionary<string, string>
    {
        { "PickupBaseballBat", "weapon_bat" }, { "PickupKatana", "weapon_katana" }, { "PickupSword", "weapon_sword" }, { "PickupKnife", "weapon_knife" }, { "PickupGun", "weapon_gun" },
    };

    [MenuItem("Tools/Neon Stages/Add the weapon panel")]
    public static void AddWeaponPanel()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        ShootWeapons();
        Scene scene = EditorSceneManager.OpenScene(Scenes + "GamePlay.unity");
        WeaponPlate(All<UIJoystick>(scene).First().GetComponentInParent<Canvas>(true).rootCanvas.transform.Find("HUD"));

        // the weapons of the choice before a mission look like the pickups with the same hand prefab
        foreach (PlayerSpawnPoint spawn in All<PlayerSpawnPoint>(scene))
        {
            foreach (Weapon weapon in spawn._weapons)
                foreach (string pickup in WeaponIcons.Keys)
                {
                    Weapon same = Pickup(pickup).weapon;
                    if (same.playerHandPrefab != weapon.playerHandPrefab) continue;
                    weapon.icon = same.icon;
                    weapon.weaponName = same.weaponName;
                }
            EditorUtility.SetDirty(spawn);
            if (PrefabUtility.IsPartOfPrefabInstance(spawn)) PrefabUtility.RecordPrefabInstancePropertyModifications(spawn);
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static WeaponPickup Pickup(string name) => AssetDatabase.LoadAssetAtPath<GameObject>(Pickups + name + ".prefab").GetComponent<WeaponPickup>();

    private static void WeaponPlate(Transform hud)
    {
        Font font = hud.GetComponentInChildren<UIHUDHealthBar>(true).nameField.font;
        var root = Child<RectTransform>(hud, "Neon Weapon");
        // between the joystick and the buttons, which reach further in than the joystick
        Place(root, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-46, 18), new Vector2(440, 124));
        var group = root.GetComponent<CanvasGroup>();
        if (group == null) group = root.gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = group.interactable = false;

        Image plate = Child<Image>(root, "Plate");
        Plate(plate, "hud_panel", 124);
        Place(plate.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(440, 124));

        Image icon = Child<Image>(plate.transform, "Icon");
        Picture(icon, "weapon_bat");
        icon.preserveAspect = true;
        Place(icon.rectTransform, new Vector2(0, 0.5f), Mid, new Vector2(72, 0), new Vector2(112, 112));

        Text title = Label(plate.transform, "Name", font, "BASEBALL BAT", 36, White, TextAnchor.MiddleLeft);
        Place(title.rectTransform, TopLeft, TopLeft, new Vector2(140, -12), new Vector2(204, 50));
        title.resizeTextForBestFit = true;
        title.resizeTextMinSize = 20;
        title.resizeTextMaxSize = 36;
        title.horizontalOverflow = HorizontalWrapMode.Wrap;
        title.verticalOverflow = VerticalWrapMode.Truncate;

        Image dot = Child<Image>(plate.transform, "Dot");
        Picture(dot, "hud_dot");
        dot.color = Sun;
        Place(dot.rectTransform, new Vector2(0, 0), Mid, new Vector2(152, 36), new Vector2(24, 24));

        Image line = Child<Image>(plate.transform, "Line");
        line.color = new Color(Trace.r, Trace.g, Trace.b, 0.6f);
        Place(line.rectTransform, new Vector2(1, 0.5f), Mid, new Vector2(-92, 0), new Vector2(2, 80));
        Text damage = Label(plate.transform, "Damage", font, "6", 58, Sun, TextAnchor.MiddleCenter);
        Place(damage.rectTransform, new Vector2(1, 1), Mid, new Vector2(-47, -48), new Vector2(84, 64));
        Text word = Label(plate.transform, "Damage Word", font, "DAMAGE", 20, White, TextAnchor.MiddleCenter);
        Place(word.rectTransform, new Vector2(1, 0), Mid, new Vector2(-47, 30), new Vector2(84, 26));

        var panel = root.GetComponent<WeaponPanel>();
        if (panel == null) panel = root.gameObject.AddComponent<WeaponPanel>();
        var so = new SerializedObject(panel);
        so.FindProperty("_group").objectReferenceValue = group;
        so.FindProperty("_plate").objectReferenceValue = plate.rectTransform;
        so.FindProperty("_icon").objectReferenceValue = icon;
        so.FindProperty("_name").objectReferenceValue = title;
        so.FindProperty("_damage").objectReferenceValue = damage;
        so.FindProperty("_dot").objectReferenceValue = dot;
        so.FindProperty("_ready").colorValue = Sun;
        so.FindProperty("_spent").colorValue = new Color(Trace.r, Trace.g, Trace.b, 0.35f);
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Paints the pictures of the weapons and gives them to the pickups.</summary>
    [MenuItem("Tools/Neon Stages/Shoot the weapon icons")]
    public static void ShootWeapons()
    {
        SaveSprite("hud_dot", Dot(64), 64);
        foreach (KeyValuePair<string, string> icon in WeaponIcons)
        {
            SaveSprite(icon.Value, Shoot(Pickup(icon.Key).weapon.playerHandPrefab, 256), 256);
            string path = Pickups + icon.Key + ".prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            root.GetComponent<WeaponPickup>().weapon.icon = NeonUiSprites.Get(icon.Value);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void SaveSprite(string name, Texture2D texture, int size)
    {
        string path = NeonUiSprites.Dir + name + ".png";
        File.WriteAllBytes(path, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(path);
        NeonUiSprites.ImportSprite(path, Vector4.zero, size);
    }

    private static Texture2D Dot(int size)
    {
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                texture.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(size * 0.5f - 2 - Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), Vector2.one * size * 0.5f))));
        texture.Apply();
        return texture;
    }

    /// <summary>The weapon from its broad side, laid from the lower left to the upper right, with a pale edge that keeps dark ones readable.</summary>
    private static Texture2D Shoot(GameObject prefab, int size)
    {
        Scene stage = EditorSceneManager.NewPreviewScene();
        try
        {
            var pivot = new GameObject("Pivot");
            SceneManager.MoveGameObjectToScene(pivot, stage);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, stage);
            go.transform.localScale = Vector3.one * 100;
            foreach (ParticleSystem effect in go.GetComponentsInChildren<ParticleSystem>(true)) effect.gameObject.SetActive(false);

            var points = new List<Vector3>();
            foreach (MeshFilter filter in go.GetComponentsInChildren<MeshFilter>())
                foreach (Vector3 v in filter.sharedMesh.vertices) points.Add(filter.transform.TransformPoint(v));

            // the long side is between the two points furthest apart, the broad side is where the rest lies furthest from that line
            Vector3 a = Furthest(points, points[0]), b = Furthest(points, a), length = (b - a).normalized;
            Vector3 broad = points.Select(p => Vector3.ProjectOnPlane(p - a, length)).OrderByDescending(p => p.sqrMagnitude).First().normalized;
            Vector3 middle = (a + b) / 2;
            // the handle is where the hand is, at the origin of the prefab
            if (Vector3.Distance(b, go.transform.position) < Vector3.Distance(a, go.transform.position)) length = -length;
            pivot.transform.SetPositionAndRotation(middle, Quaternion.LookRotation(Vector3.Cross(length, broad), broad));
            go.transform.SetParent(pivot.transform, true);
            pivot.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0, 0, 45));
            points.Clear();
            foreach (MeshFilter filter in go.GetComponentsInChildren<MeshFilter>())
                foreach (Vector3 v in filter.sharedMesh.vertices) points.Add(filter.transform.TransformPoint(v));
            float left = points.Min(p => p.x), right = points.Max(p => p.x), low = points.Min(p => p.y), high = points.Max(p => p.y), depth = points.Max(p => Mathf.Abs(p.z)) + 1;

            var camera = new GameObject("Camera").AddComponent<Camera>();
            SceneManager.MoveGameObjectToScene(camera.gameObject, stage);
            camera.scene = stage;
            camera.orthographic = true;
            camera.orthographicSize = Mathf.Max(right - left, high - low) / 2 * 1.1f;
            camera.transform.position = new Vector3((left + right) / 2, (low + high) / 2, -depth);
            camera.nearClipPlane = 0.01f;
            camera.farClipPlane = depth * 2;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.clear;
            foreach ((Vector3 turn, float power) in new[] { (new Vector3(35, 25, 0), 1.6f), (new Vector3(-20, -50, 0), 0.8f) })
            {
                var lamp = new GameObject("Light").AddComponent<Light>();
                SceneManager.MoveGameObjectToScene(lamp.gameObject, stage);
                lamp.type = LightType.Directional;
                lamp.intensity = power;
                lamp.transform.rotation = Quaternion.Euler(turn);
            }

            const int fine = 4;
            var target = RenderTexture.GetTemporary(size * fine, size * fine, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            RenderTexture before = RenderTexture.active;
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            var big = new Texture2D(size * fine, size * fine, TextureFormat.RGBA32, false);
            big.ReadPixels(new Rect(0, 0, size * fine, size * fine), 0, 0);
            RenderTexture.active = before;
            camera.targetTexture = null;
            RenderTexture.ReleaseTemporary(target);
            Texture2D picture = Edge(big, size, fine);
            Object.DestroyImmediate(big);
            return picture;
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(stage);
        }
    }

    private static Vector3 Furthest(List<Vector3> points, Vector3 from) => points.OrderByDescending(p => (p - from).sqrMagnitude).First();

    /// <summary>Scales the shot down and draws a pale line of two pixels around it.</summary>
    private static Texture2D Edge(Texture2D big, int size, int fine)
    {
        Color[] source = big.GetPixels();
        var small = new Color[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                Color sum = Color.clear;
                for (int j = 0; j < fine; j++)
                    for (int i = 0; i < fine; i++)
                    {
                        Color c = source[(y * fine + j) * size * fine + x * fine + i];
                        sum += new Color(c.r * c.a, c.g * c.a, c.b * c.a, c.a);
                    }
                small[y * size + x] = sum / (fine * fine);
            }

        var result = new Color[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float around = 0;
                for (int j = -3; j <= 3; j++)
                    for (int i = -3; i <= 3; i++)
                    {
                        if (x + i < 0 || y + j < 0 || x + i >= size || y + j >= size) continue;
                        around = Mathf.Max(around, small[(y + j) * size + x + i].a * Mathf.Clamp01(3 - Mathf.Sqrt(i * i + j * j)));
                    }
                Color c = small[y * size + x];
                float edge = around * (1 - c.a), alpha = c.a + edge;
                if (alpha > 0) result[y * size + x] = new Color((c.r + White.r * edge) / alpha, (c.g + White.g * edge) / alpha, (c.b + White.b * edge) / alpha, alpha);
            }
        var picture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        picture.SetPixels(result);
        picture.Apply();
        return picture;
    }
}
