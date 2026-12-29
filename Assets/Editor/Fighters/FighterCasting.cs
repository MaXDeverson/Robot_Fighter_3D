using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Who plays whom: puts the fighters into the prefabs of the game in place of their old graphics. The prefabs themselves, their
/// GUIDs and the components on the root stay, only the graphics child is new and everything that pointed into it is linked again.
/// </summary>
public static class FighterCasting
{
    public struct Role
    {
        public string Prefab, Fighter, Title; public float Size; public bool Hero;
        public Role(string prefab, string fighter, string title, float size, bool hero = false) { Prefab = "Assets/_Prefabs/" + prefab + ".prefab"; Fighter = fighter; Title = title; Size = size; Hero = hero; }
    }

    public static readonly Role[] Roles =
    {
        // in the order of the character selection
        new Role("Players/newaz_sharif (1)", "Kai", "KAI SHIN", 1.00f, true), new Role("Players/Vampire Hunter 1", "Rick", "RICK MASON", 1.00f, true), new Role("Players/newaz_bhai", "Kira", "KIRA SATO", 1.00f, true),
        new Role("Players/NAWAZ_GANJA", "Alex", "ALEX HAYES", 1.00f, true), new Role("Players/khowaja_sahib", "Jin", "JIN PARK", 1.00f, true),
        new Role("Enemies/Enemy Robot", "Riot", "RIOT", 1.00f), new Role("Enemies/Wrestler", "Jax", "JAX CARTER", 1.00f), new Role("Enemies/Wrestler 2", "Kao", "KAO SIRIWAT", 1.00f), new Role("Enemies/Sumo", "Brick", "BRICK COLE", 1.00f),
        new Role("Enemies/Wasp Robot ban", "Blaze", "BLAZE", 1.00f), new Role("Enemies/vimpire", "Vexa", "VEXA", 1.00f), new Role("Enemies/baba", "Krane", "KRANE", 1.00f), new Role("Enemies/Purple", "Zero", "ZERO", 1.00f),
    };

    /// <summary>Replaces the graphics in the prefabs of the named fighters ("all" = everybody).</summary>
    public static string Cast(string names)
    {
        string log = ""; foreach (Role r in Roles) if (names == "all" || names.Split(',').Contains(r.Fighter)) log += Cast(r) + "\n"; AssetDatabase.SaveAssets(); return log;
    }

    private static string Cast(Role role)
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(FighterAssets.PrefabOf(role.Fighter)); if (model == null) return role.Fighter + ": not built yet";
        GameObject root = PrefabUtility.LoadPrefabContents(role.Prefab);
        try
        {
            // what the old graphics knew
            UnitAnimator old = root.GetComponentsInChildren<UnitAnimator>(true).OrderByDescending(u => u.gameObject.activeSelf).First(); var mind = old.GetComponent<Animator>(); Quaternion turn = old.transform.localRotation; int layer = old.gameObject.layer;
            var effects = new[] { old.DustEffectLand, old.DustEffectJump, old.HitEffect, old.DefendEffect }; RuntimeAnimatorController brain = mind.runtimeAnimatorController; var update = mind.updateMode; bool motion = mind.applyRootMotion;
            foreach (Transform c in root.transform.Cast<Transform>().Where(c => c.name != "BlobShadow").ToArray()) Object.DestroyImmediate(c.gameObject);

            var gfx = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform); gfx.name = role.Fighter; gfx.transform.SetLocalPositionAndRotation(Vector3.zero, turn); gfx.transform.localScale = Vector3.one * role.Size;
            foreach (Transform t in gfx.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
            var an = gfx.GetComponent<Animator>(); an.runtimeAnimatorController = brain; an.updateMode = update; an.applyRootMotion = motion; an.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            var ua = gfx.AddComponent<UnitAnimator>(); ua.DustEffectLand = effects[0]; ua.DustEffectJump = effects[1]; ua.HitEffect = effects[2]; ua.DefendEffect = effects[3]; gfx.AddComponent<OpenStance>();

            Transform Bone(string n) => gfx.GetComponentsInChildren<Transform>(true).First(t => t.name == "Bip001 " + n);
            var health = root.GetComponent<HealthSystem>(); health.PlayerName = role.Title;
            if (root.TryGetComponent(out PlayerCombat fight)) fight.weaponBone = Grip(Bone("R Hand"));
            if (root.TryGetComponent(out EnemyActions ai)) { ai.animator = ua; ai.GFX = gfx; ai.pickARandomName = false; ai.enemyName = role.Title; }
            var portrait = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/Neon/Portraits/" + root.name + ".png"); if (portrait != null) health.HUDPortrait = portrait;
            PrefabUtility.SaveAsPrefabAsset(root, role.Prefab); return $"{role.Fighter} -> {role.Prefab}: controller {(brain ? brain.name : "-")}, layer {layer}";
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    /// <summary>Place for weapons in the fist, turned and scaled like the hand of the old models that the weapons were made for.</summary>
    private static Transform Grip(Transform hand)
    {
        var g = new GameObject("Grip").transform; g.gameObject.layer = hand.gameObject.layer; g.SetParent(hand, false); g.SetLocalPositionAndRotation(GripAt, Quaternion.Euler(GripTurn)); g.localScale = Vector3.one * GripScale; return g;
    }
    // measured by MeasureGrip
    private static readonly Vector3 GripAt = Vector3.zero, GripTurn = new Vector3(0, 172.5f, 177.5f); private const float GripScale = 0.0085f;

    /// <summary>How the hand of an old model stands compared with that of a fighter in the same moment of an animation.</summary>
    public static string MeasureGrip(string prefab, string fighter)
    {
        var clip = AssetDatabase.LoadAllAssetsAtPath("Assets/Art/Animations/BeatEmUp/Player/Char1@SwingWeapon.FBX").OfType<AnimationClip>().First(a => !a.name.StartsWith("__")); string log = "";
        GameObject a = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(prefab)), b = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(FighterAssets.PrefabOf(fighter)));
        try
        {
            Transform hand = a.GetComponent<PlayerCombat>().weaponBone; GameObject body = a.GetComponentInChildren<UnitAnimator>().gameObject; body.transform.SetParent(null, false); body.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); Transform mine = b.GetComponentsInChildren<Transform>().First(t => t.name == "Bip001 R Hand");
            foreach (float k in new[] { 0.1f, 0.35f, 0.6f }) { clip.SampleAnimation(body, clip.length * k); clip.SampleAnimation(b, clip.length * k); Quaternion q = Quaternion.Inverse(mine.rotation) * hand.rotation; log += $"at {k}: turn {q.eulerAngles} old lossy {hand.lossyScale} mine {mine.lossyScale} old hand {hand.position} mine {mine.position}; child of old hand {(hand.childCount > 0 ? hand.GetChild(0).name + " " + hand.InverseTransformPoint(hand.GetChild(0).position) : "-")}\n"; }
        }
        finally { Object.DestroyImmediate(a); Object.DestroyImmediate(b); }
        return log;
    }
}
