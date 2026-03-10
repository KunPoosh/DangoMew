using System.Threading;
using UnityEngine;
using VContainer.Unity;

/// <summary>
/// 项目启动入口。
/// Boot 场景完成初始化后，VContainer 会调用这个入口类。
/// 这里适合放“游戏启动后只做一次”的流程。
/// </summary>
public class BootEntryPoint : IAsyncStartable
{
    private readonly SceneFlowService _sceneFlow;

    // 普通 C# 类可以通过构造函数注入依赖。
    public BootEntryPoint(SceneFlowService sceneFlow)
    {
        _sceneFlow = sceneFlow;
    }

    /// <summary>
    /// IAsyncStartable 的异步启动方法。
    /// 返回 Awaitable，表示这里可以等待异步流程，例如切场景。
    /// </summary>
    public async Awaitable StartAsync(CancellationToken cancellation)
    {
        // 后续如果要加入“读取配置、初始化存档、预热资源”等逻辑，
        // 很适合先放在这里，再切到主菜单。
        await _sceneFlow.LoadMainMenuAsync();
    }
}
