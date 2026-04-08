using UnityEngine;
using VContainer;
using VContainer.Unity;

/// <summary>
/// Game 场景的局部 DI 容器。
/// 用于注册只在游戏场景中存在的组件。
/// </summary>
public class GameLifetimeScope : LifetimeScope
{
    protected override void Configure(IContainerBuilder builder)
    {
#if UNITY_EDITOR
        if (BootLifetimeScope.Instance == null)
        {
            Debug.Log("[GameLifetimeScope] Boot 未启动，补注册全局服务（仅编辑器测试）");
            builder.Register<SceneFlowService>(Lifetime.Scoped);
            builder.Register<PlayerStateService>(Lifetime.Scoped);
            builder.Register<InventoryService>(Lifetime.Scoped);
            builder.Register<ProgressService>(Lifetime.Scoped);
            builder.Register<BossProgressService>(Lifetime.Scoped);
            builder.Register<ChestProgressService>(Lifetime.Scoped);
            builder.Register<SaveService>(Lifetime.Scoped);
            builder.Register<AudioService>(Lifetime.Scoped);
            builder.Register<DeathSequenceService>(Lifetime.Scoped);
        }
#endif
        builder.Register<RoomService>(Lifetime.Scoped);

        builder.RegisterComponentInHierarchy<PlayerHealth>();
        builder.RegisterComponentInHierarchy<PlayerController>();
        builder.RegisterComponentInHierarchy<PlayerAttack>();
        builder.RegisterComponentInHierarchy<PlayerAudioController>();

        builder.RegisterComponentInHierarchy<BossUIController>();
        builder.RegisterComponentInHierarchy<GameUIBootstrap>();
        builder.RegisterComponentInHierarchy<InventoryPanelUI>();
        builder.RegisterComponentInHierarchy<WorldItemSpawner>();
        builder.RegisterComponentInHierarchy<PlayerPickup>();
        builder.RegisterComponentInHierarchy<PlayerHUDController>();
        builder.RegisterComponentInHierarchy<RoomManager>();
        builder.RegisterComponentInHierarchy<GameAudioController>();
        builder.RegisterComponentInHierarchy<DeathCameraEffect>();
        builder.RegisterComponentInHierarchy<DeathScreenUI>();
        builder.RegisterComponentInHierarchy<SettingsPanelUI>();
        builder.RegisterComponentInHierarchy<NewGameItemsGiver>();
    }
}
