using UnityEngine;

/// <summary>
/// 房间管理器，场景级单例。
/// 管理当前活动房间，切换时更新 CameraProxy 的边界引用。
/// </summary>
public class RoomManager : MonoBehaviour
{
    public static RoomManager Instance { get; private set; }

    [SerializeField] private CameraProxy cameraProxy;
    [SerializeField] private RoomController initialRoom;
    [SerializeField] private float switchCooldown = 0.5f;

    public RoomController CurrentRoom { get; private set; }

    private float _lastSwitchTime = -999f;

    private void Awake()
    {
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void Start()
    {
        if (initialRoom != null)
            SwitchRoom(initialRoom);
    }

    public void SwitchRoom(RoomController room)
    {
        if (room == null || room == CurrentRoom) return;
        if (Time.time - _lastSwitchTime < switchCooldown) return;

        _lastSwitchTime = Time.time;
        CurrentRoom = room;

        if (cameraProxy != null && room.CameraBound != null)
            cameraProxy.SetBoundary(room.CameraBound);
    }
}
