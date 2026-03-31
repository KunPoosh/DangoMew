using UnityEngine;

/// <summary>
/// 房间过渡速度门。
/// 当玩家进入触发器时，按配置方向施加速度推送。
/// 主要用于垂直过渡（从下往上跳时给予向上速度加成）。
/// 水平过渡不需要此组件（pushVelocity 为零时不做任何操作）。
/// 房间切换由 RoomManager 的区域检测驱动，不再由门触发。
/// </summary>
public class RoomDoor : MonoBehaviour
{
    [Tooltip("穿过门时施加的速度（Vector2.zero = 不施加）")]
    [SerializeField] private Vector2 pushVelocity;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (pushVelocity == Vector2.zero) return;
        if (!other.TryGetComponent<PlayerController>(out var player)) return;

        Vector2 vel = player.GetVelocity();

        if (pushVelocity.y > 0 && vel.y < 0.1f) return;

        if (Mathf.Abs(pushVelocity.y) > 0.01f)
            vel.y = Mathf.Max(vel.y, pushVelocity.y);

        player.SetVelocity(vel);
    }
}
