using System.Collections;
using UnityEngine;

/// <summary>
/// 通用敌人射弹。
/// 预制体上配置默认参数（作为 fallback），实际使用时创建者可通过
/// Setup 覆写速度/伤害/冲击等数值，使射弹成为纯粹的视觉+碰撞载体。
///
/// 支持：
/// - 可选 Animator：传入 Speed(float)、IsDestroyed(bool) 参数
/// - 销毁延迟：destroyDelay > 0 时等待爆炸动画播完再销毁
/// - 飞行音效：自身 AudioSource 循环播放，跟随射弹移动
/// - 销毁音效：通过 AudioService 在世界位置播放（不受对象销毁影响）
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

    [Header("Destroy")]
    [Tooltip("销毁前等待时间（秒），用于播放爆炸动画。0 = 立即销毁")]
    [SerializeField] private float destroyDelay = 0f;

    [Header("Audio")]
    [Tooltip("飞行时循环播放的音效（可选）")]
    [SerializeField] private SFXClipEntry flyingSFX;
    [Tooltip("销毁时播放的音效（可选）")]
    [SerializeField] private SFXClipEntry destroySFX;

    private Rigidbody2D _rb;
    private Collider2D _collider;
    private Animator _animator;
    private AudioSource _flyingAudioSource;
    private float _timer;
    private bool _destroyed;

    // Animator 参数哈希（缓存避免每帧字符串查找）
    private static readonly int AnimSpeed = Animator.StringToHash("Speed");
    private static readonly int AnimIsDestroyed = Animator.StringToHash("IsDestroyed");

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

    // ── 初始化 ──

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _collider = GetComponent<Collider2D>();
        TryGetComponent(out _animator);
    }

    // ── 发射 ──

    /// <summary>
    /// 沿指定方向以当前 speed 发射。
    /// </summary>
    public void Launch(Vector2 direction)
    {
        InitLaunch();
        _rb.linearVelocity = direction.normalized * speed;
        if (rotateToVelocity) UpdateRotation();
    }

    /// <summary>
    /// 以自定义速度向量发射（用于由创建者完成弹道解算的场景）。
    /// </summary>
    public void LaunchWithVelocity(Vector2 velocity)
    {
        InitLaunch();
        _rb.linearVelocity = velocity;
        if (rotateToVelocity) UpdateRotation();
    }

    private void InitLaunch()
    {
        _rb.gravityScale = gravityScale;
        StartFlyingSFX();
    }

    // ── 更新 ──

    private void Update()
    {
        if (_destroyed) return;

        _timer += Time.deltaTime;
        if (_timer >= lifetime)
        {
            DestroySelf();
            return;
        }

        if (rotateToVelocity && _rb != null)
            UpdateRotation();

        // 同步速度到 Animator
        if (_animator != null)
            _animator.SetFloat(AnimSpeed, _rb.linearVelocity.magnitude);
    }

    // ── 碰撞 ──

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

    // ── 旋转 ──

    private void UpdateRotation()
    {
        if (_rb == null || _rb.linearVelocity.sqrMagnitude < 0.01f) return;
        float angle = Mathf.Atan2(_rb.linearVelocity.y, _rb.linearVelocity.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);
    }

    // ── 销毁流程 ──

    private void DestroySelf()
    {
        if (_destroyed) return;
        _destroyed = true;

        // 1. 停止物理运动
        if (_rb != null)
        {
            _rb.linearVelocity = Vector2.zero;
            _rb.gravityScale = 0f;
        }

        // 2. 禁用碰撞体，避免销毁动画期间重复触发
        if (_collider != null)
            _collider.enabled = false;

        // 3. 停止飞行音效
        StopFlyingSFX();

        // 4. 播放销毁音效（通过 AudioService，不受对象销毁影响）
        PlayDestroySFX();

        // 5. 通知 Animator 进入销毁状态
        if (_animator != null)
            _animator.SetBool(AnimIsDestroyed, true);

        // 6. 延迟销毁（等待爆炸动画播完）或立即销毁
        if (destroyDelay > 0f)
            StartCoroutine(DestroyAfterDelay());
        else
            Destroy(gameObject);
    }

    private IEnumerator DestroyAfterDelay()
    {
        yield return new WaitForSeconds(destroyDelay);
        Destroy(gameObject);
    }

    // ── 飞行音效 ──

    private void StartFlyingSFX()
    {
        if (flyingSFX.clip == null) return;

        // 动态添加 AudioSource 用于循环飞行音效
        _flyingAudioSource = gameObject.AddComponent<AudioSource>();
        _flyingAudioSource.clip = flyingSFX.clip;
        _flyingAudioSource.volume = flyingSFX.volume;
        _flyingAudioSource.loop = true;
        _flyingAudioSource.playOnAwake = false;
        _flyingAudioSource.spatialBlend = 1f; // 3D 空间音效
        _flyingAudioSource.rolloffMode = AudioRolloffMode.Linear;
        _flyingAudioSource.minDistance = 3f;
        _flyingAudioSource.maxDistance = 25f;
        _flyingAudioSource.Play();
    }

    private void StopFlyingSFX()
    {
        if (_flyingAudioSource != null)
        {
            _flyingAudioSource.Stop();
            _flyingAudioSource = null;
        }
    }

    // ── 销毁音效 ──

    private void PlayDestroySFX()
    {
        if (destroySFX.clip == null) return;

        var audio = AudioService.Instance;
        if (audio != null)
            audio.PlaySFXAtPosition(destroySFX.clip, destroySFX.volume, transform.position);
    }
}
