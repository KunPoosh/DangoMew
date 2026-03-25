using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 敌人刷怪器，场景级单例。
/// 以玩家为圆心的环形区域内，按动态速率从注册的 SpawnPoint 中生成敌人。
/// </summary>
public class EnemySpawner : MonoBehaviour
{
    public static EnemySpawner Instance { get; private set; }

    [Header("Player")]
    [SerializeField] private Transform player;

    [Header("Zone Radii")]
    [SerializeField] private float innerRadius = 12f;
    [SerializeField] private float outerRadius = 30f;
    [SerializeField] private float despawnRadius = 40f;

    [Header("Spawn Control")]
    [SerializeField] private int maxEnemies = 10;
    [SerializeField] private float baseSpawnInterval = 2f;
    [SerializeField] private float maxRate = 1.5f;
    [SerializeField] private float minRate = 0.5f;

    [Header("Despawn")]
    [SerializeField] private float despawnTime = 5f;

    [Header("Enemy Patrol")]
    [SerializeField] private float defaultPatrolRadius = 3f;

    private readonly List<SpawnPoint> _spawnPoints = new();
    private readonly List<GameObject> _aliveEnemies = new();
    private float _spawnTimer;
    private float _rateModifier = 1f;

    /// <summary>
    /// 外部系统（装备、BUFF）调整生成速率倍率。
    /// </summary>
    public void SetRateModifier(float modifier)
    {
        _rateModifier = Mathf.Max(0f, modifier);
    }

    public void RegisterSpawnPoint(SpawnPoint point)
    {
        if (!_spawnPoints.Contains(point))
            _spawnPoints.Add(point);
    }

    public void UnregisterSpawnPoint(SpawnPoint point)
    {
        _spawnPoints.Remove(point);
    }

    private void Awake()
    {
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void Start()
    {
        var existing = FindObjectsByType<SpawnPoint>(FindObjectsSortMode.None);
        foreach (var point in existing)
            RegisterSpawnPoint(point);
    }

    private void Update()
    {
        if (player == null) return;

        CleanupDestroyedEnemies();

        if (_aliveEnemies.Count >= maxEnemies) return;

        float rate = CalculateRate() * _rateModifier;
        if (rate <= 0f) return;

        float interval = baseSpawnInterval / rate;

        _spawnTimer += Time.deltaTime;
        if (_spawnTimer >= interval)
        {
            _spawnTimer = 0f;
            TrySpawn();
        }
    }

    private float CalculateRate()
    {
        float t = maxEnemies > 0 ? (float)_aliveEnemies.Count / maxEnemies : 1f;
        return Mathf.Lerp(maxRate, minRate, t);
    }

    private void TrySpawn()
    {
        var eligible = ListPool<SpawnPoint>.Get();

        foreach (var point in _spawnPoints)
        {
            if (!point.HasEntries) continue;

            float dist = Vector2.Distance(point.transform.position, player.position);
            if (dist >= innerRadius && dist <= outerRadius)
                eligible.Add(point);
        }

        if (eligible.Count > 0)
        {
            var selected = eligible[Random.Range(0, eligible.Count)];
            var prefab = selected.SelectEnemy();
            if (prefab != null)
                SpawnEnemy(prefab, selected.transform.position);
        }

        ListPool<SpawnPoint>.Release(eligible);
    }

    private void SpawnEnemy(GameObject prefab, Vector2 position)
    {
        var enemy = Instantiate(prefab, position, Quaternion.identity);

        var controller = enemy.GetComponent<EnemyController>();
        if (controller != null)
        {
            controller.SetPlayer(player);
            controller.InitializePatrol(position, defaultPatrolRadius);
        }

        var tracker = enemy.AddComponent<SpawnedEnemy>();
        tracker.Initialize(player, despawnRadius, despawnTime);

        _aliveEnemies.Add(enemy);
    }

    private void CleanupDestroyedEnemies()
    {
        _aliveEnemies.RemoveAll(e => e == null);
    }

    private void OnDrawGizmosSelected()
    {
        Transform center = player != null ? player : transform;

        Gizmos.color = new Color(0f, 1f, 0f, 0.3f);
        Gizmos.DrawWireSphere(center.position, innerRadius);

        Gizmos.color = new Color(1f, 1f, 0f, 0.3f);
        Gizmos.DrawWireSphere(center.position, outerRadius);

        Gizmos.color = new Color(1f, 0f, 0f, 0.3f);
        Gizmos.DrawWireSphere(center.position, despawnRadius);
    }

    /// <summary>
    /// 简易列表池，减少每次 TrySpawn 的 GC 分配。
    /// </summary>
    private static class ListPool<T>
    {
        private static readonly Stack<List<T>> _pool = new();

        public static List<T> Get()
        {
            if (_pool.Count > 0)
            {
                var list = _pool.Pop();
                list.Clear();
                return list;
            }
            return new List<T>();
        }

        public static void Release(List<T> list)
        {
            list.Clear();
            _pool.Push(list);
        }
    }
}
