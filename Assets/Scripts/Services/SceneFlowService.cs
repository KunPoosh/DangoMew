using UnityEngine;
using UnityEngine.SceneManagement;
using VContainer.Unity;

public class SceneFlowService
{
    public Awaitable LoadMainMenuAsync() => LoadAsync("MainMenu");
    public Awaitable LoadGameAsync() => LoadAsync("Game");

    public async Awaitable ReloadCurrentAsync()
    {
        var name = SceneManager.GetActiveScene().name;
        await LoadAsync(name);
    }

    private static async Awaitable LoadAsync(string sceneName)
    {
        if (BootLifetimeScope.Instance == null)
        {
            Debug.LogError("BootLifetimeScope.Instance is null. Cannot set parent scope.");
            return;
        }

        using (LifetimeScope.EnqueueParent(BootLifetimeScope.Instance))
        {
            var op = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);

            if (op == null)
            {
                Debug.LogError($"LoadSceneAsync returned null. Scene='{sceneName}'. " +
                               $"Check Scenes In Build and scene name.");
                return;
            }

            while (!op.isDone)
                await Awaitable.NextFrameAsync();
        }
    }
}