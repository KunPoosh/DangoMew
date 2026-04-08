using TMPro;
using UnityEngine;

/// <summary>
/// 伤害/治疗数字弹出类型。
/// </summary>
public enum DamageNumberType
{
    /// <summary>玩家对敌人造成的伤害（白色）。</summary>
    EnemyDamage,
    /// <summary>敌人对玩家造成的伤害（红色）。</summary>
    PlayerDamage,
    /// <summary>治疗量（绿色）。</summary>
    Heal
}

/// <summary>
/// 伤害数字弹出组件。
/// 挂在带 TextMeshPro 的预制体上，由 DamageNumberService 生成。
/// 运动过程：从生成点以随机向上角度弹出 → 阻尼减速 → 空中定格 → 渐出销毁。
/// </summary>
public class DamageNumber : MonoBehaviour
{
    [Header("Motion")]
    [Tooltip("弹出初速度")]
    [SerializeField] private float launchSpeed = 4f;
    [Tooltip("弹出角度最小值（度，90=正上方）")]
    [SerializeField] private float angleMin = 60f;
    [Tooltip("弹出角度最大值（度）")]
    [SerializeField] private float angleMax = 120f;
    [Tooltip("速度阻尼系数（每秒衰减到此比例，越小减速越快）")]
    [SerializeField] private float dampingPerSecond = 0.01f;

    [Header("Scale")]
    [Tooltip("初始缩放（很小）")]
    [SerializeField] private float scaleStart = 0.3f;
    [Tooltip("目标缩放")]
    [SerializeField] private float scaleTarget = 1f;
    [Tooltip("缩放弹出速度")]
    [SerializeField] private float scaleSpeed = 12f;

    [Header("Timing")]
    [Tooltip("定格停留时长（秒）")]
    [SerializeField] private float holdDuration = 0.6f;
    [Tooltip("渐出时长（秒）")]
    [SerializeField] private float fadeOutDuration = 0.3f;

    [Header("Flash")]
    [Tooltip("闪烁频率")]
    [SerializeField] private float flashFrequency = 8f;
    [Tooltip("闪烁幅度（alpha 在 1-amplitude ~ 1 之间振荡）")]
    [SerializeField] private float flashAmplitude = 0.15f;

    [Header("Rotation")]
    [Tooltip("字体旋转跟随弹出角度的比例（0=始终水平，1=完全跟随角度）")]
    [SerializeField] private float rotationRatio = 0.3f;

    [Header("Randomization")]
    [Tooltip("初速度随机偏移范围")]
    [SerializeField] private float speedRandomOffset = 1f;
    [Tooltip("基础缩放随机偏移范围")]
    [SerializeField] private float scaleRandomOffset = 0.15f;

    [Header("Colors")]
    [SerializeField] private Color enemyDamageColor = Color.white;
    [SerializeField] private Color playerDamageColor = new(1f, 0.3f, 0.3f, 1f);
    [SerializeField] private Color healColor = new(0.3f, 1f, 0.4f, 1f);

    private TextMeshPro _text;
    private Vector2 _velocity;
    private float _currentScale;
    private float _finalScaleTarget;
    private Color _baseColor;
    private float _timer;
    private float _totalLifetime;
    private bool _isFadingOut;

    /// <summary>
    /// 由 DamageNumberService 调用初始化。
    /// </summary>
    public void Init(int value, DamageNumberType type)
    {
        _text = GetComponent<TextMeshPro>();
        if (_text == null)
        {
            Destroy(gameObject);
            return;
        }

        // 文本
        _text.text = type == DamageNumberType.Heal ? $"+{value}" : value.ToString();

        // 颜色
        _baseColor = type switch
        {
            DamageNumberType.EnemyDamage => enemyDamageColor,
            DamageNumberType.PlayerDamage => playerDamageColor,
            DamageNumberType.Heal => healColor,
            _ => Color.white
        };
        _text.color = _baseColor;

        // 随机弹出方向（向上的扇形范围）
        float angleDeg = Random.Range(angleMin, angleMax);
        float angle = angleDeg * Mathf.Deg2Rad;
        float speed = launchSpeed + Random.Range(-speedRandomOffset, speedRandomOffset);
        _velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed;

        // 字体旋转：按弹出角度偏离垂直方向的比例倾斜
        // angleDeg=90 → 正上方 → 旋转0°；偏离90°越多旋转越大
        float tiltDeg = (angleDeg - 90f) * rotationRatio;
        transform.rotation = Quaternion.Euler(0f, 0f, tiltDeg);

        // 随机缩放
        _finalScaleTarget = scaleTarget + Random.Range(-scaleRandomOffset, scaleRandomOffset);
        _currentScale = scaleStart;
        transform.localScale = Vector3.one * _currentScale;

        // 计时
        _timer = 0f;
        _totalLifetime = holdDuration + fadeOutDuration;
        _isFadingOut = false;
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        _timer += dt;

        // ── 运动：阻尼衰减 ──
        _velocity *= Mathf.Pow(dampingPerSecond, dt);
        transform.position += (Vector3)(_velocity * dt);

        // ── 缩放：快速弹到目标 ──
        if (_currentScale < _finalScaleTarget)
        {
            _currentScale = Mathf.MoveTowards(_currentScale, _finalScaleTarget, scaleSpeed * dt);
            transform.localScale = Vector3.one * _currentScale;
        }

        // ── Alpha ──
        float alpha;
        if (_timer >= holdDuration)
        {
            // 渐出阶段
            _isFadingOut = true;
            float fadeProgress = (_timer - holdDuration) / fadeOutDuration;
            alpha = Mathf.Lerp(1f, 0f, fadeProgress);
        }
        else
        {
            // 定格阶段：微弱闪烁
            float flash = 1f - flashAmplitude + flashAmplitude * Mathf.Sin(_timer * flashFrequency * Mathf.PI * 2f);
            alpha = flash;
        }

        _text.color = new Color(_baseColor.r, _baseColor.g, _baseColor.b, Mathf.Clamp01(alpha));

        // ── 销毁 ──
        if (_timer >= _totalLifetime)
        {
            Destroy(gameObject);
        }
    }
}
