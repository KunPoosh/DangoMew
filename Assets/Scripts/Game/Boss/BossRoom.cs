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

    [Header("Boss BGM")]
    [SerializeField] private AudioClip bossBGM;
    [SerializeField, Range(0f, 1f)] private float bossBGMVolume = 1f;

    private int _playerInsideCount;
    private GameAudioController _gameAudio;
    private bool _bossBGMActive;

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
        TryStartBossBGM();
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.TryGetComponent<PlayerController>(out _))
            return;

        _playerInsideCount = Mathf.Max(0, _playerInsideCount - 1);

        if (_playerInsideCount == 0)
        {
            if (hideUiWhenPlayerLeaves)
                HideBossUi();
            StopBossBGM();
        }
    }

    private void HandleBossSpawned(EnemyHealth _)
    {
        if (_playerInsideCount > 0)
            BindCurrentBoss();
    }

    private void HandleBossDied(EnemyHealth _)
    {
        // Boss 死亡后恢复环境 BGM
        StopBossBGM();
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

    // ── Boss BGM ──

    private void TryStartBossBGM()
    {
        if (bossBGM == null) return;
        if (_bossBGMActive) return;

        // 只有 Boss 存活时才播放 Boss BGM
        if (bossSpawnPoint == null) return;
        var bossHealth = bossSpawnPoint.CurrentBossHealth;
        if (bossHealth == null || bossHealth.IsDead) return;

        _bossBGMActive = true;
        GetGameAudioController()?.RequestBGMOverride(bossBGM, bossBGMVolume);
    }

    private void StopBossBGM()
    {
        if (!_bossBGMActive) return;

        _bossBGMActive = false;
        GetGameAudioController()?.ReleaseBGMOverride();
    }

    private GameAudioController GetGameAudioController()
    {
        if (_gameAudio == null)
            _gameAudio = FindAnyObjectByType<GameAudioController>();
        return _gameAudio;
    }
}

