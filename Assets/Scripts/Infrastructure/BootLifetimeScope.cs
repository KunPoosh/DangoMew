using UnityEngine;
using VContainer;
using VContainer.Unity;

/// <summary>
/// 全局 DI 容器入口。
/// 这个对象在 Boot 场景中初始化，并且常驻整个游戏生命周期。
/// </summary>
public class BootLifetimeScope : LifetimeScope
{
    [SerializeField] private ItemDatabase itemDatabase;
    [SerializeField] private MusicLibrary musicLibrary;
    [SerializeField] private SFXLibrary sfxLibrary;
    [SerializeField] private CVLibrary cvLibrary;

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
        builder.Register<ProgressService>(Lifetime.Singleton);
        builder.Register<BossProgressService>(Lifetime.Singleton);
        builder.Register<ChestProgressService>(Lifetime.Singleton);
        builder.Register<SaveService>(Lifetime.Singleton);

        if (itemDatabase != null)
            builder.RegisterInstance(itemDatabase);

        if (musicLibrary != null)
            builder.RegisterInstance(musicLibrary);
        if (sfxLibrary != null)
            builder.RegisterInstance(sfxLibrary);
        if (cvLibrary != null)
            builder.RegisterInstance(cvLibrary);

        builder.Register<AudioService>(Lifetime.Singleton);
        builder.Register<DeathSequenceService>(Lifetime.Singleton);

        builder.RegisterEntryPoint<BootEntryPoint>();
    }
}
