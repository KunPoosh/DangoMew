using UnityEngine;

/// <summary>
/// 房间入口触发器，挂载在房间的入口处。
/// 玩家进入时通知 RoomManager 切换到本门所属的房间。
/// </summary>
public class RoomDoor : MonoBehaviour
{
    [Tooltip("本门所属的房间")]
    [SerializeField] private RoomController room;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (room == null) return;
        if (!other.TryGetComponent<PlayerController>(out _)) return;

        RoomManager.Instance?.SwitchRoom(room);
    }
}
