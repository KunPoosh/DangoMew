using UnityEngine;

/// <summary>
/// 普通敌人的受击反应判定。
/// 负责根据 impact 判断普通硬直或重击，并通知控制器。
/// 返回 HitReaction 供调用方发布命中事件。
/// </summary>
public class EnemyStaggerReceiver : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private EnemyHealth enemyHealth;

    [Header("Threshold")]
    [SerializeField] private float heavyStaggerThreshold = 15f;

    [Header("Toughness Bonus (baseToughness 倍率)")]
    [Tooltip("普通硬直后获得的临时韧性 = baseToughness × 此倍率")]
    [SerializeField] private float staggerToughnessMultiplier = 0.5f;
    [Tooltip("重击硬直后获得的临时韧性 = baseToughness × 此倍率")]
    [SerializeField] private float heavyStaggerToughnessMultiplier = 1f;

    private IStaggerable _staggerable;

    private void Reset()
    {
        enemyHealth = GetComponent<EnemyHealth>();
    }

    private void Awake()
    {
        if (enemyHealth == null)
            enemyHealth = GetComponent<EnemyHealth>();

        _staggerable = GetComponent<IStaggerable>();
    }

    /// <summary>
    /// 根据冲击值判定硬直等级，并通知 IStaggerable。
    /// 返回本次判定的 HitReaction 结果。
    /// </summary>
    public HitReaction ProcessImpact(float impact, Vector2 hitDirection)
    {
        if (enemyHealth == null || enemyHealth.IsDead || impact <= 0f)
            return HitReaction.None;

        // 重击判定：只看 baseToughness（固定阈值），不受临时韧性/出招韧性影响
        if (impact >= enemyHealth.BaseToughness + heavyStaggerThreshold)
        {
            float bonus = enemyHealth.BaseToughness * heavyStaggerToughnessMultiplier;
            enemyHealth.SetTemporaryToughness(bonus);
            _staggerable?.OnHeavyStagger(hitDirection);
            return HitReaction.HeavyStagger;
        }

        // 普通硬直判定：看 CurrentToughness（含临时韧性 + 出招韧性）
        if (impact >= enemyHealth.CurrentToughness)
        {
            float bonus = enemyHealth.BaseToughness * staggerToughnessMultiplier;
            enemyHealth.SetTemporaryToughness(bonus);
            _staggerable?.OnStagger(hitDirection);
            return HitReaction.Stagger;
        }

        // 未突破韧性 → 消耗临时韧性（一次性护盾）
        enemyHealth.ConsumeTemporaryToughness();
        return HitReaction.None;
    }
}
