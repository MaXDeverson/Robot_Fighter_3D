using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Puts the fighters into the character selection of the menu. The roots that <see cref="Garrage"/> switches on and off stay,
/// everything below them is made anew; the order is the one of the players in <see cref="FighterCasting.Roles"/>.
/// </summary>
public static class FighterGarage
{
    private const string Scene = "Assets/_Scenes/Menu.unity";
    // on the ring of the background picture, turned a little to the side
    private static readonly Vector3 Place = new Vector3(5.62f, -1.0f, 0f); private const float Size = 5.35f, Turn = 200f;

    public static string Rebuild()
    {
        var scene = EditorSceneManager.OpenScene(Scene); var garage = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Garrage>(true)).First(); FighterCasting.Role[] heroes = FighterCasting.Roles.Where(r => r.Hero).ToArray(); string log = "";
        RuntimeAnimatorController brain = garage.characters[0].GetComponentsInChildren<Animator>(true).Select(a => a.runtimeAnimatorController).First(c => c != null);
        GameObject[] places = garage.characters.Where(c => c != null).ToArray(); // the number of a fighter who is gone stays empty
        for (int i = 0; i < places.Length; i++) log += Dress(places[i], heroes[i], brain) + "\n";
        Light sun = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Light>(true)).First(l => l.type == LightType.Directional); sun.color = new Color(1f, 0.93f, 0.88f); sun.intensity = 1.12f; sun.shadows = LightShadows.None; sun.transform.rotation = Quaternion.Euler(44, 28, 0);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(0.36f, 0.30f, 0.54f); RenderSettings.ambientEquatorColor = new Color(0.30f, 0.21f, 0.42f); RenderSettings.ambientGroundColor = new Color(0.20f, 0.12f, 0.27f);
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); return log;
    }

    private static string Dress(GameObject root, FighterCasting.Role role, RuntimeAnimatorController brain)
    {
        if (PrefabUtility.IsPartOfPrefabInstance(root)) PrefabUtility.UnpackPrefabInstance(PrefabUtility.GetOutermostPrefabInstanceRoot(root), PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        foreach (Transform c in root.transform.Cast<Transform>().ToArray()) Object.DestroyImmediate(c.gameObject);
        foreach (Component c in root.GetComponents<Component>().Where(c => !(c is Transform)).OrderBy(c => c is Animator).ToArray()) Object.DestroyImmediate(c);
        root.name = role.Fighter; root.transform.SetPositionAndRotation(Place, Quaternion.Euler(0, Turn, 0)); root.transform.localScale = Vector3.one * Size;

        new GameObject("Pivot").transform.SetParent(root.transform, false); // Garrage places the first child, that must not be the body
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(FighterAssets.PrefabOf(role.Fighter)); var gfx = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform); gfx.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity); gfx.transform.localScale = Vector3.one * role.Size;
        var an = gfx.GetComponent<Animator>(); an.runtimeAnimatorController = brain; an.applyRootMotion = false; gfx.AddComponent<EmptyUnitAnimator>();
        return $"{role.Fighter}: controller {brain.name}, first state clip {brain.animationClips.First().name}";
    }
}
