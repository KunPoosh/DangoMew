using System;
using UnityEngine;

[Serializable]
public class LootEntry
{
    public ItemDefinition item;
    [Range(0f, 1f)] public float dropChance = 0.5f;
    [Min(1)] public int minCount = 1;
    [Min(1)] public int maxCount = 1;
}

/// <summary>
/// 敌人死亡掉落组件。
/// 订阅 EnemyHealth.OnDead，按独立概率掷骰生成掉落物。
/// </summary>
public class EnemyLootDrop : MonoBehaviour
{
    [SerializeField] private EnemyHealth enemyHealth;
    [SerializeField] private LootEntry[] lootTable;

    [Header("Drop Physics")]
    [SerializeField] private float dropSpreadH = 3f;
    [SerializeField] private float dropVertical = 5f;

    private WorldItemSpawner _spawner;

    private void Reset()
    {
        enemyHealth = GetComponent<EnemyHealth>();
    }

    private void Awake()
    {
        if (enemyHealth == null)
            enemyHealth = GetComponent<EnemyHealth>();
    }

    private void Start()
    {
        _spawner = FindAnyObjectByType<WorldItemSpawner>();
    }

    private void OnEnable()
    {
        if (enemyHealth != null)
            enemyHealth.OnDead += HandleDeath;
    }

    private void OnDisable()
    {
        if (enemyHealth != null)
            enemyHealth.OnDead -= HandleDeath;
    }

    private void HandleDeath()
    {
        if (_spawner == null || lootTable == null) return;

        Vector2 pos = transform.position;

        foreach (var entry in lootTable)
        {
            if (entry.item == null) continue;
            if (UnityEngine.Random.value > entry.dropChance) continue;

            int count = entry.item.stackable
                ? UnityEngine.Random.Range(entry.minCount, entry.maxCount + 1)
                : 1;

            float hSpeed = UnityEngine.Random.Range(-dropSpreadH, dropSpreadH);
            var velocity = new Vector2(hSpeed, dropVertical);

            _spawner.SpawnDrop(entry.item, count, pos, velocity);
        }
    }
}
