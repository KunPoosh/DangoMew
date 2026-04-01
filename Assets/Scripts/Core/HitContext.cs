using UnityEngine;

/// <summary>
/// 攻击类型：决定命中特效的动画种类。
/// </summary>
public enum HitType
{
    Slash,
    Thrust,
    Blunt
}

/// <summary>
/// 命中反应等级：决定命中特效的缩放大小。
/// </summary>
public enum HitReaction
{
    /// <summary>普通命中，未触发任何硬直。</summary>
    None,
    /// <summary>轻硬直 / 普通击退。</summary>
    Stagger,
    /// <summary>重击硬直。</summary>
    HeavyStagger,
    /// <summary>破防眩晕。</summary>
    PoiseBreak
}

/// <summary>
/// 一次命中所携带的全部上下文信息。
/// 由攻击方构建基础字段，受击方补充 reaction 后发布事件。
/// </summary>
public struct HitContext
{
    /// <summary>生命伤害值。</summary>
    public int damage;

    /// <summary>对韧性条造成的削减值。</summary>
    public float poiseDamage;

    /// <summary>本次攻击附带的冲击强度。</summary>
    public float impact;

    /// <summary>受击方向（通常从攻击者指向受击者的水平方向）。</summary>
    public Vector2 hitDirection;

    /// <summary>命中世界坐标（攻击矩形与受击碰撞体交集中心 + 随机偏移）。</summary>
    public Vector2 hitPosition;

    /// <summary>攻击类型（斩击 / 刺击 / 钝击），决定特效种类。</summary>
    public HitType hitType;

    /// <summary>
    /// 命中反应等级，由受击方（EnemyHealth）在判定完成后填写。
    /// 攻击方构建时可留默认值 None。
    /// </summary>
    public HitReaction reaction;
}
