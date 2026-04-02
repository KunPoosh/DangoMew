using System;
using UnityEngine;

[Serializable]
public class SlimeVariantEntry
{
    [Tooltip("变体名称（仅编辑器标识用）")]
    public string label = "Green";

    [Tooltip("Sprite 染色颜色")]
    public Color color = Color.white;

    [Tooltip("跳跃强度倍率")]
    public float jumpStrength = 1f;

    [Tooltip("大小/血量/伤害修正下限")]
    public float modifierMin = 0.8f;

    [Tooltip("大小/血量/伤害修正上限")]
    public float modifierMax = 1.2f;

    [Tooltip("生成权重")]
    [Min(1)] public int weight = 10;
}

/// <summary>
/// 史莱姆变体初始化。
/// Awake 时按权重随机选择一个变体，应用染色、缩放和数值修正。
/// 挂在史莱姆预制体根节点上。
/// </summary>
public class SlimeVariant : MonoBehaviour
{
    [Header("Variants")]
    [SerializeField] private SlimeVariantEntry[] variants = new[]
    {
        new SlimeVariantEntry { label = "Green",  color = new Color(0.3f, 0.9f, 0.3f), jumpStrength = 1.0f, modifierMin = 0.7f, modifierMax = 0.9f,  weight = 30 },
        new SlimeVariantEntry { label = "Blue",   color = new Color(0.3f, 0.5f, 1.0f), jumpStrength = 1.1f, modifierMin = 0.9f, modifierMax = 1.1f,  weight = 25 },
        new SlimeVariantEntry { label = "Red",    color = new Color(1.0f, 0.3f, 0.3f), jumpStrength = 1.2f, modifierMin = 1.0f, modifierMax = 1.3f,  weight = 20 },
        new SlimeVariantEntry { label = "Purple", color = new Color(0.7f, 0.3f, 1.0f), jumpStrength = 0.9f, modifierMin = 1.3f, modifierMax = 1.7f,  weight = 10 },
    };

    [Header("Refs")]
    [Tooltip("染色根节点（会对该对象及其所有子对象中的 SpriteRenderer 统一染色）")]
    [SerializeField] private Transform tintRoot;

    [Tooltip("缩放根节点（包含 Sprite、碰撞体等所有需要等比缩放的子对象）")]
    [SerializeField] private Transform sizeRoot;

    [Tooltip("EnemyHealth（用于 ApplyModifier）")]
    [SerializeField] private EnemyHealth enemyHealth;

    [Tooltip("EnemyContactDamage（用于修正接触伤害）")]
    [SerializeField] private EnemyContactDamage contactDamage;

    [Tooltip("SlimeController（用于设置跳跃强度）")]
    [SerializeField] private SlimeController slimeController;

    [Tooltip("DeathDebrisSpawner（用于传递变体染色和碎片修正）")]
    [SerializeField] private DeathDebrisSpawner deathDebrisSpawner;

    [Header("Contact Damage")]
    [Tooltip("接触伤害基准值（变体修正会乘以此值）")]
    [SerializeField] private int baseDamage = 1;
    [Tooltip("接触冲击基准值")]
    [SerializeField] private float baseImpact = 1f;

    private void Awake()
    {
        AutoResolveRefs();
        ApplyRandomVariant();
    }

    private SpriteRenderer[] _tintRenderers;

    private void AutoResolveRefs()
    {
        if (enemyHealth == null) enemyHealth = GetComponent<EnemyHealth>();
        if (contactDamage == null) contactDamage = GetComponentInChildren<EnemyContactDamage>();
        if (slimeController == null) slimeController = GetComponent<SlimeController>();
        if (deathDebrisSpawner == null) deathDebrisSpawner = GetComponent<DeathDebrisSpawner>();

        if (tintRoot != null)
            _tintRenderers = tintRoot.GetComponentsInChildren<SpriteRenderer>(true);
    }

    private void ApplyRandomVariant()
    {
        if (variants == null || variants.Length == 0) return;

        SlimeVariantEntry entry = SelectByWeight();
        if (entry == null) return;

        float modifier = UnityEngine.Random.Range(entry.modifierMin, entry.modifierMax);
        modifier = Mathf.Max(modifier, 0.1f);

        // 染色（统一对 tintRoot 下所有 SpriteRenderer 染色）
        if (_tintRenderers != null)
        {
            foreach (var sr in _tintRenderers)
            {
                if (sr != null)
                    sr.color = entry.color;
            }
        }

        // 缩放
        if (sizeRoot != null)
            sizeRoot.localScale = Vector3.one * modifier;

        // 血量 / 韧性 / 姿态修正
        if (enemyHealth != null)
            enemyHealth.ApplyModifier(modifier);

        // 接触伤害修正
        if (contactDamage != null)
        {
            contactDamage.SetDamage(Mathf.Max(1, Mathf.RoundToInt(baseDamage * modifier)));
            contactDamage.SetImpact(baseImpact * modifier);
        }

        // 跳跃强度
        if (slimeController != null)
            slimeController.JumpStrengthMultiplier = entry.jumpStrength;

        // 碎片染色 & 修正
        if (deathDebrisSpawner != null)
        {
            deathDebrisSpawner.SetTintColor(entry.color);
        }
    }

    private SlimeVariantEntry SelectByWeight()
    {
        int totalWeight = 0;
        foreach (var v in variants)
            totalWeight += v.weight;

        if (totalWeight <= 0) return variants[0];

        int roll = UnityEngine.Random.Range(0, totalWeight);
        foreach (var v in variants)
        {
            roll -= v.weight;
            if (roll < 0) return v;
        }

        return variants[variants.Length - 1];
    }
}
