using UnityEngine;

/// <summary>
/// 摄像机代理目标。瞬时追踪玩家位置，同时被房间边界约束（考虑视口尺寸）。
/// CinemachineCamera 的 Follow 目标设为本对象，由 Follow Damping 提供平滑感。
/// 房间切换时仅更新边界引用，代理瞬移到新合法位置，主摄像机平滑追过来。
/// </summary>
[DefaultExecutionOrder(-50)]
public class CameraProxy : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private Camera mainCamera;

    private Collider2D _boundary;

    public void SetTarget(Transform t) => target = t;

    public void SetBoundary(Collider2D boundary)
    {
        _boundary = boundary;
    }

    private void LateUpdate()
    {
        if (target == null) return;

        Vector3 pos = target.position;

        if (_boundary != null && mainCamera != null)
        {
            Bounds bounds = _boundary.bounds;
            float halfH = mainCamera.orthographicSize;
            float halfW = halfH * mainCamera.aspect;

            float minX = bounds.min.x + halfW;
            float maxX = bounds.max.x - halfW;
            float minY = bounds.min.y + halfH;
            float maxY = bounds.max.y - halfH;

            pos.x = minX > maxX ? bounds.center.x : Mathf.Clamp(pos.x, minX, maxX);
            pos.y = minY > maxY ? bounds.center.y : Mathf.Clamp(pos.y, minY, maxY);
        }

        pos.z = transform.position.z;
        transform.position = pos;
    }
}
