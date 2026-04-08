using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>物品被拾取时的事件参数。</summary>
public struct ItemPickupEventArgs
{
    public string itemId;
    public int count;
    public Vector3 position;
}

[Serializable]
public struct RarityGlowSettings
{
    public ItemRarity rarity;
    public Color color;
    public float intensity;
    public float radius;
}

[Serializable]
public struct RarityHaloSettings
{
    public ItemRarity rarity;
    public Color color;
}

/// <summary>
/// 掉落在世界中的物品实体。
/// 管理物品显示、稀有度光晕、贴图光晕染色、拾取保护计时、磁吸飞向玩家。
///
/// 预制体层级结构：
/// WorldItem (根节点：本脚本 + Rigidbody2D，不参与缩放)
/// ├── Sprite (物品贴图 SpriteRenderer —— worldDropScale 缩放)
/// └── SizeRoot (空对象 —— worldDropSizeScale 缩放)
///     ├── Halo (SpriteRenderer 圆形渐变贴图光晕，按品质染色)
///     ├── Collider (CircleCollider2D)
///     └── RoundGlow (Light2D 点光照)
/// </summary>
public class WorldItem : MonoBehaviour
{
    [Header("Pickup")]
    [SerializeField] private float protectionDuration = 0.5f;
    [SerializeField] private float magnetSpeed = 15f;
    [SerializeField] private float collectDistance = 0.3f;

    [Header("Glow")]
    [SerializeField] private float falloffIntensity = 0.5f;
    [SerializeField] private int shapeSegments = 16;
    [SerializeField] private RarityGlowSettings[] rarityGlowSettings = new[]
    {
        new RarityGlowSettings { rarity = ItemRarity.Common,    color = new Color(1f, 1f, 1f),       intensity = 1.0f, radius = 0.6f },
        new RarityGlowSettings { rarity = ItemRarity.Rare,      color = new Color(0.3f, 0.5f, 1f),   intensity = 1.5f, radius = 0.8f },
        new RarityGlowSettings { rarity = ItemRarity.Scarce,    color = new Color(0.7f, 0.3f, 1f),   intensity = 2.0f, radius = 0.9f },
        new RarityGlowSettings { rarity = ItemRarity.Epic,      color = new Color(1f, 0.6f, 0.2f),   intensity = 2.5f, radius = 1.0f },
        new RarityGlowSettings { rarity = ItemRarity.Legendary, color = new Color(1f, 0.85f, 0.2f),  intensity = 3.0f, radius = 1.2f },
        new RarityGlowSettings { rarity = ItemRarity.Special,   color = new Color(0.2f, 1f, 0.9f),   intensity = 2.5f, radius = 1.0f },
    };

    [Header("Halo (Sprite Tint)")]
    [SerializeField] private RarityHaloSettings[] rarityHaloSettings = new[]
    {
        new RarityHaloSettings { rarity = ItemRarity.Common,    color = new Color(1f, 1f, 1f, 0.3f)       },
        new RarityHaloSettings { rarity = ItemRarity.Rare,      color = new Color(0.3f, 0.5f, 1f, 0.45f)  },
        new RarityHaloSettings { rarity = ItemRarity.Scarce,    color = new Color(0.7f, 0.3f, 1f, 0.5f)   },
        new RarityHaloSettings { rarity = ItemRarity.Epic,      color = new Color(1f, 0.6f, 0.2f, 0.55f)  },
        new RarityHaloSettings { rarity = ItemRarity.Legendary, color = new Color(1f, 0.85f, 0.2f, 0.6f)  },
        new RarityHaloSettings { rarity = ItemRarity.Special,   color = new Color(0.2f, 1f, 0.9f, 0.55f)  },
    };

