using UnityEngine;

/// <summary>
/// 安全区反应接口。
/// 实现此接口的敌人会在进入安全区时被通知，并自行决定撤退行为。
/// </summary>
public interface ISafeZoneReactive
{
    /// <summary>当前是否处于安全区内。由 SafeZone 设置。</summary>
    bool IsInSafeZone { get; set; }

    /// <summary>出生点位置，用于安全区内撤退方向计算。</summary>
    Vector2 SpawnOrigin { get; }
}
