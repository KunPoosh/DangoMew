using UnityEngine;
using VContainer;
using VContainer.Unity;

public class BootLifetimeScope : LifetimeScope
{
    public static BootLifetimeScope Instance { get; private set; }

    protected override void Awake()
    {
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

        builder.Register<SceneFlowService>(Lifetime.Singleton);
        builder.Register<PlayerStateService>(Lifetime.Singleton);
        builder.RegisterEntryPoint<BootEntryPoint>();
    }
}