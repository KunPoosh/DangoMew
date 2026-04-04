using System.Collections.Generic;
using UnityEngine;
using VContainer;

/// <summary>
/// 房间管理器，场景级单例。
/// 每帧检测玩家位置所在的房间区域（基于 clipRect + 扩展边距），
/// 当玩家仅处于一个房间区域时自动切换。
/// 切换时更新 CameraProxy 边界，激活/停用房间（当前 + 邻接），
/// 并同步 RoomService 供其他系统通过 DI 获取当前房间状态。
/// </summary>
public class RoomManager : MonoBehaviour
{
    public static RoomManager Instance { get; private set; }

    [SerializeField] private CameraProxy cameraProxy;
    [SerializeField] private RoomController initialRoom;

    [Tooltip("clipRect 向外扩展的检测边距（单位：世界坐标）")]
    [SerializeField] private float detectionMargin = 2f;

    [Tooltip("场景中所有房间的引用（用于初始化时停用非活跃房间）")]
    [SerializeField] private RoomController[] allRooms;

    public RoomController CurrentRoom { get; private set; }

    /// <summary>只读访问 RoomService，供 RoomAmbience 等组件订阅房间切换事件。</summary>
    public RoomService RoomService => _roomService;

    private RoomService _roomService;
    private SaveService _saveService;
    private Transform _playerTransform;

    private readonly HashSet<RoomController> _activeRooms = new();

    private DeathSequenceService _deathSequence;

    [Inject]
    public void Construct(RoomService roomService, PlayerController playerController,
        SaveService saveService, DeathSequenceService deathSequence)
    {
        _roomService = roomService;
        _playerTransform = playerController != null ? playerController.transform : null;
        _saveService = saveService;
        _deathSequence = deathSequence;
    }

    private void Awake()
    {
        Instance = this;
    }

    private void OnDestroy()
    {
        if (_deathSequence != null)
            _deathSequence.OnPhaseChanged -= HandleDeathPhase;

        _saveService?.StopPlaySession();

        if (Instance == this)
            Instance = null;
    }

    private void HandleDeathPhase(DeathPhase phase)
    {
        if (phase != DeathPhase.FadeIn) return;

        // 死亡重载后 Cinemachine 需要经过完整初始化周期，
        // FadeIn 时距场景加载已过数帧，此时重新设置边界一定生效。
        if (CurrentRoom != null && cameraProxy != null && CurrentRoom.CameraBound != null)
        {
            Debug.Log($"[RoomManager] FadeIn: re-applying camera boundary for room={CurrentRoom.RoomId}, frame={Time.frameCount}");
            cameraProxy.SetBoundary(CurrentRoom.CameraBound);
        }
    }

    private void Start()
    {
        var worldData = _saveService?.ConsumePendingLoad();
        if (worldData != null)
        {
            if (!SwitchToRoomById(worldData.roomId))
                SwitchRoom(initialRoom);

            if (_playerTransform != null)
                _playerTransform.position = new Vector3(worldData.posX, worldData.posY, 0f);

            Debug.Log($"[RoomManager] 读档完成: room={worldData.roomId}, pos=({worldData.posX}, {worldData.posY})");
        }
        else
        {
            if (initialRoom != null)
                SwitchRoom(initialRoom);
        }

        _saveService?.StartPlaySession();

        if (_deathSequence != null)
            _deathSequence.OnPhaseChanged += HandleDeathPhase;
    }

    private void Update()
    {
        if (_playerTransform == null) return;

        Vector2 pos = _playerTransform.position;

        RoomController sole = null;
        int count = 0;

        foreach (var room in _activeRooms)
        {
            if (room == null) continue;
            if (Expand(room.ClipRect, detectionMargin).Contains(pos))
            {
                sole = room;
                count++;
            }
        }

        if (count == 1 && sole != CurrentRoom)
            SwitchRoom(sole);
    }

    /// <summary>
    /// 通过 roomId 查找并切换到指定房间（供存档读取时调用）。
    /// </summary>
    public bool SwitchToRoomById(string roomId)
    {
        if (string.IsNullOrEmpty(roomId)) return false;

        foreach (var room in allRooms)
        {
            if (room != null && room.RoomId == roomId)
            {
                SwitchRoom(room);
                return true;
            }
        }
        return false;
    }

    public void SwitchRoom(RoomController room)
    {
        if (room == null || room == CurrentRoom) return;

        CurrentRoom = room;

        UpdateActiveRooms(room);

        if (cameraProxy != null && room.CameraBound != null)
            cameraProxy.SetBoundary(room.CameraBound);

        RefreshAllClipTargets();

        _roomService?.SetCurrentRoom(room);
    }

    /// <summary>
    /// 计算新的活跃房间集合（当前 + 邻接），做差集激活/停用。
    /// </summary>
    private void UpdateActiveRooms(RoomController current)
    {
        var newActive = new HashSet<RoomController> { current };
        foreach (var adj in current.AdjacentRooms)
        {
            if (adj != null)
                newActive.Add(adj);
        }

        foreach (var room in _activeRooms)
        {
            if (room != null && !newActive.Contains(room))
                room.gameObject.SetActive(false);
        }

        foreach (var room in newActive)
        {
            if (room != null && !room.gameObject.activeSelf)
                room.gameObject.SetActive(true);
        }

        foreach (var room in allRooms)
        {
            if (room != null && !newActive.Contains(room) && room.gameObject.activeSelf)
                room.gameObject.SetActive(false);
        }

        _activeRooms.Clear();
        foreach (var room in newActive)
            _activeRooms.Add(room);
    }

    /// <summary>
    /// 刷新所有活跃房间中的 RoomClipTarget。
    /// </summary>
    private void RefreshAllClipTargets()
    {
        foreach (var room in _activeRooms)
        {
            if (room == null) continue;
            var targets = room.GetComponentsInChildren<RoomClipTarget>(true);
            foreach (var target in targets)
                target.RefreshClip();
        }
    }

    private static Rect Expand(Rect r, float m)
        => new(r.x - m, r.y - m, r.width + 2 * m, r.height + 2 * m);
}
