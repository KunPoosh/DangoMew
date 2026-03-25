using System;
using UnityEngine;

[Serializable]
public class SpawnEntry
{
    public GameObject enemyPrefab;
    [Min(1)] public int weight = 1;
}

/// <summary>
/// 刷怪点，放置在房间中。
/// 配置可生成的敌人类型及权重，运行时自动向 EnemySpawner 注册。
/// </summary>
public class SpawnPoint : MonoBehaviour
{
    [SerializeField] private SpawnEntry[] entries;

    public bool HasEntries => entries != null && entries.Length > 0;

    public GameObject SelectEnemy()
    {
        if (!HasEntries) return null;

        int totalWeight = 0;
        foreach (var e in entries)
            totalWeight += e.weight;

        if (totalWeight <= 0) return null;

        int roll = UnityEngine.Random.Range(0, totalWeight);
        foreach (var e in entries)
        {
            roll -= e.weight;
            if (roll < 0) return e.enemyPrefab;
        }

        return entries[entries.Length - 1].enemyPrefab;
    }

    private void OnEnable()
    {
        if (EnemySpawner.Instance != null)
            EnemySpawner.Instance.RegisterSpawnPoint(this);
    }

    private void OnDisable()
    {
        if (EnemySpawner.Instance != null)
            EnemySpawner.Instance.UnregisterSpawnPoint(this);
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0.4f, 0f, 0.7f);
        Gizmos.DrawWireSphere(transform.position, 0.3f);
        Gizmos.DrawIcon(transform.position, "d_EnemyStamp Icon", true);
    }
}
