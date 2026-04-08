using System;

public enum StatType
{
    Attack,
    PoiseDamage,
    Impact,
    Defense,
    MaxHp,
    MoveSpeed,
    HpRegen,
    Toughness
}

[Serializable]
public class StatModifier
{
    public StatType stat;
    public float value;
}
