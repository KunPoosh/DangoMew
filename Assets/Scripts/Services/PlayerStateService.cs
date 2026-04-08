using System;
using System.Collections.Generic;
using UnityEngine;

public class PlayerStateService
{
    public int CurrentHp { get; private set; }
    public float CurrentToughness { get; private set; }

    // ── 生命再生 ──

    /// <summary>受伤后再生冷却（秒）。</summary>
    private const float RegenCooldownDuration = 3f;

    private float _regenAccumulator;
    private float _regenCooldownTimer;

    public bool HasDoubleJump => HasAbility(PlayerAbility.DoubleJump);

    public event Action<int, int> OnHpChanged;

    /// <summary>
    /// 属性白值：硬编码常量，永不修改、永不存档。
    /// 有效值 = 白值 + 装备修正 + Buff修正。
    /// </summary>
    private readonly Dictionary<StatType, float> _intrinsicStats = new()
    {
        { StatType.Attack, 5f },
        { StatType.PoiseDamage, 2f },
        { StatType.Impact, 1f },
        { StatType.Defense, 0f },
        { StatType.MaxHp, 100f },
        { StatType.MoveSpeed, 0f },
        { StatType.HpRegen, 0.5f },
        { StatType.Toughness, 20f }
    };

    private readonly Dictionary<StatType, float> _equipmentBonuses = new();
    private readonly HashSet<PlayerAbility> _equipmentAbilities = new();
    private readonly List<ActiveBuff> _activeBuffs = new();

    public PlayerStateService()
    {
        // 初始化为白值满状态
        CurrentHp = GetEffectiveMaxHp();
        CurrentToughness = GetEffectiveToughness();
    }

    public float GetEffectiveStat(StatType stat)
    {
        float intrinsic = _intrinsicStats.GetValueOrDefault(stat);
        float equip = _equipmentBonuses.GetValueOrDefault(stat);
        float buff = GetActiveBuffBonus(stat);
        return intrinsic + equip + buff;
    }

    public int GetEffectiveMaxHp()
    {
        return Mathf.RoundToInt(GetEffectiveStat(StatType.MaxHp));
    }

    public float GetEffectiveToughness()
    {
        return GetEffectiveStat(StatType.Toughness);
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

    // ── HP ──

    public void SetHp(int value)
    {
        int effectiveMaxHp = GetEffectiveMaxHp();
        CurrentHp = Mathf.Clamp(value, 0, effectiveMaxHp);
        OnHpChanged?.Invoke(CurrentHp, effectiveMaxHp);
    }

    public void ChangeHp(int delta)
    {
        // 受伤时重置再生冷却
        if (delta < 0)
        {
            _regenCooldownTimer = RegenCooldownDuration;
            _regenAccumulator = 0f;
        }

        SetHp(CurrentHp + delta);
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

    // ── 生命再生 ──

    /// <summary>
    /// 每帧由 PlayerHealth 驱动。根据有效 HpRegen 逐帧累积，
    /// 满 1 点时实际恢复整数 HP。受伤后有冷却期。
    /// </summary>
    public void TickRegen(float deltaTime)
    {
        // 已满血或已死亡，不处理
        if (CurrentHp <= 0 || CurrentHp >= GetEffectiveMaxHp())
        {
            _regenAccumulator = 0f;
            return;
        }

        // 冷却中
        if (_regenCooldownTimer > 0f)
        {
            _regenCooldownTimer -= deltaTime;
            return;
        }

        float effectiveRegen = GetEffectiveStat(StatType.HpRegen);
        if (effectiveRegen <= 0f) return;

        _regenAccumulator += effectiveRegen * deltaTime;

        // 累积满整数部分时恢复
        if (_regenAccumulator >= 1f)
        {
            int healAmount = Mathf.FloorToInt(_regenAccumulator);
            _regenAccumulator -= healAmount;
            SetHp(CurrentHp + healAmount);
        }
    }

    // ── Ability ──

    public bool HasAbility(PlayerAbility ability)
    {
        return _equipmentAbilities.Contains(ability);
    }

    // ── 存档 / 读档 ──

    public PlayerSaveData ExportSaveData()
    {
        return new PlayerSaveData
        {
            snapshotEffectiveMaxHp = GetEffectiveMaxHp()
        };
    }

    /// <summary>
    /// 读档时调用。装备已由 InventoryService 先行加载并触发 RecalculateEquipment，
    /// 此处直接将 HP 和韧性重置为有效最大值（读档 = 满血满韧性）。
    /// </summary>
    public void ImportSaveData(PlayerSaveData data)
    {
        _activeBuffs.Clear();
        _regenAccumulator = 0f;
        _regenCooldownTimer = 0f;

        SetHp(GetEffectiveMaxHp());
        SetToughness(GetEffectiveToughness());
    }

    /// <summary>
    /// 新游戏时调用。清空装备/Buff/能力，HP 和韧性回归白值满状态。
    /// </summary>
    public void ResetForNewGame()
    {
        _equipmentBonuses.Clear();
        _equipmentAbilities.Clear();
        _activeBuffs.Clear();
        _regenAccumulator = 0f;
        _regenCooldownTimer = 0f;

        CurrentHp = GetEffectiveMaxHp();
        CurrentToughness = GetEffectiveToughness();

        SetHp(CurrentHp);
    }
}

public class ActiveBuff
{
    public StatType Stat;
    public float Value;
    public float ExpireTime;
}
