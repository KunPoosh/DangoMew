using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;

[Serializable]
public struct RarityGlowSettings
{
    public ItemRarity rarity;
    public Color color;
    public float intensity;
    public float radius;
}

[Serializable]
public struct RaritySpriteGlowSettings
{
    public ItemRarity rarity;
    public Color color;
    public float intensity;
}

/// <summary>
/// 掉落在世界中的物品实体。
/// 管理物品显示、稀有度光晕、拾取保护计时、磁吸飞向玩家。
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

    [Header("Sprite Glow")]
    [SerializeField] private RaritySpriteGlowSettings[] raritySpriteGlowSettings = new[]
    {
        new RaritySpriteGlowSettings { rarity = ItemRarity.Common,    color = new Color(1f, 1f, 1f),       intensity = 0.8f },
        new RaritySpriteGlowSettings { rarity = ItemRarity.Rare,      color = new Color(0.3f, 0.5f, 1f),   intensity = 1.2f },
        new RaritySpriteGlowSettings { rarity = ItemRarity.Scarce,    color = new Color(0.7f, 0.3f, 1f),   intensity = 1.5f },
        new RaritySpriteGlowSettings { rarity = ItemRarity.Epic,      color = new Color(1f, 0.6f, 0.2f),   intensity = 2.0f },
        new RaritySpriteGlowSettings { rarity = ItemRarity.Legendary, color = new Color(1f, 0.85f, 0.2f),  intensity = 2.5f },
        new RaritySpriteGlowSettings { rarity = ItemRarity.Special,   color = new Color(0.2f, 1f, 0.9f),   intensity = 2.0f },
    };

    [Header("References")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Light2D glowLight;
    [SerializeField] private Light2D spriteGlowLight;

    private ItemDefinition _item;
    private int _count;
    private float _spawnTime;

    private Transform _magnetTarget;
    private InventoryService _inventory;
    private Rigidbody2D _rb;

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

        if (spriteRenderer != null && item.icon != null)
        {
            spriteRenderer.sprite = item.icon;
            float s = Mathf.Max(item.worldDropScale, 0.01f);
            spriteRenderer.transform.localScale = new Vector3(s, s, 1f);
        }

        ApplyRarityGlow(item.rarity);
        ApplySpriteGlow(item);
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

    private void ApplySpriteGlow(ItemDefinition item)
    {
        if (spriteGlowLight == null || item.icon == null) return;

        spriteGlowLight.lightCookieSprite = item.icon;

        Color color = Color.white;
        float intensity = 1f;

        foreach (var s in raritySpriteGlowSettings)
        {
            if (s.rarity == item.rarity)
            {
                color = s.color;
                intensity = s.intensity;
                break;
            }
        }

        spriteGlowLight.color = color;
        spriteGlowLight.intensity = intensity;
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
