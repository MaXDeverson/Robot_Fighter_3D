using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>Neon hit, defend and dust effects. The prefabs keep their names and places, so the combat code spawns them as before.</summary>
public static class NeonEffects
{
    private const string Tex = "Assets/Art/Textures/Neon/Effects/", Mat = "Assets/Art/Materials/Neon/";

    [MenuItem("Tools/Neon Stages/Rebuild effects")]
    public static void Rebuild()
    {
        foreach (string file in Directory.GetFiles(Tex, "*.png"))
            NeonStageBuilder.Import(Tex + Path.GetFileName(file), true, true, TextureWrapMode.Clamp, true, 256, 1);

        Color hot = new Color(1f, 0.62f, 0.16f), white = new Color(1f, 0.95f, 0.8f), red = new Color(1f, 0.28f, 0.08f);
        Save("Assets/Resources/HitEffect.prefab", 0.7f, root =>
        {
            Flash(root, "Flash", "burst", new Color(1f, 0.8f, 0.45f), 1.05f, 0.09f, 5);
            Flash(root, "Glow", "glow", new Color(1f, 0.42f, 0.08f, 0.6f), 1.9f, 0.16f, 3);
            Ring(root, "Ring", hot, 1.5f, 0.2f);
            Sparks(root, "Sparks", hot, white, 22, 8f, 0.36f, 1.2f, 0.10f);
            Sparks(root, "Embers", red, hot, 9, 3.6f, 0.6f, 2.4f, 0.055f);
        });
        Color cyan = new Color(0.3f, 0.9f, 1f), blue = new Color(0.35f, 0.5f, 1f);
        Save("Assets/_Prefabs/BeatEmUp/Effects/DefendEffect.prefab", 0.6f, root =>
        {
            Flash(root, "Shield", "hex", cyan, 1.7f, 0.26f, 4);
            Flash(root, "Glow", "glow", new Color(0.2f, 0.5f, 1f, 0.6f), 2.2f, 0.2f, 3);
            Sparks(root, "Sparks", cyan, blue, 9, 4.5f, 0.3f, 0.8f, 0.06f);
        });
        Dust("Assets/_Prefabs/BeatEmUp/Effects/DustEffectLand.prefab", 9, 1.6f);
        Dust("Assets/_Prefabs/BeatEmUp/Effects/DustEffectJump.prefab", 6, 1.1f);
        AssetDatabase.SaveAssets();
    }

    // ------------------------------------------------------------------------------------------------ Hurricane Kick

    private const string Hurricane = "Assets/_Prefabs/BeatEmUp/Effects/HurricaneEffect.prefab", HurricaneMeshes = "Assets/_Prefabs/BeatEmUp/Effects/HurricaneBands.asset";

