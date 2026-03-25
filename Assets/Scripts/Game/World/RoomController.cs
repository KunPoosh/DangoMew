using UnityEngine;

/// <summary>
/// 房间控制器，挂载在每个房间根节点上。
/// 持有该房间的摄像机边界碰撞体引用，供 RoomManager 读取。
/// </summary>
public class RoomController : MonoBehaviour
{
    [SerializeField] private Collider2D cameraBound;

    public Collider2D CameraBound => cameraBound;
}
