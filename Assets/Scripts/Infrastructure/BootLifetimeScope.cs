using UnityEngine;
using VContainer;
using VContainer.Unity;

/// <summary>
/// 全局 DI 容器入口。
/// 这个对象在 Boot 场景中初始化，并且常驻整个游戏生命周期。
/// </summary>
public class BootLifetimeScope : LifetimeScope
{
    // 提供一个全局访问点，方便后续切场景时把它作为父容器传递下去。
    public static BootLifetimeScope Instance { get; private set; }

    protected override void Awake()
    {
        // 单例保护：如果场景里出现多个 BootLifetimeScope，只保留第一个。
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        base.Awake();
    }

    protected override void Configure(IContainerBuilder builder)
    {
        Debug.Log("Boot DI Container Initialized");

        // Singleton 表示整个游戏过程中只创建一次。
        // 适合跨场景共享的服务。
        builder.Register<SceneFlowService>(Lifetime.Singleton);
        builder.Register<PlayerStateService>(Lifetime.Singleton);
        builder.Register<InventoryService>(Lifetime.Singleton);

        // 注册启动入口。容器准备好后会自动执行 BootEntryPoint。
        builder.RegisterEntryPoint<BootEntryPoint>();
    }
}
