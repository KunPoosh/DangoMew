using System;
using UnityEngine;

/// <summary>
/// 玩家受伤/治疗事件总线（静态）。
/// PlayerHealth 判定完成后发布，DamageNumberService 等系统监听。
/// </summary>
public static class PlayerDamageEventBus
{
    /// <summary>玩家受到伤害时触发。</summary>
    public static event Action<PlayerDamagedArgs> OnPlayerDamaged;

    /// <summary>玩家受到治疗时触发（不含自动再生）。</summary>
    public static event Action<PlayerHealedArgs> OnPlayerHealed;

    public static void PublishDamage(PlayerDamagedArgs args)
    {
        OnPlayerDamaged?.Invoke(args);
    }

    public static void PublishHeal(PlayerHealedArgs args)
    {
        OnPlayerHealed?.Invoke(args);
    }
}

public struct PlayerDamagedArgs
{
    public int finalDamage;
    public Vector2 position;
}

public struct PlayerHealedArgs
{
    public int amount;
    public Vector2 position;
    public HealSource source;
}
