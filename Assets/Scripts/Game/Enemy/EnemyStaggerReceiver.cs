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

    [Header("Toughness Bonus")]
    [SerializeField] private float staggerToughnessBonus = 12f;
    [SerializeField] private float heavyStaggerToughnessBonus = 24f;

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

        if (impact >= enemyHealth.BaseToughness + heavyStaggerThreshold)
        {
            enemyHealth.AddTemporaryToughness(heavyStaggerToughnessBonus);
            _staggerable?.OnHeavyStagger(hitDirection);
            return HitReaction.HeavyStagger;
        }

        if (impact >= enemyHealth.CurrentToughness)
        {
            enemyHealth.AddTemporaryToughness(staggerToughnessBonus);
            _staggerable?.OnStagger(hitDirection);
            return HitReaction.Stagger;
        }

        return HitReaction.None;
    }
}
