using UnityEngine;

/// <summary>
/// 普通敌人的受击反应判定。
/// 负责根据 impact 判断普通硬直或重击，并通知控制器。
/// </summary>
public class EnemyStaggerReceiver : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private EnemyHealth enemyHealth;
    [SerializeField] private EnemyController enemyController;

    [Header("Threshold")]
    [SerializeField] private float heavyStaggerThreshold = 15f;

    [Header("Toughness Bonus")]
    [SerializeField] private float staggerToughnessBonus = 12f;
    [SerializeField] private float heavyStaggerToughnessBonus = 24f;

    private void Reset()
    {
        enemyHealth = GetComponent<EnemyHealth>();
        enemyController = GetComponent<EnemyController>();
    }

    private void Awake()
    {
        if (enemyHealth == null)
            enemyHealth = GetComponent<EnemyHealth>();

        if (enemyController == null)
            enemyController = GetComponent<EnemyController>();
    }

    public void ProcessImpact(float impact, Vector2 hitDirection)
    {
        if (enemyHealth == null || enemyHealth.IsDead || impact <= 0f)
            return;

        if (impact >= enemyHealth.BaseToughness + heavyStaggerThreshold)
        {
            enemyHealth.AddTemporaryToughness(heavyStaggerToughnessBonus);
            enemyController?.OnHeavyStagger(hitDirection);
            return;
        }

        if (impact >= enemyHealth.CurrentToughness)
        {
            enemyHealth.AddTemporaryToughness(staggerToughnessBonus);
            enemyController?.OnStagger(hitDirection);
        }
    }
}
