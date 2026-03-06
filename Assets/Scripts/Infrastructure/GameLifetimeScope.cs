using VContainer;
using VContainer.Unity;

public class GameLifetimeScope : LifetimeScope
{
    protected override void Configure(IContainerBuilder builder)
    {

        builder.RegisterComponentInHierarchy<PlayerHealth>();
        builder.RegisterComponentInHierarchy<PlayerController>();
        builder.RegisterComponentInHierarchy<PlayerAttack>();
        builder.RegisterComponentInHierarchy<DoubleJumpPickup>();
    }
}