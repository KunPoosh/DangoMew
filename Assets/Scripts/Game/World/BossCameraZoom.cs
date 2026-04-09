using System.Collections;
using UnityEngine;
using Unity.Cinemachine;

/// <summary>
/// Boss 战摄像头拉远效果。
/// 挂载在 _Cameras 节点上，Boss 仇恨激活时平滑放大视野，结束后恢复。
/// 直接控制 Camera.orthographicSize，在 LateUpdate 中覆盖 Cinemachine 的输出。
/// Confiner2D 会自动根据当前 orthographicSize 计算视口内缩，边界约束依然生效。
///
/// 执行顺序 999，早于 DeathCameraEffect(1000)，确保死亡缩放可以覆盖 Boss 缩放。
/// </summary>
[DefaultExecutionOrder(999)]
public class BossCameraZoom : MonoBehaviour
{
    [Header("Cameras")]
    [SerializeField] private Camera mainCamera;
    [SerializeField] private Camera proxyCamera;

    [Header("Cinemachine VCams")]
    [Tooltip("主虚拟相机（CinemachineCamera）")]
    [SerializeField] private CinemachineCamera mainVCam;
    [Tooltip("代理虚拟相机（ProxyVCam，挂有 Confiner2D）")]
    [SerializeField] private CinemachineCamera proxyVCam;
    [Tooltip("ProxyVCam 上的 Confiner2D（尺寸变化时需要刷新边界缓存）")]
    [SerializeField] private CinemachineConfiner2D confiner;

    [Header("Settings")]
    [Tooltip("默认正交大小")]
    [SerializeField] private float normalSize = 6f;
    [Tooltip("Boss 战正交大小")]
    [SerializeField] private float bossZoomSize = 8f;
    [Tooltip("缩放过渡时长（秒）")]
    [SerializeField] private float zoomDuration = 1f;

    private float _targetSize;
    private bool _isActive;
    private Coroutine _zoomCoroutine;
    private float _lastConfinerSize;

    private void Start()
    {
        _targetSize = normalSize;
        _lastConfinerSize = normalSize;
    }

    private void LateUpdate()
    {
        if (_isActive)
            ApplySize(_targetSize);
    }

    /// <summary>
    /// Boss 仇恨激活时调用，平滑拉远摄像头。
    /// </summary>
    public void Activate()
    {
        _isActive = true;
        StartZoomTransition(normalSize, bossZoomSize);
    }

    /// <summary>
    /// Boss 战结束时调用，平滑恢复默认视野。
    /// </summary>
    public void Deactivate()
    {
        StartZoomTransition(_targetSize, normalSize);
    }

    /// <summary>
    /// 立即重置到默认状态（不播过渡动画），用于场景切换等场景。
    /// </summary>
    public void ResetImmediate()
    {
        if (_zoomCoroutine != null)
        {
            StopCoroutine(_zoomCoroutine);
            _zoomCoroutine = null;
        }

        _targetSize = normalSize;
        _isActive = false;
        _lastConfinerSize = -1f; // 强制下次 ApplySize 刷新缓存
        ApplySize(normalSize);
    }

    private void StartZoomTransition(float from, float to)
    {
        if (_zoomCoroutine != null)
            StopCoroutine(_zoomCoroutine);
        _zoomCoroutine = StartCoroutine(ZoomRoutine(from, to));
    }

    private IEnumerator ZoomRoutine(float from, float to)
    {
        float elapsed = 0f;

        while (elapsed < zoomDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / zoomDuration);
            // SmoothStep 缓动
            float smoothT = t * t * (3f - 2f * t);
            _targetSize = Mathf.Lerp(from, to, smoothT);
            yield return null;
        }

        _targetSize = to;
        _zoomCoroutine = null;

        // 恢复到 normalSize 后释放控制权
        if (Mathf.Approximately(to, normalSize))
            _isActive = false;
    }

    /// <summary>
    /// Confiner 缓存刷新的尺寸变化阈值。
    /// 避免每帧重建缓存，只在尺寸变化足够大时刷新。
    /// </summary>
    private const float ConfinerInvalidateThreshold = 0.3f;

    private void ApplySize(float size)
    {
        // 更新物理 Camera
        if (mainCamera != null)
            mainCamera.orthographicSize = size;
        if (proxyCamera != null)
            proxyCamera.orthographicSize = size;

        // 更新 CinemachineCamera Lens，使 Confiner2D 按新视野计算边界内缩
        ApplyVCamLens(mainVCam, size);
        ApplyVCamLens(proxyVCam, size);

        // 仅在尺寸变化超过阈值时刷新 Confiner2D 缓存（重建缓存开销较大）
        if (confiner != null && Mathf.Abs(size - _lastConfinerSize) >= ConfinerInvalidateThreshold)
        {
            confiner.InvalidateBoundingShapeCache();
            _lastConfinerSize = size;
        }
    }

    private static void ApplyVCamLens(CinemachineCamera vcam, float size)
    {
        if (vcam == null) return;
        var lens = vcam.Lens;
        lens.OrthographicSize = size;
        vcam.Lens = lens;
    }
}
