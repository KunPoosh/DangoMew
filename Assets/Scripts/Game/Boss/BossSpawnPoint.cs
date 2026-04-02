using System;
using UnityEngine;

/// <summary>
/// Boss 独立生成点。
/// 不参与普通 EnemySpawner，房间加载/启用时单独生成 Boss。
/// 房间卸载/禁用时可按配置销毁当前 Boss。
/// </summary>
public class BossSpawnPoint : MonoBehaviour
{
    [SerializeField] private GameObject bossPrefab;
    [SerializeField] private Transform spawnAnchor;
    [SerializeField] private PlayerController playerOverride;
    [SerializeField] private bool spawnOnEnable = true;
    [SerializeField] private bool destroyBossOnDisable = true;
    [SerializeField] private bool respawnIfMissing = false;

    private GameObject _bossInstance;
    private EnemyHealth _bossHealth;

    public GameObject CurrentBossInstance => _bossInstance;
    public EnemyHealth CurrentBossHealth => _bossHealth;

    public event Action<EnemyHealth> OnBossSpawned;
    public event Action<EnemyHealth> OnBossDied;
    public event Action OnBossCleared;

    private void OnEnable()
    {
        if (spawnOnEnable)
            SpawnIfNeeded();
    }

    private void OnDisable()
    {
        if (destroyBossOnDisable)
            ClearBossInstance(destroyInstance: true);
    }

    private void Update()
    {
        if (!respawnIfMissing)
            return;

        if (_bossInstance == null)
            SpawnIfNeeded();
    }

    private void LateUpdate()
    {
        // 处理“外部销毁”导致的引用清理。
        if (_bossInstance == null && _bossHealth != null)
        {
            UnsubscribeBossDeath();
            _bossHealth = null;
            OnBossCleared?.Invoke();
        }
    }

    public EnemyHealth SpawnIfNeeded()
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

        var bossController = _bossInstance.GetComponent<BossController>();
        if (bossController != null)
        {
            var playerTarget = playerOverride != null
                ? playerOverride.transform
                : FindFirstObjectByType<PlayerController>()?.transform;

            bossController.SetPlayer(playerTarget);
        }

        if (_bossHealth == null)
        {
            Debug.LogError("[BossSpawnPoint] Spawned boss has no EnemyHealth component.");
        }
        else
        {
            _bossHealth.OnDead += HandleBossDead;
        }

        OnBossSpawned?.Invoke(_bossHealth);
        return _bossHealth;
    }

    public void ClearBossInstance(bool destroyInstance)
    {
        UnsubscribeBossDeath();

        if (destroyInstance && _bossInstance != null)
            Destroy(_bossInstance);

        _bossInstance = null;
        _bossHealth = null;
        OnBossCleared?.Invoke();
    }

    private void HandleBossDead()
    {
        OnBossDied?.Invoke(_bossHealth);
    }

    private void UnsubscribeBossDeath()
    {
        if (_bossHealth != null)
            _bossHealth.OnDead -= HandleBossDead;
    }

    private void OnDrawGizmos()
    {
        Vector3 pos = spawnAnchor != null ? spawnAnchor.position : transform.position;

        Gizmos.color = new Color(0.8f, 0.1f, 0.1f, 0.7f);
        Gizmos.DrawWireSphere(pos, 0.45f);

        // 十字标记
        float cross = 0.3f;
        Gizmos.DrawLine(pos + Vector3.left * cross, pos + Vector3.right * cross);
        Gizmos.DrawLine(pos + Vector3.down * cross, pos + Vector3.up * cross);

        Gizmos.DrawIcon(pos, "d_AnimatorController Icon", true);

        // 如果 spawnAnchor 不是自身，画一条连线标识偏移
        if (spawnAnchor != null && spawnAnchor != transform)
        {
            Gizmos.color = new Color(0.8f, 0.1f, 0.1f, 0.35f);
            Gizmos.DrawLine(transform.position, spawnAnchor.position);
        }
    }
}
