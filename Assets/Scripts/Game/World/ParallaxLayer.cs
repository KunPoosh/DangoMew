using UnityEngine;

/// <summary>
/// 视差滚动层。挂载在视觉层根节点上，根据摄像头位移产生景深效果。
/// 以手动指定的房间中心点为参照，按 parallaxFactor 比率跟随摄像头偏移。
/// X/Y 轴可独立配置：0 = 与世界同步，0.5 = 半速背景，1 = 固定在屏幕上，负值 = 前景反向。
/// </summary>
public class ParallaxLayer : MonoBehaviour
{
    [Tooltip("X/Y 轴的视差因子。0=与世界同步, 0.5=半速背景, 1=固定屏幕, 负值=前景反向")]
    [SerializeField] private Vector2 parallaxFactor;

    [Tooltip("参考摄像头（推荐 CameraProxy，避免主摄像头阻尼造成抖动）")]
    [SerializeField] private Transform referenceCamera;

    [Tooltip("房间视差中心点（在房间中放置空对象作为中心标记并拖入）")]
    [SerializeField] private Transform roomCenter;

    private Vector3 _origin;
    private Vector3 _roomCenter;

    private void Start()
    {
        _origin = transform.position;
        _roomCenter = roomCenter != null ? roomCenter.position : _origin;
    }

    private void LateUpdate()
    {
        if (referenceCamera == null) return;

        Vector3 camPos = referenceCamera.position;
        float dx = (camPos.x - _roomCenter.x) * parallaxFactor.x;
        float dy = (camPos.y - _roomCenter.y) * parallaxFactor.y;

        transform.position = new Vector3(_origin.x + dx, _origin.y + dy, _origin.z);
    }
}
