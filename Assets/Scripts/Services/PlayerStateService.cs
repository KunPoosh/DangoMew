using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 玩家跨场景状态服务。
/// 管理 HP、坚韧值、能力解锁，以及由固有属性 + 装备 + BUFF 合成的有效属性。
/// </summary>
public class PlayerStateService
{
    public int MaxHp { get; private set; } = 100;
    public int CurrentHp { get; private set; } = 100;

    public float BaseToughness { get; private set; } = 20f;
    public float CurrentToughness { get; private set; } = 20f;

    public bool HasDoubleJump { get; private set; }

    public event Action<int, int> OnHpChanged;

    // ── Intrinsic stats (character's own base) ──

    private readonly Dictionary<StatType, float> _intrinsicStats = new()
    {
        { StatType.Attack, 5f },
        { StatType.PoiseDamage, 2f },
        { StatType.Impact, 1f },
        { StatType.Defense, 0f },
        { StatType.MaxHp, 0f },
        { StatType.MoveSpeed, 0f }
    };

    // ── Equipment bonus cache ──

    private readonly Dictionary<StatType, float> _equipmentBonuses = new();

    // ── Active buffs ──

    private readonly List<ActiveBuff> _activeBuffs = new();

    /// <summary>
    /// 获取某项属性的最终有效值 = 固有 + 装备 + BUFF。
    /// </summary>
    public float GetEffectiveStat(StatType stat)
    {
        float intrinsic = _intrinsicStats.GetValueOrDefault(stat);
        float equip = _equipmentBonuses.GetValueOrDefault(stat);
        float buff = GetActiveBuffBonus(stat);
        return intrinsic + equip + buff;
    }

    /// <summary>
    /// 装备变化时由 InventoryService 调用，重新计算装备加成缓存。
    /// </summary>
    public void RecalculateEquipment(List<StatModifier> modifiers)
    {
        _equipmentBonuses.Clear();

        if (modifiers == null) return;

        foreach (var mod in modifiers)
        {
            if (!_equipmentBonuses.ContainsKey(mod.stat))
                _equipmentBonuses[mod.stat] = 0f;

            _equipmentBonuses[mod.stat] += mod.value;
        }
    }

    // ── Buff system ──

    public void AddBuff(StatType stat, float value, float duration)
    {
        _activeBuffs.Add(new ActiveBuff
        {
            Stat = stat,
            Value = value,
            ExpireTime = Time.time + duration
        });
    }

    private float GetActiveBuffBonus(StatType stat)
    {
        _activeBuffs.RemoveAll(b => Time.time >= b.ExpireTime);

        float total = 0f;
        foreach (var buff in _activeBuffs)
            if (buff.Stat == stat)
                total += buff.Value;

        return total;
    }

    // ── HP ──

    public void SetHp(int value)
    {
        int effectiveMaxHp = MaxHp + Mathf.RoundToInt(GetEffectiveStat(StatType.MaxHp));
        CurrentHp = Mathf.Clamp(value, 0, effectiveMaxHp);
        OnHpChanged?.Invoke(CurrentHp, effectiveMaxHp);
    }

    public void ChangeHp(int delta)
    {
        SetHp(CurrentHp + delta);
    }

    public int GetEffectiveMaxHp()
    {
        return MaxHp + Mathf.RoundToInt(GetEffectiveStat(StatType.MaxHp));
    }

    // ── Toughness ──

    public void SetToughness(float value)
    {
        CurrentToughness = Mathf.Max(0f, value);
    }

    public void ChangeToughness(float delta)
    {
        SetToughness(CurrentToughness + delta);
    }

    // ── Abilities ──

    public void UnlockDoubleJump()
    {
        HasDoubleJump = true;
    }

    // ── Reset ──

    public void ResetForNewGame()
    {
        MaxHp = 100;
        CurrentHp = 100;
        BaseToughness = 20f;
        CurrentToughness = 20f;
        HasDoubleJump = false;

        _equipmentBonuses.Clear();
        _activeBuffs.Clear();

        OnHpChanged?.Invoke(CurrentHp, MaxHp);
    }
}

public class ActiveBuff
{
    public StatType Stat;
    public float Value;
    public float ExpireTime;
}
