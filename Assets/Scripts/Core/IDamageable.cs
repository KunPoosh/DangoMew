/// <summary>
/// 统一的受伤接口。
/// 只要一个对象可以承受伤害，就实现这个接口。
/// </summary>
public interface IDamageable
{
    /// <summary>
    /// 受到一次伤害。
    /// </summary>
    /// <param name="ctx">本次命中的完整上下文，包含伤害、方向、位置、攻击类型等。</param>
    void TakeDamage(HitContext ctx);
}
