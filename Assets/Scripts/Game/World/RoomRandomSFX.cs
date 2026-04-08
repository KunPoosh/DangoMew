using System;
using UnityEngine;

/// <summary>
/// 房间随机环境音效。
/// 挂载在 Room 根节点上，处于当前房间时以随机间隔在预设点位播放空间化音效。
/// </summary>
[RequireComponent(typeof(RoomController))]
public class RoomRandomSFX : MonoBehaviour
{
    [Header("Default SFX Pool (点位未配置专属音效时使用)")]
    [SerializeField] private SFXClipEntry[] defaultClips;

    [Header("Spawn Points")]
    [Tooltip("从子对象中拖入预留的音效播放点位。每个点位可挂 RoomSFXPoint 组件指定专属音效。")]
    [SerializeField] private Transform[] spawnPoints;

    [Header("Timing")]
    [SerializeField] private float minInterval = 3f;
    [SerializeField] private float maxInterval = 8f;

    [Header("Spatial")]
    [Tooltip("音高随机偏移范围")]
    [SerializeField] private float pitchVariation = 0.05f;

    private RoomController _room;
    private bool _isCurrentRoom;
    private float _timer;
    private float _nextInterval;

    private void Awake()
    {
        _room = GetComponent<RoomController>();
    }

    private void OnEnable()
    {
        var service = FindRoomService();
        if (service != null)
            service.OnRoomChanged += OnRoomChanged;
    }

    private void OnDisable()
    {
        var service = FindRoomService();
        if (service != null)
            service.OnRoomChanged -= OnRoomChanged;

        _isCurrentRoom = false;
    }

    private void OnRoomChanged(RoomController newRoom)
    {
        bool wasCurrent = _isCurrentRoom;
        _isCurrentRoom = newRoom == _room;

        // 刚进入房间时重新开始计时
        if (_isCurrentRoom && !wasCurrent)
        {
            _timer = 0f;
            ScheduleNext();
        }
    }

    private void Update()
    {
        if (!_isCurrentRoom) return;
        if (spawnPoints == null || spawnPoints.Length == 0) return;
        if (AudioService.Instance == null) return;

        _timer += Time.deltaTime;

        if (_timer < _nextInterval) return;

        PlayRandomSFX();
        _timer = 0f;
        ScheduleNext();
    }

    private void PlayRandomSFX()
    {
        // 随机选点位
        int pointIndex = UnityEngine.Random.Range(0, spawnPoints.Length);
        Transform point = spawnPoints[pointIndex];
        if (point == null) return;

        // 点位专属音效 > 默认音效池
        SFXClipEntry entry;
        var pointOverride = point.GetComponent<RoomSFXPoint>();

        if (pointOverride != null && pointOverride.HasClips)
            entry = pointOverride.GetRandomClip();
        else if (defaultClips != null && defaultClips.Length > 0)
            entry = defaultClips[UnityEngine.Random.Range(0, defaultClips.Length)];
        else
            return;

        if (entry.clip == null) return;

        AudioService.Instance.PlaySFXAtPosition(
            entry.clip,
            entry.volume,
            point.position,
            pitchVariation: pitchVariation
        );
    }

    private void ScheduleNext()
    {
        _nextInterval = UnityEngine.Random.Range(minInterval, maxInterval);
    }

    private RoomService FindRoomService()
    {
        var manager = RoomManager.Instance;
        return manager != null ? manager.RoomService : null;
    }
}
