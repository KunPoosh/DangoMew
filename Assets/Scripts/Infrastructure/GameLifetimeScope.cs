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
        // RegisterComponentInHierarchy 会在当前场景层级中查找现有组件并注册。
        // 适合已经挂在场景对象上的 MonoBehaviour。
        builder.RegisterComponentInHierarchy<PlayerHealth>();
        builder.RegisterComponentInHierarchy<PlayerController>();
        builder.RegisterComponentInHierarchy<PlayerAttack>();
        builder.RegisterComponentInHierarchy<DoubleJumpPickup>();

        builder.RegisterComponentInHierarchy<BossUIController>();
        builder.RegisterComponentInHierarchy<VictoryUIController>();
        builder.RegisterComponentInHierarchy<GameUIBootstrap>();
        builder.RegisterComponentInHierarchy<InventoryPanelUI>();
        builder.RegisterComponentInHierarchy<WorldItemSpawner>();
        builder.RegisterComponentInHierarchy<PlayerPickup>();
        builder.RegisterComponentInHierarchy<PlayerHUDController>();
        builder.RegisterComponentInHierarchy<RoomManager>();
    }
}
