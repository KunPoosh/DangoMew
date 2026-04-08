using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 音频系统的MonoBehaviour载体。
/// 由AudioService在运行时创建，挂载AudioSource并处理协程。
/// </summary>
public class AudioManagerBehaviour : MonoBehaviour
{
    private const int SFXPoolSize = 8;
    private const float DefaultFadeDuration = 0.8f;

    [Header("Spatial SFX")]
    [Tooltip("此距离内音量不衰减")]
    [SerializeField] private float spatialMinDistance = 5f;
    [Tooltip("超过此距离音量为0")]
    [SerializeField] private float spatialMaxDistance = 25f;
    [Tooltip("水平偏移达到此值时声像完全偏向一侧")]
    [SerializeField] private float panMaxOffset = 12f;

    private AudioSource _musicSource;
    private AudioSource _cvSource;
    private AudioSource[] _sfxSources;

    // SFX并发限流：跟踪每个clip在当前帧的播放次数
    private readonly Dictionary<AudioClip, SFXFrameTracker> _sfxTrackers = new();
    private int _lastTrackerFrame = -1;

    private Coroutine _fadeCoroutine;

    // 通道音量 (由AudioService设置)
    public float MusicVolume { get; set; } = 1f;
    public float SFXVolume { get; set; } = 1f;
    public float CVVolume { get; set; } = 1f;

    // 当前播放中的BGM条目音量
    private float _currentMusicEntryVolume = 1f;

    public void Initialize()
    {
        // Music AudioSource
        _musicSource = gameObject.AddComponent<AudioSource>();
        _musicSource.playOnAwake = false;
        _musicSource.loop = true;
        _musicSource.spatialBlend = 0f;

        // CV AudioSource
        _cvSource = gameObject.AddComponent<AudioSource>();
        _cvSource.playOnAwake = false;
        _cvSource.loop = false;
        _cvSource.spatialBlend = 0f;

        // SFX AudioSource Pool
        _sfxSources = new AudioSource[SFXPoolSize];
        for (int i = 0; i < SFXPoolSize; i++)
        {
            _sfxSources[i] = gameObject.AddComponent<AudioSource>();
            _sfxSources[i].playOnAwake = false;
            _sfxSources[i].loop = false;
            _sfxSources[i].spatialBlend = 0f;
        }
    }

    // ── BGM ──

    public void PlayMusic(AudioClip clip, float entryVolume, bool loop, bool fade)
    {
        if (_fadeCoroutine != null)
        {
            StopCoroutine(_fadeCoroutine);
            _fadeCoroutine = null;
        }

        if (fade && _musicSource.isPlaying)
            _fadeCoroutine = StartCoroutine(CrossFadeMusic(clip, entryVolume, loop));
        else
            SetMusic(clip, entryVolume, loop);
    }

    public void StopMusic(bool fade)
    {
        if (_fadeCoroutine != null)
        {
            StopCoroutine(_fadeCoroutine);
            _fadeCoroutine = null;
        }

        if (fade && _musicSource.isPlaying)
            _fadeCoroutine = StartCoroutine(FadeOutMusic());
        else
            _musicSource.Stop();
    }

    private void SetMusic(AudioClip clip, float entryVolume, bool loop)
    {
        _currentMusicEntryVolume = entryVolume;
        _musicSource.clip = clip;
        _musicSource.loop = loop;
        _musicSource.volume = entryVolume * MusicVolume;
        _musicSource.Play();
    }

    private IEnumerator CrossFadeMusic(AudioClip newClip, float newEntryVolume, bool loop)
    {
        float startVolume = _musicSource.volume;

        // Fade out
        float t = 0f;
        while (t < DefaultFadeDuration)
        {
            t += Time.unscaledDeltaTime;
            _musicSource.volume = Mathf.Lerp(startVolume, 0f, t / DefaultFadeDuration);
            yield return null;
        }

        // Switch
        SetMusic(newClip, newEntryVolume, loop);
        _musicSource.volume = 0f;

        // Fade in
        float targetVolume = newEntryVolume * MusicVolume;
        t = 0f;
        while (t < DefaultFadeDuration)
        {
            t += Time.unscaledDeltaTime;
            _musicSource.volume = Mathf.Lerp(0f, targetVolume, t / DefaultFadeDuration);
            yield return null;
        }

        _musicSource.volume = targetVolume;
        _fadeCoroutine = null;
    }

    private IEnumerator FadeOutMusic()
    {
        float startVolume = _musicSource.volume;
        float t = 0f;
        while (t < DefaultFadeDuration)
        {
            t += Time.unscaledDeltaTime;
            _musicSource.volume = Mathf.Lerp(startVolume, 0f, t / DefaultFadeDuration);
            yield return null;
        }

        _musicSource.Stop();
        _musicSource.volume = 0f;
        _fadeCoroutine = null;
    }

