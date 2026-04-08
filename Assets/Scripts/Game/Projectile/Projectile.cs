using UnityEngine;

/// <summary>
/// 通用敌人射弹。
/// 预制体上配置默认参数（作为 fallback），实际使用时创建者可通过
/// Setup 覆写速度/伤害/冲击等数值，使射弹成为纯粹的视觉+碰撞载体。
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class Projectile : MonoBehaviour
{
    [Header("Movement (defaults)")]
    [Tooltip("默认飞行速度，创建者可通过 Setup 覆写")]
    [SerializeField] private float speed = 8f;
    [Tooltip("重力系数（0=直线，>0=抛物线）")]
    [SerializeField] private float gravityScale = 0f;
    [Tooltip("最大存在时间（秒）")]
    [SerializeField] private float lifetime = 5f;
    [Tooltip("Sprite 朝向跟随速度方向旋转")]
    [SerializeField] private bool rotateToVelocity = true;

    [Header("Damage (defaults)")]
    [SerializeField] private int damage = 1;
    [SerializeField] private float impact = 1f;

    [Header("Collision")]
    [Tooltip("碰到这些层时销毁自身（如地面）")]
    [SerializeField] private LayerMask destroyOnContactLayers;
    [Tooltip("命中可伤害目标后是否销毁")]
    [SerializeField] private bool destroyOnHitDamageable = true;

    private Rigidbody2D _rb;
    private float _timer;
    private bool _destroyed;

    // ── 属性读取（供创建者做弹道解算） ──

    /// <summary>预制体配置的默认速度。</summary>
    public float Speed => speed;
    /// <summary>预制体配置的默认重力系数。</summary>
    public float GravityScale => gravityScale;

    // ── 创建者覆写 ──

    /// <summary>
    /// 创建后、发射前调用，覆写射弹的运行时参数。
    /// 所有参数为可选，传 null 则保留预制体默认值。
    /// </summary>
    public void Setup(float? overrideSpeed = null, float? overrideGravityScale = null,
                      int? overrideDamage = null, float? overrideImpact = null,
                      float? overrideLifetime = null)
    {
        if (overrideSpeed.HasValue)        speed = overrideSpeed.Value;
        if (overrideGravityScale.HasValue) gravityScale = overrideGravityScale.Value;
        if (overrideDamage.HasValue)       damage = overrideDamage.Value;
        if (overrideImpact.HasValue)       impact = overrideImpact.Value;
        if (overrideLifetime.HasValue)     lifetime = overrideLifetime.Value;
    }

    // ── 发射 ──

    /// <summary>
    /// 沿指定方向以当前 speed 发射。
    /// </summary>
    public void Launch(Vector2 direction)
    {
        Init();
        _rb.linearVelocity = direction.normalized * speed;
        if (rotateToVelocity) UpdateRotation();
    }

    /// <summary>
    /// 以自定义速度向量发射（用于由创建者完成弹道解算的场景）。
    /// </summary>
    public void LaunchWithVelocity(Vector2 velocity)
    {
        Init();
        _rb.linearVelocity = velocity;
        if (rotateToVelocity) UpdateRotation();
    }

    private void Init()
    {
        if (_rb == null) _rb = GetComponent<Rigidbody2D>();
        _rb.gravityScale = gravityScale;
    }

    private void Update()
    {
        _timer += Time.deltaTime;
        if (_timer >= lifetime)
        {
            DestroySelf();
            return;
        }

        if (rotateToVelocity && _rb != null)
            UpdateRotation();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (_destroyed) return;

        // 检查销毁层（地面等）
        if (((1 << other.gameObject.layer) & destroyOnContactLayers) != 0)
        {
            DestroySelf();
            return;
        }

        // 检查是否命中玩家
        var playerCtrl = other.GetComponentInParent<PlayerController>();
        if (playerCtrl == null) return;

        var damageable = other.GetComponentInParent<IDamageable>();
        if (damageable == null) return;

        Vector2 hitDir = _rb != null && _rb.linearVelocity.sqrMagnitude > 0.01f
            ? _rb.linearVelocity.normalized
            : (other.transform.position - transform.position).normalized;

        HitContext ctx = new HitContext
        {
            damage = damage,
            poiseDamage = 0f,
            impact = impact,
            hitDirection = hitDir,
            hitPosition = other.ClosestPoint(transform.position),
            hitType = HitType.Blunt,
            reaction = HitReaction.None
        };
        damageable.TakeDamage(ctx);

        if (destroyOnHitDamageable)
            DestroySelf();
    }

    private void UpdateRotation()
    {
        if (_rb == null || _rb.linearVelocity.sqrMagnitude < 0.01f) return;
        float angle = Mathf.Atan2(_rb.linearVelocity.y, _rb.linearVelocity.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);
    }

    private void DestroySelf()
    {
        if (_destroyed) return;
        _destroyed = true;
        Destroy(gameObject);
    }
}
