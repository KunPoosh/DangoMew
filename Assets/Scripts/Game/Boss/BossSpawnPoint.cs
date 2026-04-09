using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Boss 生成点。
/// 负责：
/// - 根据击破记录决定是否自动生成 Boss
/// - 管理 Boss 生命周期（生成 / 销毁）
/// - 监听仇恨事件驱动血条 UI 和 Boss BGM
/// - Boss 死亡时记录击破
///
/// bossId 由 Boss 预制体上的 IBossInitializable.BossId 提供，
/// BossSpawnPoint 从预制体读取用于击破检查，不重复配置。
///
/// 使用方式：作为房间子物体放置，房间激活 → OnEnable 自动检查。
/// </summary>
public class BossSpawnPoint : MonoBehaviour
{
    [Header("Boss Config")]
    [SerializeField] private GameObject bossPrefab;
    [SerializeField] private Transform spawnAnchor;

    [Header("UI")]
    [Tooltip("Boss 血条 UI（场景中的 BossUIController）")]
    [SerializeField] private BossUIController bossUIController;

    [Header("Boss BGM")]
    [SerializeField] private AudioClip bossBGM;
    [SerializeField, Range(0f, 1f)] private float bossBGMVolume = 1f;

    [Header("Camera")]
    [Tooltip("Boss 战摄像头拉远组件（场景中 _Cameras 上的 BossCameraZoom）")]
    [SerializeField] private BossCameraZoom bossCameraZoom;

    // ── Runtime ──
    private string _bossId;
    private GameObject _bossInstance;
    private EnemyHealth _bossHealth;
    private IBossInitializable _bossInit;
    private GameAudioController _gameAudio;
    private bool _bossBGMActive;
    private Coroutine _spawnCheckRoutine;

    public GameObject CurrentBossInstance => _bossInstance;
    public EnemyHealth CurrentBossHealth => _bossHealth;

    /// <summary>Boss 生成后触发（传递 EnemyHealth 供外部监听）。</summary>
    public event Action<EnemyHealth> OnBossSpawned;

    /// <summary>Boss 死亡后触发。</summary>
    public event Action<EnemyHealth> OnBossDied;

    /// <summary>Boss 实例被清除后触发。</summary>
    public event Action OnBossCleared;

    // ───────── Lifecycle ─────────

    private void Awake()
    {
        // 从预制体资产读取 bossId（不需要实例化）
        CacheBossId();
    }

    private void OnEnable()
    {
        // 延迟一帧检查击破状态，确保 RoomManager.Start → ConsumePendingLoad → ApplyToServices 已执行
        _spawnCheckRoutine = StartCoroutine(CheckSpawnDeferred());
    }

    private void OnDisable()
    {
        if (_spawnCheckRoutine != null)
        {
            StopCoroutine(_spawnCheckRoutine);
            _spawnCheckRoutine = null;
        }

        // 离开房间 → 清理 Boss
        StopBossBGM();
        ClearBossInstance(destroyInstance: true);

        // 立即重置摄像头（离开房间不需要过渡）
        if (bossCameraZoom != null)
            bossCameraZoom.ResetImmediate();
    }

    private IEnumerator CheckSpawnDeferred()
    {
        // 等一帧，让 RoomManager.Start → ConsumePendingLoad → ApplyToServices 先执行
        yield return null;
        _spawnCheckRoutine = null;

        // 未击破 → 自动生成
        if (!HasBeenDefeated())
            SpawnBoss();
    }

    private void LateUpdate()
    {
        // 外部销毁导致的引用清理
        if (_bossInstance == null && _bossHealth != null)
        {
            UnsubscribeAll();
            _bossHealth = null;
            _bossInit = null;
            StopBossBGM();
            OnBossCleared?.Invoke();
        }
    }

    // ───────── Public API ─────────

    /// <summary>
    /// 手动生成 Boss（用于已击破后的重新挑战等场景）。
    /// </summary>
    public EnemyHealth ManualSpawn()
    {
        return SpawnBoss();
    }

    /// <summary>
    /// 清除当前 Boss 实例。
    /// </summary>
    public void ClearBossInstance(bool destroyInstance)
    {
        UnsubscribeAll();

        if (destroyInstance && _bossInstance != null)
            Destroy(_bossInstance);

        _bossInstance = null;
        _bossHealth = null;
        _bossInit = null;
        OnBossCleared?.Invoke();
    }

    // ───────── Boss ID ─────────

    /// <summary>
    /// 从预制体资产上的 IBossInitializable 读取 bossId，
    /// 用于在实例化之前查询击破记录。
    /// </summary>
    private void CacheBossId()
    {
        _bossId = null;
        if (bossPrefab == null) return;

        var init = bossPrefab.GetComponent<IBossInitializable>();
        if (init != null)
            _bossId = init.BossId;

        if (string.IsNullOrEmpty(_bossId))
            Debug.LogWarning($"[BossSpawnPoint] bossPrefab '{bossPrefab.name}' has no BossId configured.");
    }

    // ───────── Spawn ─────────

