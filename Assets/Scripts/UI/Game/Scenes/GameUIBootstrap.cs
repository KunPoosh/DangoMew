using UnityEngine;

/// <summary>
/// Game 场景 UI 的装配入口。
/// 负责把 Boss、Boss 血条 UI、胜利 UI 这些独立对象连起来。
/// </summary>
public class GameUIBootstrap : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private BossHealth bossHealth;
    [SerializeField] private BossUIController bossUIController;
    [SerializeField] private VictoryUIController victoryUIController;

    private void Start()
    {
        // 如果 Inspector 没拖引用，就在场景里兜底查找一次。
        // 这属于场景装配代码，可以接受。
        if (bossHealth == null)
            bossHealth = FindFirstObjectByType<BossHealth>();

        if (bossUIController != null)
        {
            bossUIController.BindBoss(bossHealth);
        }

        if (bossHealth != null && victoryUIController != null)
        {
            bossHealth.OnDead += HandleBossDead;
        }
    }

    private void OnDestroy()
    {
        if (bossHealth != null)
        {
            bossHealth.OnDead -= HandleBossDead;
        }
    }

    private void HandleBossDead()
    {
        if (victoryUIController != null)
        {
            victoryUIController.Show();
        }
    }
}
