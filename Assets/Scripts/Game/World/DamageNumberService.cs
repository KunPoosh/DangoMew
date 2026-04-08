using UnityEngine;

/// <summary>
/// 场景级伤害数字管理器。
/// 监听命中事件和玩家受伤/治疗事件，在对应位置生成伤害数字。
/// </summary>
public class DamageNumberService : MonoBehaviour
{
    [Header("Prefab")]
    [Tooltip("伤害数字预制体（需挂载 DamageNumber + TextMeshPro 组件）")]
    [SerializeField] private GameObject damageNumberPrefab;

    private void OnEnable()
    {
        HitEventBus.OnHitResolved += OnEnemyHit;
        PlayerDamageEventBus.OnPlayerDamaged += OnPlayerDamaged;
        PlayerDamageEventBus.OnPlayerHealed += OnPlayerHealed;
    }

    private void OnDisable()
    {
        HitEventBus.OnHitResolved -= OnEnemyHit;
        PlayerDamageEventBus.OnPlayerDamaged -= OnPlayerDamaged;
        PlayerDamageEventBus.OnPlayerHealed -= OnPlayerHealed;
    }

    /// <summary>玩家对敌人造成伤害。</summary>
    private void OnEnemyHit(HitContext ctx)
    {
        if (ctx.damage <= 0) return;
        Spawn(ctx.damage, ctx.hitPosition, DamageNumberType.EnemyDamage);
    }

    /// <summary>敌人对玩家造成伤害。</summary>
    private void OnPlayerDamaged(PlayerDamagedArgs args)
    {
        if (args.finalDamage <= 0) return;
        Spawn(args.finalDamage, args.position, DamageNumberType.PlayerDamage);
    }

    /// <summary>玩家受到治疗（过滤掉自动再生）。</summary>
    private void OnPlayerHealed(PlayerHealedArgs args)
    {
        if (args.amount <= 0) return;
        // 自动再生不显示数字
        if (args.source == HealSource.Passive) return;
        Spawn(args.amount, args.position, DamageNumberType.Heal);
    }

    private void Spawn(int value, Vector2 position, DamageNumberType type)
    {
        if (damageNumberPrefab == null) return;

        var instance = Instantiate(damageNumberPrefab, position, Quaternion.identity);
        var dn = instance.GetComponent<DamageNumber>();
        if (dn != null)
        {
            dn.Init(value, type);
        }
    }
}
