using UnityEngine;

/// <summary>
/// Boss 的受击反应判定。
/// 负责根据 impact 判断普通硬直或重击，并通知 BossController。
/// </summary>
public class BossStaggerReceiver : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private BossHealth bossHealth;

    [Header("Threshold")]
    [SerializeField] private float heavyStaggerThreshold = 20f;

    [Header("Toughness Bonus")]
    [SerializeField] private float staggerToughnessBonus = 15f;
    [SerializeField] private float heavyStaggerToughnessBonus = 30f;

    private IStaggerable _staggerable;

    private void Reset()
    {
        bossHealth = GetComponent<BossHealth>();
    }

    private void Awake()
    {
        if (bossHealth == null)
            bossHealth = GetComponent<BossHealth>();

        _staggerable = GetComponent<IStaggerable>();
    }

    public void ProcessImpact(float impact, Vector2 hitDirection)
    {
        if (bossHealth == null || bossHealth.IsDead || impact <= 0f)
            return;

        if (impact >= bossHealth.BaseToughness + heavyStaggerThreshold)
        {
            bossHealth.AddTemporaryToughness(heavyStaggerToughnessBonus);
            _staggerable?.OnHeavyStagger(hitDirection);
            return;
        }

        if (impact >= bossHealth.CurrentToughness)
        {
            bossHealth.AddTemporaryToughness(staggerToughnessBonus);
            _staggerable?.OnStagger(hitDirection);
        }
    }
}