    // ── SFX ──

    public void PlaySFX(AudioClip clip, float entryVolume, int maxConcurrent, float pitchVariation)
    {
        // 每帧重置并发计数
        if (Time.frameCount != _lastTrackerFrame)
        {
            _sfxTrackers.Clear();
            _lastTrackerFrame = Time.frameCount;
        }

        // 检查同帧并发限制
        if (!_sfxTrackers.TryGetValue(clip, out var tracker))
        {
            tracker = new SFXFrameTracker();
            _sfxTrackers[clip] = tracker;
        }

        if (tracker.count >= maxConcurrent)
            return;

        // 找空闲AudioSource
        var source = GetAvailableSFXSource();
        if (source == null) return;

        // 音量衰减：第1次100%，第2次70%，第3次50%
        float concurrentScale = tracker.count switch
        {
            0 => 1f,
            1 => 0.7f,
            _ => 0.5f
        };

        source.clip = clip;
        source.volume = entryVolume * SFXVolume * concurrentScale;
        source.pitch = 1f + Random.Range(-pitchVariation, pitchVariation);
        source.panStereo = 0f;
        source.Play();

        tracker.count++;
    }

    /// <summary>
    /// 带空间位置的SFX播放。根据与摄像机的距离衰减音量，根据水平偏移计算左右声像。
    /// </summary>
    public void PlaySFXAtPosition(AudioClip clip, float entryVolume, int maxConcurrent, float pitchVariation, Vector3 position)
    {
        var cam = Camera.main;
        if (cam == null)
        {
            // 无摄像机时回退为普通2D播放
            PlaySFX(clip, entryVolume, maxConcurrent, pitchVariation);
            return;
        }

        Vector3 camPos = cam.transform.position;
        float distance = Vector2.Distance(new Vector2(position.x, position.y), new Vector2(camPos.x, camPos.y));

        // 距离衰减：minDistance内=1，maxDistance外=0，之间线性
        float distanceAtten = 1f - Mathf.Clamp01((distance - spatialMinDistance) / (spatialMaxDistance - spatialMinDistance));
        if (distanceAtten <= 0f) return; // 太远，不播放

        // 左右声像：水平偏移映射到 -1~1
        float horizontalOffset = position.x - camPos.x;
        float pan = Mathf.Clamp(horizontalOffset / panMaxOffset, -1f, 1f);

        // 复用并发限流逻辑
        if (Time.frameCount != _lastTrackerFrame)
        {
            _sfxTrackers.Clear();
            _lastTrackerFrame = Time.frameCount;
        }

        if (!_sfxTrackers.TryGetValue(clip, out var tracker))
        {
            tracker = new SFXFrameTracker();
            _sfxTrackers[clip] = tracker;
        }

        if (tracker.count >= maxConcurrent)
            return;

        var source = GetAvailableSFXSource();
        if (source == null) return;

        float concurrentScale = tracker.count switch
        {
            0 => 1f,
            1 => 0.7f,
            _ => 0.5f
        };

        source.clip = clip;
        source.volume = entryVolume * SFXVolume * concurrentScale * distanceAtten;
        source.pitch = 1f + Random.Range(-pitchVariation, pitchVariation);
        source.panStereo = pan;
        source.Play();

        tracker.count++;
    }

    private AudioSource GetAvailableSFXSource()
    {
        // 优先找未播放的
        foreach (var s in _sfxSources)
            if (!s.isPlaying) return s;

        // 全满则找剩余时间最短的
        AudioSource oldest = _sfxSources[0];
        float minRemaining = float.MaxValue;
        foreach (var s in _sfxSources)
        {
            float remaining = s.clip != null ? s.clip.length - s.time : 0f;
            if (remaining < minRemaining)
            {
                minRemaining = remaining;
                oldest = s;
            }
        }

        return oldest;
    }

    // ── CV ──

    public void PlayCV(AudioClip clip, float entryVolume)
    {
        _cvSource.Stop();
        _cvSource.clip = clip;
        _cvSource.volume = entryVolume * CVVolume;
        _cvSource.Play();
    }

    public void StopCV()
    {
        _cvSource.Stop();
    }

    // ── 音量更新 ──

    public void UpdateMusicVolume()
    {
        if (_musicSource.isPlaying && _fadeCoroutine == null)
            _musicSource.volume = _currentMusicEntryVolume * MusicVolume;
    }

    public void UpdateCVVolume()
    {
        // CV音量实时更新（正在播放中的CV）
        if (_cvSource.isPlaying)
            _cvSource.volume = _currentMusicEntryVolume * CVVolume;
    }

    // ── 内部结构 ──

    private class SFXFrameTracker
    {
        public int count;
    }
}
