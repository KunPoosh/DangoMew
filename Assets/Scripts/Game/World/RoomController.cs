using UnityEngine;

/// <summary>
/// 房间控制器，挂载在每个房间根节点上。
/// 持有摄像机边界、邻接房间引用和视觉裁剪矩形。
/// </summary>
public class RoomController : MonoBehaviour
{
    [Tooltip("房间唯一标识（用于存档/读档时定位房间）")]
    [SerializeField] private string roomId;

    [SerializeField] private Collider2D cameraBound;

    [Header("Adjacency")]
    [Tooltip("与本房间相邻的房间（双向关系需两边都配置）")]
    [SerializeField] private RoomController[] adjacentRooms = System.Array.Empty<RoomController>();

    [Header("Audio")]
    [Tooltip("房间环境类型，决定播放哪首区域BGM")]
    [SerializeField] private RoomEnvironment environment = RoomEnvironment.None;

    [Header("Visual Clipping")]
    [Tooltip("裁剪矩形（世界坐标）：视差层中需要裁剪的对象只会在此矩形内渲染")]
    [SerializeField] private Rect clipRect;

    public string RoomId => roomId;
    public Collider2D CameraBound => cameraBound;
    public RoomController[] AdjacentRooms => adjacentRooms;
    public RoomEnvironment Environment => environment;
    public Rect ClipRect => clipRect;

    /// <summary>返回 clipRect 打包为 Vector4 (xMin, yMin, xMax, yMax) 供 Shader 使用。</summary>
    public Vector4 ClipRectVector4 =>
        new Vector4(clipRect.xMin, clipRect.yMin, clipRect.xMax, clipRect.yMax);

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        if (clipRect.width <= 0 || clipRect.height <= 0) return;

        Gizmos.color = new Color(0f, 1f, 0.5f, 0.8f);
        Vector3 center = new Vector3(clipRect.center.x, clipRect.center.y, 0f);
        Vector3 size = new Vector3(clipRect.width, clipRect.height, 0f);
        Gizmos.DrawWireCube(center, size);

        Gizmos.color = new Color(0f, 1f, 0.5f, 0.08f);
        Gizmos.DrawCube(center, size);
    }
#endif
}
