using UnityEngine;

/// <summary>
/// 单个死亡碎片的生命周期控制。
/// 由 DeathDebrisService 实例化后调用 Init 初始化。
/// 流程：物理抛出 → 存活阶段 → 淡出阶段 → 自毁。
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(SpriteRenderer))]
public class DeathDebris : MonoBehaviour
{
    [Header("Lifetime")]
    [Tooltip("完全不透明的存活时间")]
    [SerializeField] private float aliveTime = 1.0f;
    [Tooltip("从不透明渐变到完全透明的时间")]
    [SerializeField] private float fadeTime = 0.8f;

    [Header("Rotation")]
    [Tooltip("初始旋转速度范围（度/秒）")]
    [SerializeField] private float rotationSpeedMin = 90f;
    [SerializeField] private float rotationSpeedMax = 360f;
    [Tooltip("接触地面后的角速度衰减系数（每秒乘以此值）")]
    [SerializeField] private float groundAngularDamping = 0.05f;

    [Header("Ground Damping")]
    [Tooltip("接触地面后的线速度摩擦减速度")]
    [SerializeField] private float groundLinearDrag = 8f;

    private SpriteRenderer _sr;
    private Rigidbody2D _rb;
    private Color _baseColor;
    private float _rotationSpeed;
    private float _timer;
    private bool _isTouchingGround;

    /// <summary>
    /// 由 DeathDebrisService 调用，初始化碎片外观和运动。
    /// </summary>
    public void Init(Sprite sprite, Color tint, float size, Vector2 launchVelocity)
    {
        _sr = GetComponent<SpriteRenderer>();
        _rb = GetComponent<Rigidbody2D>();

        _sr.sprite = sprite;
        _baseColor = tint;
        _sr.color = tint;

        transform.localScale = Vector3.one * size;

        // 随机初始朝向
        transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));

        // 随机旋转速度（正/负方向）
        _rotationSpeed = Random.Range(rotationSpeedMin, rotationSpeedMax);
        if (Random.value < 0.5f) _rotationSpeed = -_rotationSpeed;

        _rb.linearVelocity = launchVelocity;
        _timer = 0f;
        _isTouchingGround = false;
    }

    private void Update()
    {
        _timer += Time.deltaTime;

        // 旋转
        if (_isTouchingGround)
        {
            // 着地后角速度快速衰减
            _rotationSpeed *= Mathf.Pow(groundAngularDamping, Time.deltaTime);
        }
        transform.Rotate(0f, 0f, _rotationSpeed * Time.deltaTime);

        // 着地后线速度摩擦
        if (_isTouchingGround && _rb != null)
        {
            Vector2 vel = _rb.linearVelocity;
            vel.x = Mathf.MoveTowards(vel.x, 0f, groundLinearDrag * Time.deltaTime);
            _rb.linearVelocity = vel;
        }

        // 淡出
        float totalLife = aliveTime + fadeTime;
        if (_timer > aliveTime && fadeTime > 0f)
        {
            float fadeProgress = (_timer - aliveTime) / fadeTime;
            float alpha = Mathf.Lerp(1f, 0f, fadeProgress);
            _sr.color = new Color(_baseColor.r, _baseColor.g, _baseColor.b, alpha);
        }

        // 自毁
        if (_timer >= totalLife)
        {
            Destroy(gameObject);
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        _isTouchingGround = true;
    }

    private void OnCollisionExit2D(Collision2D collision)
    {
        _isTouchingGround = false;
    }
}
