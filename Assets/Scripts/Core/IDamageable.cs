using UnityEngine;

/// <summary>
/// 统一的受伤接口。
/// 只要一个对象可以承受伤害，就实现这个接口。
/// </summary>
public interface IDamageable
{
    /// <summary>
    /// 受到一次伤害。
    /// </summary>
    /// <param name="amount">生命伤害值。</param>
    /// <param name="poiseDamage">对韧性条造成的削减值。</param>
    /// <param name="impact">本次攻击附带的冲击强度。</param>
    /// <param name="hitDirection">受击方向，通常用于击退或冲击判定。</param>
    void TakeDamage(int amount, float poiseDamage, float impact, Vector2 hitDirection);
}
