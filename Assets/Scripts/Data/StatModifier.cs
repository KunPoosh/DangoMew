using System;

public enum StatType
{
    Attack,
    PoiseDamage,
    Impact,
    Defense,
    MaxHp,
    MoveSpeed
}

[Serializable]
public class StatModifier
{
    public StatType stat;
    public float value;
}
