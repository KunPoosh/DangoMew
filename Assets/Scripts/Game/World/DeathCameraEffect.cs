using System.Collections;
using UnityEngine;
using Unity.Cinemachine;
using VContainer;

/// <summary>
/// 死亡时摄像机效果：Lens 缩放 + 场景重载后强制 Confiner 重建。
/// 挂载在 _Cameras 节点上。
///
/// 核心策略：
/// - Lens 缩放：直接控制 Camera.orthographicSize，在 LateUpdate 中覆盖 Cinemachine 的输出。
/// - Confiner：场景重载后 toggle ProxyVCam 的 CinemachineCamera 组件，
///   强制其重新注册到 Brain 并重新评估 Confiner2D。
/// </summary>
[DefaultExecutionOrder(1000)] // 确保 LateUpdate 在 CinemachineBrain 之后执行
public class DeathCameraEffect : MonoBehaviour
{
    [Header("VCams")]
    [SerializeField] private CinemachineCamera mainVCam;
    [SerializeField] private CinemachineCamera proxyVCam;
    [Tooltip("ProxyVCam 上的 Confiner2D（尺寸变化时需要刷新边界缓存）")]
    [SerializeField] private CinemachineConfiner2D confiner;

    [Header("Cameras")]
    [SerializeField] private Camera mainCamera;
    [SerializeField] private Camera proxyCamera;

    [Header("Settings")]
    [SerializeField] private float normalSize = 6f;
    [SerializeField] private float deathZoomSize = 3f;

    private DeathSequenceService _deathSequence;
    private Coroutine _lensCoroutine;

    /// <summary>当前目标 orthoSize，由协程每帧更新，LateUpdate 写入 Camera。</summary>
    private float _targetSize;
    private bool _isControlling;
    private float _lastConfinerSize;

    [Inject]
    public void Construct(DeathSequenceService deathSequence)
    {
        _deathSequence = deathSequence;
    }

    private void Start()
    {
        _targetSize = normalSize;
        _lastConfinerSize = normalSize;

        if (_deathSequence == null) return;

        _deathSequence.OnPhaseChanged += HandlePhaseChanged;

        // 场景重载后检查当前阶段
        var phase = _deathSequence.CurrentPhase;
        if (phase == DeathPhase.Reloading || phase == DeathPhase.FadeIn)
        {
            _targetSize = deathZoomSize;
            _isControlling = true;
            ApplySizeToCamera(_targetSize);

            // 强制 ProxyVCam 重新注册到 Brain，修复 Confiner 不生效问题
            ForceResetVCam();
        }
    }

    private void OnDestroy()
    {
        if (_deathSequence != null)
            _deathSequence.OnPhaseChanged -= HandlePhaseChanged;
    }

    private void LateUpdate()
    {
        // 在 Cinemachine Brain 之后运行，覆盖其 Camera.orthographicSize 输出
        if (_isControlling)
            ApplySizeToCamera(_targetSize);
    }

    private void HandlePhaseChanged(DeathPhase phase)
    {
        switch (phase)
        {
            case DeathPhase.Dying:
                _isControlling = true;
                StartLensTransition(normalSize, deathZoomSize, _deathSequence.DyingDuration);
                break;

            case DeathPhase.FadeIn:
                _isControlling = true;
                StartLensTransition(deathZoomSize, normalSize, _deathSequence.FadeInDuration);
                break;

            case DeathPhase.None:
                _isControlling = false;
                break;
        }
    }

    private void StartLensTransition(float from, float to, float duration)
    {
        if (_lensCoroutine != null)
            StopCoroutine(_lensCoroutine);
        _lensCoroutine = StartCoroutine(LensTransitionRoutine(from, to, duration));
    }

    private IEnumerator LensTransitionRoutine(float from, float to, float duration)
    {
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float smoothT = t * t * (3f - 2f * t);
            _targetSize = Mathf.Lerp(from, to, smoothT);
            yield return null;
        }

        _targetSize = to;
        _lensCoroutine = null;
    }

    /// <summary>
    /// Confiner 缓存刷新的尺寸变化阈值。
    /// 避免每帧重建缓存，只在尺寸变化足够大时刷新。
    /// </summary>
    private const float ConfinerInvalidateThreshold = 0.3f;

    private void ApplySizeToCamera(float size)
    {
        if (mainCamera != null)
            mainCamera.orthographicSize = size;
        if (proxyCamera != null)
            proxyCamera.orthographicSize = size;

        // 同步 VCam Lens，使 Confiner2D 按当前视野计算边界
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

    /// <summary>
    /// 强制 ProxyVCam 重新注册到 CinemachineBrain。
    /// 场景重载后 Brain 可能未正确连接 VCam，导致 Confiner2D 不被评估。
    /// Toggle 组件触发 OnDisable→OnEnable 重新走注册流程。
    /// </summary>
    private void ForceResetVCam()
    {
        if (proxyVCam != null)
        {
            proxyVCam.enabled = false;
            proxyVCam.enabled = true;
        }
    }
}
