using VContainer;
using VContainer.Unity;

/// <summary>
/// 主菜单场景的局部 DI 容器。
/// 目前只负责注册主菜单 UI。
/// </summary>
public class MainMenuLifetimeScope : LifetimeScope
{
    protected override void Configure(IContainerBuilder builder)
    {
        builder.RegisterComponentInHierarchy<MainMenuUI>();
        builder.RegisterComponentInHierarchy<MainMenuAudioController>();
        builder.RegisterComponentInHierarchy<SettingsPanelUI>();
    }
}
