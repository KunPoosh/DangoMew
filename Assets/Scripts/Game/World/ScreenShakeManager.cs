using UnityEngine;

/// <summary>
/// 全局屏幕震动管理器。
/// 挂载在 _Cameras 节点上，通过静态 Instance 全局调用。
/// 在 LateUpdate 中对主摄像头施加随机位移偏移，每帧线性衰减。
///
/// 执行顺序 1001，在 Cinemachine / DeathCameraEffect 之后执行，
/// 确保震动偏移叠加在最终摄像头位置之上。
///
/// 多次调用自动合并：取当前剩余震幅与新震幅的最大值。
/// </summary>
[DefaultExecutionOrder(1001)]
public class ScreenShakeManager : MonoBehaviour
{
    public static ScreenShakeManager Instance { get; private set; }

    [Header("Target")]
    [Tooltip("震动作用的摄像头 Transform（通常为 Main Camera）")]
    [SerializeField] private Transform cameraTransform;

    private float _currentIntensity;
    private float _maxIntensity;
    private float _duration;
    private float _elapsed;
    private bool _isShaking;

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
    /// 触发屏幕震动。
    /// </summary>
    /// <param name="intensity">震动幅度（世界单位）</param>
    /// <param name="duration">震动持续时间（秒）</param>
    public void Shake(float intensity, float duration)
    {
        if (intensity <= 0f || duration <= 0f) return;

        // 合并策略：取当前剩余震幅与新震幅的最大值，时长取最长
        _maxIntensity = Mathf.Max(_maxIntensity, intensity);
        _currentIntensity = _maxIntensity;

        float remaining = _isShaking ? _duration - _elapsed : 0f;
        _duration = Mathf.Max(remaining, duration);
        _elapsed = 0f;
        _isShaking = true;
    }

    private void LateUpdate()
    {
        if (!_isShaking || cameraTransform == null) return;

        _elapsed += Time.deltaTime;

        if (_elapsed >= _duration)
        {
            _isShaking = false;
            _currentIntensity = 0f;
            _maxIntensity = 0f;
            return;
        }

        // 线性衰减
        float t = 1f - (_elapsed / _duration);
        float intensity = _currentIntensity * t;

        // 随机偏移
        Vector2 offset = Random.insideUnitCircle * intensity;
        cameraTransform.localPosition += new Vector3(offset.x, offset.y, 0f);
    }
}
