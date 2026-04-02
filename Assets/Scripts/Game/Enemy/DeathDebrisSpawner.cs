using UnityEngine;

/// <summary>
/// 挂在敌人预制体上，监听 EnemyHealth.OnDead 事件，
/// 死亡时通过 DeathDebrisService 爆出碎片。
/// </summary>
public class DeathDebrisSpawner : MonoBehaviour
{
    [Header("Sprites")]
    [Tooltip("该敌人类型的碎片贴图集（运行时随机选取）")]
    [SerializeField] private Sprite[] debrisSprites;

    [Header("Count")]
    [SerializeField] private int countMin = 3;
    [SerializeField] private int countMax = 6;

    [Header("Launch")]
    [Tooltip("抛出力度下限")]
    [SerializeField] private float launchForceMin = 3f;
    [Tooltip("抛出力度上限")]
    [SerializeField] private float launchForceMax = 8f;
    [Tooltip("向上偏移（0=全方向散射, 1=纯向上）")]
    [Range(0f, 1f)]
    [SerializeField] private float upwardBias = 0.6f;

    [Header("Size")]
    [Tooltip("碎片缩放下限")]
    [SerializeField] private float sizeMin = 0.5f;
    [Tooltip("碎片缩放上限")]
    [SerializeField] private float sizeMax = 1.0f;

    [Header("Tint")]
    [Tooltip("碎片染色（可由 SlimeVariant 等外部覆写）")]
    [SerializeField] private Color tintColor = Color.white;

    [Header("Refs")]
    [SerializeField] private EnemyHealth enemyHealth;

    /// <summary>
    /// 外部设置碎片染色（如 SlimeVariant 传入变体颜色）。
    /// </summary>
    public void SetTintColor(Color color)
    {
        tintColor = color;
    }

    /// <summary>
    /// 外部调整碎片数量范围（如大型变体爆更多碎片）。
    /// </summary>
    public void SetCount(int min, int max)
    {
        countMin = Mathf.Max(0, min);
        countMax = Mathf.Max(countMin, max);
    }

    /// <summary>
    /// 外部调整碎片大小范围（如大型变体爆更大碎片）。
    /// </summary>
    public void SetSizeRange(float min, float max)
    {
        sizeMin = Mathf.Max(0.01f, min);
        sizeMax = Mathf.Max(sizeMin, max);
    }

    private void Reset()
    {
        enemyHealth = GetComponent<EnemyHealth>();
    }

    private void Awake()
    {
        if (enemyHealth == null)
            enemyHealth = GetComponent<EnemyHealth>();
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
        if (DeathDebrisService.Instance == null) return;
        if (debrisSprites == null || debrisSprites.Length == 0) return;

        int count = Random.Range(countMin, countMax + 1);
        Vector2 origin = transform.position;

        for (int i = 0; i < count; i++)
        {
            Sprite sprite = debrisSprites[Random.Range(0, debrisSprites.Length)];
            if (sprite == null) continue;

            float size = Random.Range(sizeMin, sizeMax);
            Vector2 velocity = GenerateLaunchVelocity();

            DeathDebrisService.Instance.Spawn(sprite, tintColor, size, origin, velocity);
        }
    }

    private Vector2 GenerateLaunchVelocity()
    {
        float force = Random.Range(launchForceMin, launchForceMax);

        // 在半圆（上半）内随机方向，再用 upwardBias 控制偏向
        // upwardBias=0 → 全方向散射（-180°~180°）, upwardBias=1 → 纯向上（60°~120°）
        float minAngle = Mathf.Lerp(0f, 60f, upwardBias);
        float maxAngle = Mathf.Lerp(180f, 120f, upwardBias);
        float angleDeg = Random.Range(minAngle, maxAngle);
        float angleRad = angleDeg * Mathf.Deg2Rad;

        float vx = Mathf.Cos(angleRad) * force;
        float vy = Mathf.Sin(angleRad) * force;

        // 随机水平镜像
        if (Random.value < 0.5f) vx = -vx;

        return new Vector2(vx, vy);
    }
}