    [Header("References")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Transform sizeRoot;
    [SerializeField] private SpriteRenderer haloRenderer;
    [SerializeField] private Light2D glowLight;

    private ItemDefinition _item;
    private int _count;
    private float _spawnTime;

    private Transform _magnetTarget;
    private InventoryService _inventory;
    private Rigidbody2D _rb;

    /// <summary>物品被成功拾取时广播。</summary>
    public static event Action<ItemPickupEventArgs> OnPickedUp;

    public ItemDefinition Item => _item;
    public int Count => _count;
    public bool IsProtected => Time.time - _spawnTime < protectionDuration;

    public void Init(ItemDefinition item, int count)
    {
        _item = item;
        _count = count;
        _spawnTime = Time.time;
        _rb = GetComponent<Rigidbody2D>();
        if (_rb != null)
            _rb.linearDamping = 3f;

        // 物品贴图缩放
        if (spriteRenderer != null && item.icon != null)
        {
            spriteRenderer.sprite = item.icon;
            float s = Mathf.Max(item.worldDropScale, 0.01f);
            spriteRenderer.transform.localScale = new Vector3(s, s, 1f);
        }

        // 物品大小缩放（光晕、碰撞体、点光照统一由 SizeRoot 控制）
        if (sizeRoot != null)
        {
            float sz = Mathf.Max(item.worldDropSizeScale, 0.01f);
            sizeRoot.localScale = new Vector3(sz, sz, 1f);
        }

        ApplyRarityGlow(item.rarity);
        ApplyHaloTint(item.rarity);
    }

    public void StartMagnet(Transform target, InventoryService inventory)
    {
        if (IsProtected) return;
        if (_magnetTarget != null) return;

        _magnetTarget = target;
        _inventory = inventory;

        if (_rb != null)
        {
            _rb.gravityScale = 0f;
            _rb.linearDamping = 0f;
            _rb.linearVelocity = Vector2.zero;
        }
    }

    private void Update()
    {
        if (_magnetTarget == null) return;

        Vector2 dir = ((Vector2)_magnetTarget.position - (Vector2)transform.position);
        float dist = dir.magnitude;

        if (dist <= collectDistance)
        {
            TryCollect();
            return;
        }

        transform.position = Vector2.MoveTowards(
            transform.position,
            _magnetTarget.position,
            magnetSpeed * Time.deltaTime);
    }

    private void TryCollect()
    {
        if (_inventory == null) return;

        bool added = _inventory.AddItem(_item, _count);
        if (added)
        {
            OnPickedUp?.Invoke(new ItemPickupEventArgs
            {
                itemId = _item.itemId,
                count = _count,
                position = transform.position
            });
            Destroy(gameObject);
        }
        else
        {
            CancelMagnet();
        }
    }

    private void CancelMagnet()
    {
        _magnetTarget = null;
        _inventory = null;

        if (_rb != null)
        {
            _rb.gravityScale = 3f;
            _rb.linearDamping = 3f;
        }
    }

    private void ApplyRarityGlow(ItemRarity rarity)
    {
        if (glowLight == null) return;

        Color color = Color.white;
        float intensity = 1f;
        float radius = 0.6f;

        foreach (var s in rarityGlowSettings)
        {
            if (s.rarity == rarity)
            {
                color = s.color;
                intensity = s.intensity;
                radius = s.radius;
                break;
            }
        }

        glowLight.color = color;
        glowLight.intensity = intensity;
        glowLight.falloffIntensity = falloffIntensity;
        glowLight.SetShapePath(GenerateCirclePath(radius, Mathf.Max(shapeSegments, 4)));
    }

    private void ApplyHaloTint(ItemRarity rarity)
    {
        if (haloRenderer == null) return;

        Color color = new Color(1f, 1f, 1f, 0.3f);

        foreach (var s in rarityHaloSettings)
        {
            if (s.rarity == rarity)
            {
                color = s.color;
                break;
            }
        }

        haloRenderer.color = color;
    }

    private static Vector3[] GenerateCirclePath(float radius, int segments)
    {
        var path = new Vector3[segments];
        float step = 2f * Mathf.PI / segments;
        for (int i = 0; i < segments; i++)
        {
            float angle = step * i;
            path[i] = new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0f);
        }
        return path;
    }
}
