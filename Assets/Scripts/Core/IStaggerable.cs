using UnityEngine;

/// <summary>
/// 硬直/受击反应接口。
/// 所有敌人和 Boss 的 Controller 都应实现此接口，
/// 以便 Health 和 StaggerReceiver 组件可以与任意 Controller 类型交互。
/// </summary>
public interface IStaggerable
{
    void OnStagger(Vector2 hitDirection);
    void OnHeavyStagger(Vector2 hitDirection);
    void OnPoiseBreak(Vector2 hitDirection);
    bool IsInPoiseBreak();
    bool ConsumePoiseBreakEnded();
}
