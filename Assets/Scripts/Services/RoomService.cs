using System;

/// <summary>
/// 房间状态服务（Game 场景级）。
/// 提供当前房间信息的 DI 访问点，供背包、存档等系统注入使用。
/// 由 RoomManager 驱动更新，其他系统只读不写。
/// </summary>
public class RoomService
{
    /// <summary>当前玩家所在的房间。</summary>
    public RoomController CurrentRoom { get; private set; }

    /// <summary>当前房间的序列化标识（用于存档）。</summary>
    public string CurrentRoomId => CurrentRoom != null ? CurrentRoom.RoomId : string.Empty;

    /// <summary>房间切换后触发，参数为新的当前房间。</summary>
    public event Action<RoomController> OnRoomChanged;

    /// <summary>
    /// 由 RoomManager 调用，更新当前房间并触发事件。
    /// 其他系统不应直接调用此方法。
    /// </summary>
    public void SetCurrentRoom(RoomController room)
    {
        if (room == CurrentRoom) return;
        CurrentRoom = room;
        OnRoomChanged?.Invoke(room);
    }
}
