using UnityEngine;

/// <summary>
/// 场景级死亡碎片管理器（单例）。
/// 接收碎片生成请求，实例化通用碎片预制体并初始化。
/// </summary>
public class DeathDebrisService : MonoBehaviour
{
    public static DeathDebrisService Instance { get; private set; }

    [Header("Prefab")]
    [Tooltip("通用碎片预制体（需包含 DeathDebris + Rigidbody2D + CircleCollider2D + SpriteRenderer）")]
    [SerializeField] private GameObject debrisPrefab;

    private void Awake()
    {
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    /// <summary>
    /// 在指定位置生成一个碎片。
    /// </summary>
    /// <param name="sprite">碎片贴图</param>
    /// <param name="tint">染色</param>
    /// <param name="size">缩放大小</param>
    /// <param name="position">生成位置</param>
    /// <param name="launchVelocity">抛出初速度</param>
    public void Spawn(Sprite sprite, Color tint, float size, Vector2 position, Vector2 launchVelocity)
    {
        if (debrisPrefab == null || sprite == null) return;

        GameObject go = Instantiate(debrisPrefab, position, Quaternion.identity);
        DeathDebris debris = go.GetComponent<DeathDebris>();
        if (debris != null)
        {
            debris.Init(sprite, tint, size, launchVelocity);
        }
        else
        {
            Debug.LogWarning("[DeathDebrisService] debrisPrefab 缺少 DeathDebris 组件！");
            Destroy(go);
        }
    }
}
