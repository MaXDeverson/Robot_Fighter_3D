using System;
using Cysharp.Threading.Tasks;
using UnityEngine.SceneManagement;
using Zenject;

public class SceneLoader
{
    private const string BootSceneName = "Boot";

    public void LoadScene(SceneType sceneType)
    {
        string sceneName = string.Empty;
        switch (sceneType)
        {
            case SceneType.MenuScene:
                sceneName = "Menu";
                break;
            case SceneType.GameplayScene:
                sceneName = "GamePlay";
                break;
            case SceneType.AdaptivePerformanceTestScene:
                sceneName = "AdaptivePerformanceTest";
                break;
        }
        LoadScene(sceneName);
    }

    private void LoadScene(string scene)
    {
        SceneManager.LoadSceneAsync(scene);
    }

    /// <summary>
    /// Starts the game over through the boot scene, as on the first launch: the project context with everything it built
    /// (the settings, the ads, the analytics) is destroyed and the boot scene builds it again from the saves.
    /// <paramref name="wipeSaves"/> runs in between, once the old services are gone: they write their data when they are
    /// disposed and would bring the wiped saves back.
    /// </summary>
    public void RestartFromBoot(Action wipeSaves)
    {
        RestartFromBootAsync(wipeSaves).Forget();
    }

    private async UniTaskVoid RestartFromBootAsync(Action wipeSaves)
    {
        // The click that asked for this is still being handled: let the frame finish first.
        await UniTask.Yield(PlayerLoopTiming.LastPostLateUpdate);

        if (ProjectContext.HasInstance)
            ProjectContext.Instance.Container.Resolve<ProjectKernel>().DestroyEverythingInOrder();

        wipeSaves();
        SceneManager.LoadScene(BootSceneName);
    }

    public enum SceneType
    {
        MenuScene,
        GameplayScene,
        AdaptivePerformanceTestScene,
    }
}
