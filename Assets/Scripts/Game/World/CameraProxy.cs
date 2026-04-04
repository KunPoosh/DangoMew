using UnityEngine;
using Unity.Cinemachine;

/// <summary>
/// 摄像机代理。自身挂载 Camera + CinemachineBrain，由独立的 ProxyVCam
/// (CinemachineCamera + CinemachineConfiner2D) 驱动位置，始终处于房间边界内的合法位置。
/// 主 CinemachineCamera 追踪本对象实现平滑跟随，房间切换时主摄像头无感知地过渡。
/// 每帧同步主摄像头的宽高比，确保 Confiner2D 计算的视口内缩与实际渲染一致。
/// </summary>
public class CameraProxy : MonoBehaviour
{
    [SerializeField] private CinemachineConfiner2D confiner;
    [SerializeField] private Camera mainCamera;

    private Camera _proxyCamera;

    private void Awake()
    {
        _proxyCamera = GetComponent<Camera>();
    }

    private void LateUpdate()
    {
        if (_proxyCamera != null && mainCamera != null)
            _proxyCamera.aspect = mainCamera.aspect;
    }

    public void SetBoundary(Collider2D boundary)
    {
        if (confiner == null) return;

        confiner.BoundingShape2D = boundary;
        confiner.InvalidateBoundingShapeCache();
    }
}
