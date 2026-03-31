using System;
using System.Collections.Generic;
using UnityEngine;

public class PlayerStateService
{
    public int MaxHp { get; } = 100;
    public int CurrentHp { get; private set; } = 100;

    public float BaseToughness { get; } = 20f;
    public float CurrentToughness { get; private set; } = 20f;

    public bool HasDoubleJump => HasAbility(PlayerAbility.DoubleJump);

    public event Action<int, int> OnHpChanged;

    private readonly Dictionary<StatType, float> _intrinsicStats = new()
    {
        { StatType.Attack, 5f },
        { StatType.PoiseDamage, 2f },
        { StatType.Impact, 1f },
        { StatType.Defense, 0f },
        { StatType.MaxHp, 0f },
        { StatType.MoveSpeed, 0f }
    };

    private readonly Dictionary<StatType, float> _equipmentBonuses = new();
    private readonly HashSet<PlayerAbility> _equipmentAbilities = new();
    private readonly List<ActiveBuff> _activeBuffs = new();

    public float GetEffectiveStat(StatType stat)
    {
        float intrinsic = _intrinsicStats.GetValueOrDefault(stat);
        float equip = _equipmentBonuses.GetValueOrDefault(stat);
        float buff = GetActiveBuffBonus(stat);
        return intrinsic + equip + buff;
    }

    public void RecalculateEquipment(List<StatModifier> modifiers, HashSet<PlayerAbility> abilities)
    {
        _equipmentBonuses.Clear();
        _equipmentAbilities.Clear();

        if (modifiers != null)
        {
            foreach (var mod in modifiers)
            {
                if (!_equipmentBonuses.ContainsKey(mod.stat))
                    _equipmentBonuses[mod.stat] = 0f;

                _equipmentBonuses[mod.stat] += mod.value;
            }
        }

        if (abilities != null)
        {
            foreach (var ability in abilities)
                _equipmentAbilities.Add(ability);
        }

        SetHp(CurrentHp);
    }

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

    public void SetHp(int value)
    {
        int effectiveMaxHp = GetEffectiveMaxHp();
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

    public void SetToughness(float value)
    {
        CurrentToughness = Mathf.Max(0f, value);
    }

    public void ChangeToughness(float delta)
    {
        SetToughness(CurrentToughness + delta);
    }

    public bool HasAbility(PlayerAbility ability)
    {
        return _equipmentAbilities.Contains(ability);
    }

    public PlayerSaveData ExportSaveData()
    {
        return new PlayerSaveData
        {
            currentHp = CurrentHp,
            snapshotEffectiveMaxHp = GetEffectiveMaxHp(),
            currentToughness = CurrentToughness
        };
    }

    public void ImportSaveData(PlayerSaveData data)
    {
        if (data == null) return;

        CurrentHp = data.currentHp;
        CurrentToughness = data.currentToughness;

        // Equipment stats/abilities are rebuilt by InventoryService.ImportSaveData.
        _activeBuffs.Clear();

        SetHp(CurrentHp);
        SetToughness(CurrentToughness);
    }

    public void ResetForNewGame()
    {
        CurrentHp = MaxHp;
        CurrentToughness = BaseToughness;

        _equipmentBonuses.Clear();
        _equipmentAbilities.Clear();
        _activeBuffs.Clear();

        SetHp(CurrentHp);
    }
}

public class ActiveBuff
{
    public StatType Stat;
    public float Value;
    public float ExpireTime;
}
