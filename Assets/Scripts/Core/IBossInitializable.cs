using System;
using UnityEngine;

/// <summary>
/// Boss 控制器的通用初始化接口。
/// BossSpawnPoint 通过此接口注入玩家引用、读取 Boss 身份、监听仇恨状态变化，
/// 所有 Boss 类型的 Controller 均应实现。
/// </summary>
public interface IBossInitializable
{
    /// <summary>全局唯一 Boss ID，用于击破记录的 key。</summary>
    string BossId { get; }

    void SetPlayer(Transform target);

    /// <summary>Boss 进入仇恨状态时触发。</summary>
    event Action OnAggroActivated;

    /// <summary>Boss 脱离仇恨状态时触发（预留）。</summary>
    event Action OnAggroLost;
}
