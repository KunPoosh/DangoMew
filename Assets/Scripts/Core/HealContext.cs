/// <summary>
/// 治疗来源类型。
/// </summary>
public enum HealSource
{
    Checkpoint,
    Consumable,
    Passive,
    Skill
}

/// <summary>
/// 一次治疗所携带的全部上下文信息。
/// </summary>
public struct HealContext
{
    /// <summary>治疗量（实际恢复量会被 clamp 到 MaxHp）。</summary>
    public int amount;

    /// <summary>治疗来源。</summary>
    public HealSource source;

    /// <summary>是否回满（忽略 amount，直接恢复到最大值）。</summary>
    public bool fullHeal;
}
