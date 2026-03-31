using UnityEngine;

/// <summary>
/// Boss 房间触发器。
/// 玩家进入房间时绑定 Boss UI，离开时按配置隐藏 UI。
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class BossRoom : MonoBehaviour
{
    [SerializeField] private BossSpawnPoint bossSpawnPoint;
    [SerializeField] private BossUIController bossUIController;
    [SerializeField] private bool hideUiWhenPlayerLeaves = true;

    private int _playerInsideCount;

    private void Reset()
    {
        var col = GetComponent<Collider2D>();
        if (col != null)
            col.isTrigger = true;
    }

    private void OnEnable()
    {
        if (bossSpawnPoint != null)
        {
            bossSpawnPoint.OnBossSpawned += HandleBossSpawned;
            bossSpawnPoint.OnBossDied += HandleBossDied;
            bossSpawnPoint.OnBossCleared += HandleBossCleared;
        }
    }

    private void OnDisable()
    {
        if (bossSpawnPoint != null)
        {
            bossSpawnPoint.OnBossSpawned -= HandleBossSpawned;
            bossSpawnPoint.OnBossDied -= HandleBossDied;
            bossSpawnPoint.OnBossCleared -= HandleBossCleared;
        }

        _playerInsideCount = 0;
        HideBossUi();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.TryGetComponent<PlayerController>(out _))
            return;

        _playerInsideCount++;
        BindCurrentBoss();
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.TryGetComponent<PlayerController>(out _))
            return;

        _playerInsideCount = Mathf.Max(0, _playerInsideCount - 1);

        if (_playerInsideCount == 0 && hideUiWhenPlayerLeaves)
            HideBossUi();
    }

    private void HandleBossSpawned(EnemyHealth _)
    {
        if (_playerInsideCount > 0)
            BindCurrentBoss();
    }

    private void HandleBossDied(EnemyHealth _)
    {
        // BossUIController 本身会在 OnDead 时隐藏，这里预留后续扩展（播结算、解锁门等）。
    }

    private void HandleBossCleared()
    {
        if (_playerInsideCount > 0)
            BindCurrentBoss();
    }

    private void BindCurrentBoss()
    {
        if (bossUIController == null)
            return;

        if (bossSpawnPoint == null)
        {
            bossUIController.BindBoss(null);
            return;
        }

        bossSpawnPoint.SpawnIfNeeded();
        bossUIController.BindBoss(bossSpawnPoint.CurrentBossHealth);
    }

    private void HideBossUi()
    {
        if (bossUIController != null)
            bossUIController.BindBoss(null);
    }
}

