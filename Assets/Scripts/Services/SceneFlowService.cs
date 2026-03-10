using UnityEngine;
using UnityEngine.SceneManagement;
using VContainer.Unity;

/// <summary>
/// 场景流转服务。
/// 把切场景逻辑集中在这里，避免 UI 或角色脚本直接到处操作 SceneManager。
/// </summary>
public class SceneFlowService
{
    // 这是表达式体写法，相当于“只有一行 return 的简写方法”。
    public Awaitable LoadMainMenuAsync() => LoadAsync("MainMenu");
    public Awaitable LoadGameAsync() => LoadAsync("Game");

    public async Awaitable ReloadCurrentAsync()
    {
        var name = SceneManager.GetActiveScene().name;
        await LoadAsync(name);
    }

    private static async Awaitable LoadAsync(string sceneName)
    {
        // 所有业务场景都挂在 BootLifetimeScope 下，
        // 这样它们就能共享 Boot 中注册的全局单例服务。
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
                Debug.LogError($"LoadSceneAsync returned null. Scene='{sceneName}'. Check Scenes In Build and scene name.");
                return;
            }

            // Awaitable.NextFrameAsync() 表示“等下一帧再继续执行”。
            // 这里持续等待，直到场景加载完成。
            while (!op.isDone)
            {
                await Awaitable.NextFrameAsync();
            }
        }
    }
}
