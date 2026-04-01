using System;

/// <summary>
/// 全局命中事件总线（静态）。
/// 受击方判定完最终反应后发布，场景中的 HitVFXService 监听并生成特效。
/// </summary>
public static class HitEventBus
{
    /// <summary>
    /// 当一次有效命中完成判定后触发。
    /// 参数为包含完整上下文的 HitContext（含 reaction）。
    /// </summary>
    public static event Action<HitContext> OnHitResolved;

    public static void Publish(HitContext ctx)
    {
        OnHitResolved?.Invoke(ctx);
    }
}