    private EnemyHealth SpawnBoss()
    {
        if (_bossInstance != null)
            return _bossHealth;

        if (bossPrefab == null)
        {
            Debug.LogError("[BossSpawnPoint] bossPrefab is null.");
            return null;
        }

        Vector3 pos = spawnAnchor != null ? spawnAnchor.position : transform.position;
        Quaternion rot = spawnAnchor != null ? spawnAnchor.rotation : transform.rotation;

        _bossInstance = Instantiate(bossPrefab, pos, rot, transform);
        _bossHealth = _bossInstance.GetComponent<EnemyHealth>();
        _bossInit = _bossInstance.GetComponent<IBossInitializable>();

        // 预加载 Boss BGM 音频数据，避免仇恨激活瞬间解压导致卡顿
        if (bossBGM != null && bossBGM.loadState != AudioDataLoadState.Loaded)
            bossBGM.LoadAudioData();

        // 提前缓存 GameAudioController 引用，减少仇恨帧的查找开销
        GetGameAudioController();

        // 注入玩家引用 & 监听仇恨事件
        if (_bossInit != null)
        {
            // 确保运行时 bossId 与实例一致
            _bossId = _bossInit.BossId;

            var playerTarget = FindFirstObjectByType<PlayerController>()?.transform;
            _bossInit.SetPlayer(playerTarget);

            _bossInit.OnAggroActivated += HandleAggroActivated;
            _bossInit.OnAggroLost += HandleAggroLost;
        }

        if (_bossHealth != null)
        {
            _bossHealth.OnDead += HandleBossDead;
        }
        else
        {
            Debug.LogError($"[BossSpawnPoint] Spawned boss has no EnemyHealth. bossId={_bossId}");
        }

        OnBossSpawned?.Invoke(_bossHealth);
        return _bossHealth;
    }

    // ───────── Aggro → UI + BGM ─────────

    private void HandleAggroActivated()
    {
        // 绑定血条 UI
        if (bossUIController != null && _bossHealth != null)
            bossUIController.BindBoss(_bossHealth);

        // 播放 Boss BGM
        TryStartBossBGM();

        // 拉远摄像头
        if (bossCameraZoom != null)
            bossCameraZoom.Activate();
    }

    private void HandleAggroLost()
    {
        // 隐藏血条 UI
        if (bossUIController != null)
            bossUIController.BindBoss(null);

        // 恢复环境 BGM
        StopBossBGM();

        // 恢复摄像头
        if (bossCameraZoom != null)
            bossCameraZoom.Deactivate();
    }

    // ───────── Boss Death ─────────

    private void HandleBossDead()
    {
        // 记录击破
        var progress = BossProgressService.Instance;
        if (progress != null && !string.IsNullOrEmpty(_bossId))
        {
            progress.RecordKill(_bossId);
            Debug.Log($"[BossSpawnPoint] Boss '{_bossId}' defeated. Total kills: {progress.GetKillCount(_bossId)}");
        }
        else
        {
            Debug.LogWarning($"[BossSpawnPoint] Cannot record kill: BossProgressService={progress != null}, bossId='{_bossId}'");
        }

        // 停止 Boss BGM（恢复环境 BGM）
        StopBossBGM();

        // 恢复摄像头
        if (bossCameraZoom != null)
            bossCameraZoom.Deactivate();

        OnBossDied?.Invoke(_bossHealth);
    }

    // ───────── BGM ─────────

    private void TryStartBossBGM()
    {
        if (bossBGM == null || _bossBGMActive) return;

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

    // ───────── Progress Query ─────────

    private bool HasBeenDefeated()
    {
        var progress = BossProgressService.Instance;
        if (progress == null)
        {
            Debug.LogWarning("[BossSpawnPoint] BossProgressService.Instance is null, assuming not defeated.");
            return false;
        }
        return progress.HasBeenDefeated(_bossId);
    }

    // ───────── Cleanup ─────────

    private void UnsubscribeAll()
    {
        if (_bossHealth != null)
            _bossHealth.OnDead -= HandleBossDead;

        if (_bossInit != null)
        {
            _bossInit.OnAggroActivated -= HandleAggroActivated;
            _bossInit.OnAggroLost -= HandleAggroLost;
        }
    }

    // ───────── Gizmos ─────────

    private void OnDrawGizmos()
    {
        Vector3 pos = spawnAnchor != null ? spawnAnchor.position : transform.position;

        Gizmos.color = new Color(0.8f, 0.1f, 0.1f, 0.7f);
        Gizmos.DrawWireSphere(pos, 0.45f);

        float cross = 0.3f;
        Gizmos.DrawLine(pos + Vector3.left * cross, pos + Vector3.right * cross);
        Gizmos.DrawLine(pos + Vector3.down * cross, pos + Vector3.up * cross);

        Gizmos.DrawIcon(pos, "d_AnimatorController Icon", true);

        if (spawnAnchor != null && spawnAnchor != transform)
        {
            Gizmos.color = new Color(0.8f, 0.1f, 0.1f, 0.35f);
            Gizmos.DrawLine(transform.position, spawnAnchor.position);
        }
    }
}
