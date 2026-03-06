using System.Threading;
using UnityEngine;
using VContainer.Unity;

public class BootEntryPoint : IAsyncStartable
{
    private readonly SceneFlowService _sceneFlow;

    public BootEntryPoint(SceneFlowService sceneFlow)
    {
        _sceneFlow = sceneFlow;
    }

    public async Awaitable StartAsync(CancellationToken cancellation)
    {
        // 以后你想加“加载配置/初始化存档/预热资源”都放这里
        await _sceneFlow.LoadMainMenuAsync();
    }
}