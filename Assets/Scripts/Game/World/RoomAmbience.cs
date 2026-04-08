using System.Collections;
using UnityEngine;

/// <summary>
/// 房间循环氛围音。
/// 挂载在 Room 根节点上，进入房间时淡入，离开时淡出。
/// 音量归属 Music 通道，跟随全局 MusicVolume。
/// </summary>
[RequireComponent(typeof(RoomController))]
public class RoomAmbience : MonoBehaviour
{
    [Header("Ambience")]
    [SerializeField] private AudioClip clip;
    [SerializeField, Range(0f, 1f)] private float baseVolume = 0.5f;

    [Header("Fade")]
    [SerializeField] private float fadeInDuration = 1.5f;
    [SerializeField] private float fadeOutDuration = 1.0f;

    private AudioSource _source;
    private RoomController _room;
    private Coroutine _fadeRoutine;
    private bool _isActive;

    private void Awake()
    {
        _room = GetComponent<RoomController>();

        _source = gameObject.AddComponent<AudioSource>();
        _source.clip = clip;
        _source.loop = true;
        _source.playOnAwake = false;
        _source.volume = 0f;
        _source.spatialBlend = 0f; // 2D，不需要空间化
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

        // 被停用时立即停止
        StopFade();
        if (_source != null && _source.isPlaying)
            _source.Stop();
        _isActive = false;
    }

    private void OnRoomChanged(RoomController newRoom)
    {
        if (newRoom == _room)
            FadeIn();
        else if (_isActive)
            FadeOut();
    }

    private void FadeIn()
    {
        if (clip == null) return;

        _isActive = true;
        StopFade();

        if (!_source.isPlaying)
        {
            _source.volume = 0f;
            _source.Play();
        }

        _fadeRoutine = StartCoroutine(FadeRoutine(_source.volume, GetTargetVolume(), fadeInDuration));
    }

    private void FadeOut()
    {
        StopFade();
        _fadeRoutine = StartCoroutine(FadeRoutine(_source.volume, 0f, fadeOutDuration));
    }

    private IEnumerator FadeRoutine(float from, float to, float duration)
    {
        if (duration <= 0f)
        {
            _source.volume = to;
        }
        else
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                _source.volume = Mathf.Lerp(from, to, elapsed / duration);
                yield return null;
            }
            _source.volume = to;
        }

        // 淡出完毕后停止播放，释放资源
        if (to <= 0f)
        {
            _source.Stop();
            _isActive = false;
        }

        _fadeRoutine = null;
    }

    private void Update()
    {
        // 实时跟随全局 Music 音量
        if (_isActive && _fadeRoutine == null)
            _source.volume = GetTargetVolume();
    }

    private float GetTargetVolume()
    {
        if (AudioService.Instance == null) return baseVolume;
        float globalMusic = AudioService.Instance.MusicVolume * AudioService.Instance.MasterVolume;
        return baseVolume * globalMusic;
    }

    private void StopFade()
    {
        if (_fadeRoutine != null)
        {
            StopCoroutine(_fadeRoutine);
            _fadeRoutine = null;
        }
    }

    private RoomService FindRoomService()
    {
        // RoomManager 持有 RoomService 的引用，通过它获取
        var manager = RoomManager.Instance;
        return manager != null ? manager.RoomService : null;
    }
}