    [MenuItem("Tools/Neon Stages/Rebuild the hurricane effect")]
    public static void RebuildHurricane()
    {
        PaintWind(Tex + "wind.png");
        NeonStageBuilder.Import(Tex + "wind.png", true, true, TextureWrapMode.Clamp, true, 256, 1);
        Material wind = Material("wind", "Neon/Particle");
        Color ice = new Color(0.45f, 0.85f, 1f), sun = new Color(1f, 0.8f, 0.2f);

        if (AssetDatabase.LoadMainAssetAtPath(HurricaneMeshes) != null) AssetDatabase.DeleteAsset(HurricaneMeshes);
        var root = new GameObject("HurricaneEffect");
        try
        {
            Transform swoosh = Band(root.transform, "Swoosh", wind, 0f, 0.84f, 0.86f, 0.3f, 130f, new Color(ice.r, ice.g, ice.b, 0.7f));
            // sparks thrown off the leg
            ParticleSystem sparks = System(swoosh, "Sparks", "spark", Color.white, 0.4f, 60, "Neon/Particle", 6);
            Stream(sparks, 55f);
            var main = sparks.main;
            main.startColor = new ParticleSystem.MinMaxGradient(ice, sun);
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.42f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.06f);
            main.gravityModifier = 0.5f;
            sparks.transform.localPosition = new Vector3(0, 0, 0.8f); // the foot
            Circle(sparks, 0.1f, 1f);
            Drag(sparks, 2f); Fade(sparks);
            var stretched = sparks.GetComponent<ParticleSystemRenderer>();
            stretched.renderMode = ParticleSystemRenderMode.Stretch; stretched.lengthScale = 2.2f; stretched.velocityScale = 0.07f;

            var so = new SerializedObject(root.AddComponent<HurricaneEffect>());
            so.FindProperty("_swoosh").objectReferenceValue = swoosh;
            Fill(so.FindProperty("_particles"), new Object[] { sparks });
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, Hurricane);
        }
        finally { Object.DestroyImmediate(root); }
    }

    private static void Fill(SerializedProperty array, Object[] values)
    {
        array.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
    }

    private static void Stream(ParticleSystem p, float rate)
    {
        var main = p.main;
        main.loop = true;
        var emission = p.emission;
        emission.SetBursts(new ParticleSystem.Burst[0]);
        emission.rateOverTime = rate;
    }

    private static void Circle(ParticleSystem p, float radius, float thickness)
    {
        var shape = p.shape;
        shape.enabled = true; shape.shapeType = ParticleSystemShapeType.Circle; shape.radius = radius; shape.radiusThickness = thickness; shape.rotation = new Vector3(90, 0, 0);
    }

    /// <summary>A part of an upright ring: brightest at +Z, fading to the side the fighter comes from.</summary>
    private static Transform Band(Transform root, string name, Material material, float y, float below, float above, float height, float degrees, Color color)
    {
        const int steps = 48;
        var points = new Vector3[(steps + 1) * 2]; var uv = new Vector2[points.Length]; var colors = new Color[points.Length]; var triangles = new int[steps * 6];
        for (int i = 0; i <= steps; i++)
        {
            float t = i / (float)steps, a = t * degrees * Mathf.Deg2Rad;
            var side = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
            float half = height / 2f * (1f - 0.5f * t);
            points[i * 2] = side * below + Vector3.down * half;
            points[i * 2 + 1] = side * above + Vector3.up * half;
            uv[i * 2] = new Vector2(t, 0); uv[i * 2 + 1] = new Vector2(t, 1);
            colors[i * 2] = colors[i * 2 + 1] = color;
            if (i == steps) break;
            int k = i * 6, v = i * 2;
            triangles[k] = v; triangles[k + 1] = v + 1; triangles[k + 2] = v + 2; triangles[k + 3] = v + 2; triangles[k + 4] = v + 1; triangles[k + 5] = v + 3;
        }
        var mesh = new Mesh { name = name, vertices = points, uv = uv, colors = colors, triangles = triangles };
        mesh.RecalculateBounds();
        if (AssetDatabase.LoadMainAssetAtPath(HurricaneMeshes) == null) AssetDatabase.CreateAsset(mesh, HurricaneMeshes);
        else AssetDatabase.AddObjectToAsset(mesh, HurricaneMeshes);

        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(root, false);
        go.transform.localPosition = new Vector3(0, y, 0);
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.GetComponent<MeshRenderer>();
        r.sharedMaterial = material;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
        r.sortingOrder = 4;
        return go.transform;
    }

    /// <summary>Streaks of wind: the front edge on the left, the tail on the right.</summary>
    private static void PaintWind(string path)
    {
        const int w = 256, h = 64;
        var streaks = new[] { new Vector3(0.5f, 0.10f, 1f), new Vector3(0.68f, 0.035f, 0.8f), new Vector3(0.3f, 0.045f, 0.75f), new Vector3(0.83f, 0.025f, 0.45f), new Vector3(0.16f, 0.025f, 0.5f) }; // height, thickness, length
        var texture = new Texture2D(w, h, TextureFormat.RGBA32, false);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w, v = (y + 0.5f) / h, alpha = 0f;
                foreach (Vector3 s in streaks)
                {
                    float d = (v - s.x) / s.y, along = Mathf.Clamp01(1f - u / s.z);
                    alpha += Mathf.Exp(-d * d) * along;
                }
                float body = 0.45f * Mathf.Pow(1f - u, 1.5f) * Mathf.Pow(Mathf.Sin(v * Mathf.PI), 2f);
                alpha = Mathf.Clamp01(alpha + body) * Mathf.SmoothStep(0f, 1f, (u - 0.12f * Mathf.Pow(2f * v - 1f, 2f)) / 0.12f);
                texture.SetPixel(x, y, new Color(1, 1, 1, alpha));
            }
        File.WriteAllBytes(path, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(path);
    }

    private static void Dust(string path, int count, float speed)
    {
        Save(path, 1f, root =>
        {
            ParticleSystem p = System(root, "Dust", "smoke", new Color(0.62f, 0.5f, 0.85f, 0.42f), 0.55f, count, "Legacy Shaders/Particles/Alpha Blended", 2);
            var main = p.main;
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.75f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            var shape = p.shape;
            shape.enabled = true; shape.shapeType = ParticleSystemShapeType.Circle; shape.radius = 0.25f; shape.rotation = new Vector3(90, 0, 0);
            Drag(p, 2.5f); Grow(p, 0.6f, 1.5f); Fade(p);
        });
    }

    private static void Flash(Transform root, string name, string tex, Color color, float size, float life, int order)
    {
        ParticleSystem p = System(root, name, tex, color, life, 1, "Neon/Particle", order);
        var main = p.main;
        main.startSpeed = 0f; main.startSize = size;
        main.startRotation = tex == "burst" ? new ParticleSystem.MinMaxCurve(0f, 6.28f) : new ParticleSystem.MinMaxCurve(0f);
        var shape = p.shape; shape.enabled = false;
        Grow(p, 0.55f, 1.1f); Fade(p);
    }

    private static void Ring(Transform root, string name, Color color, float size, float life)
    {
        ParticleSystem p = System(root, name, "ring", color, life, 1, "Neon/Particle", 4);
        var main = p.main;
        main.startSpeed = 0f; main.startSize = size;
        var shape = p.shape; shape.enabled = false;
        Grow(p, 0.2f, 1f); Fade(p);
    }

    private static void Sparks(Transform root, string name, Color a, Color b, int count, float speed, float life, float gravity, float width)
    {
        ParticleSystem p = System(root, name, "spark", Color.white, life, count, "Neon/Particle", 6);
        var main = p.main;
        main.startColor = new ParticleSystem.MinMaxGradient(a, b);
        main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.5f, life);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.45f, speed);
        main.startSize = new ParticleSystem.MinMaxCurve(width * 0.6f, width);
        main.gravityModifier = gravity;
        var shape = p.shape;
        shape.enabled = true; shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = 0.12f; shape.scale = new Vector3(1f, 1f, 0.35f);
        Drag(p, 2f); Fade(p);
        var r = p.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Stretch; r.lengthScale = 2.2f; r.velocityScale = 0.07f;
    }

    private static ParticleSystem System(Transform root, string name, string tex, Color color, float life, int count, string shader, int order)
    {
        var go = new GameObject(name, typeof(ParticleSystem));
        go.transform.SetParent(root, false);
        var p = go.GetComponent<ParticleSystem>();
        p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = p.main;
        main.duration = 0.5f; main.loop = false; main.playOnAwake = true;
        main.startLifetime = life; main.startColor = color; main.maxParticles = count + 2;
        main.simulationSpace = ParticleSystemSimulationSpace.World; main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        var emission = p.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = Material(tex, shader);
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        r.sortingOrder = order;
        return p;
    }

    private static void Grow(ParticleSystem p, float from, float to)
    {
        var s = p.sizeOverLifetime;
        s.enabled = true;
        s.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, from, 0, 3), new Keyframe(1, to, 0, 0)));
    }

    private static void Fade(ParticleSystem p)
    {
        var c = p.colorOverLifetime;
        c.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0.9f, 0.45f), new GradientAlphaKey(0, 1) });
        c.color = g;
    }

    private static void Drag(ParticleSystem p, float drag)
    {
        var l = p.limitVelocityOverLifetime;
        l.enabled = true; l.limit = 100f; l.dampen = 0f; l.drag = drag;
    }

    private static Material Material(string tex, string shader)
    {
        string path = Mat + "Effect " + tex + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, path); }
        m.shader = Shader.Find(shader);
        m.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(Tex + tex + ".png");
        EditorUtility.SetDirty(m);
        return m;
    }

    private static void Save(string path, float life, global::System.Action<Transform> fill)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            for (int i = root.transform.childCount - 1; i >= 0; i--) Object.DestroyImmediate(root.transform.GetChild(i).gameObject);
            foreach (ParticleSystem p in root.GetComponents<ParticleSystem>()) Object.DestroyImmediate(p);
            foreach (ParticleSystemRenderer p in root.GetComponents<ParticleSystemRenderer>()) Object.DestroyImmediate(p);
            root.GetComponent<TimeToLive>().LifeTime = life;
            fill(root.transform);
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }
}
