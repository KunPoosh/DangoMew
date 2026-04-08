using UnityEngine;

/// <summary>
/// 音频管理服务。
/// 统一管理BGM、SFX、CV三个通道的播放和音量控制。
/// 通过VContainer注入，在BootLifetimeScope中注册为Singleton。
/// </summary>
public class AudioService
{
    private readonly MusicLibrary _musicLibrary;
    private readonly SFXLibrary _sfxLibrary;
    private readonly CVLibrary _cvLibrary;
    private readonly AudioManagerBehaviour _behaviour;

    /// <summary>全局单例访问点，供动态生成的对象使用。</summary>
    public static AudioService Instance { get; private set; }

    private float _masterVolume = 1f;
    private float _musicVolume = 1f;
    private float _sfxVolume = 1f;
    private float _cvVolume = 1f;

    private string _currentMusicKey;

    public AudioService(MusicLibrary musicLibrary, SFXLibrary sfxLibrary, CVLibrary cvLibrary)
    {
        _musicLibrary = musicLibrary;
        _sfxLibrary = sfxLibrary;
        _cvLibrary = cvLibrary;

        Instance = this;

        // 创建运行时GameObject作为AudioSource载体
        var go = new GameObject("[AudioManager]");
        Object.DontDestroyOnLoad(go);
        _behaviour = go.AddComponent<AudioManagerBehaviour>();
        _behaviour.Initialize();
    }

    // ── Music ──

    public void PlayMusic(string key, bool fade = true)
    {
        if (key == _currentMusicKey) return;

        var entry = _musicLibrary.Find(key);
        if (entry == null)
        {
            Debug.LogWarning($"[AudioService] Music key not found: {key}");
            return;
        }

        _currentMusicKey = key;
        _behaviour.PlayMusic(entry.clip, entry.volume, entry.loop, fade);
    }

    public void StopMusic(bool fade = true)
    {
        _currentMusicKey = null;
        _behaviour.StopMusic(fade);
    }

    // ── SFX (Key) ──

    public void PlaySFX(string key)
    {
        var entry = _sfxLibrary.Find(key);
        if (entry == null)
        {
            Debug.LogWarning($"[AudioService] SFX key not found: {key}");
            return;
        }

        _behaviour.PlaySFX(entry.clip, entry.volume, entry.maxConcurrent, entry.pitchVariation);
    }

    // ── SFX (Direct Clip) ──

    /// <summary>
    /// 直接播放AudioClip音效，不经过Library查找。
    /// 适用于Prefab上直接引用Clip的场景（Player、Enemy等）。
    /// </summary>
    public void PlaySFX(AudioClip clip, float volume = 1f, int maxConcurrent = 3, float pitchVariation = 0.05f)
    {
        if (clip == null) return;
        _behaviour.PlaySFX(clip, volume, maxConcurrent, pitchVariation);
    }

    /// <summary>
    /// 在指定世界位置播放音效，带距离衰减和左右声像。
    /// 适用于敌人、环境等需要空间感的音效。
    /// </summary>
    public void PlaySFXAtPosition(AudioClip clip, float volume, Vector3 position, int maxConcurrent = 3, float pitchVariation = 0.05f)
    {
        if (clip == null) return;
        _behaviour.PlaySFXAtPosition(clip, volume, maxConcurrent, pitchVariation, position);
    }

    // ── Music (Direct Clip) ──

    /// <summary>
    /// 直接播放AudioClip作为BGM，不经过Library查找。
    /// 适用于Room等直接引用Clip的场景。
    /// </summary>
    public void PlayMusic(AudioClip clip, float volume = 1f, bool loop = true, bool fade = true)
    {
        if (clip == null) return;
        _currentMusicKey = null;
        _behaviour.PlayMusic(clip, volume, loop, fade);
    }

    // ── CV (Key) ──

    public void PlayCV(string key)
    {
        var entry = _cvLibrary.Find(key);
        if (entry == null)
        {
            Debug.LogWarning($"[AudioService] CV key not found: {key}");
            return;
        }

        _behaviour.PlayCV(entry.clip, entry.volume);
    }

    /// <summary>直接播放AudioClip作为CV。</summary>
    public void PlayCV(AudioClip clip, float volume = 1f)
    {
        if (clip == null) return;
        _behaviour.PlayCV(clip, volume);
    }

    public void StopCV()
    {
        _behaviour.StopCV();
    }

    // ── Volume Control ──

    public float MasterVolume
    {
        get => _masterVolume;
        set
        {
            _masterVolume = Mathf.Clamp01(value);
            ApplyAllVolumes();
        }
    }

    public float MusicVolume
    {
        get => _musicVolume;
        set
        {
            _musicVolume = Mathf.Clamp01(value);
            ApplyMusicVolume();
        }
    }

    public float SFXVolume
    {
        get => _sfxVolume;
        set
        {
            _sfxVolume = Mathf.Clamp01(value);
            _behaviour.SFXVolume = _sfxVolume * _masterVolume;
        }
    }

    public float CVVolume
    {
        get => _cvVolume;
        set
        {
            _cvVolume = Mathf.Clamp01(value);
            ApplyCVVolume();
        }
    }

    public void SetVolume(AudioChannel channel, float volume)
    {
        switch (channel)
        {
            case AudioChannel.Music: MusicVolume = volume; break;
            case AudioChannel.SFX:   SFXVolume = volume;   break;
            case AudioChannel.CV:    CVVolume = volume;     break;
        }
    }

    public float GetVolume(AudioChannel channel)
    {
        return channel switch
        {
            AudioChannel.Music => _musicVolume,
            AudioChannel.SFX => _sfxVolume,
            AudioChannel.CV => _cvVolume,
            _ => 1f
        };
    }

    private void ApplyMusicVolume()
    {
        _behaviour.MusicVolume = _musicVolume * _masterVolume;
        _behaviour.UpdateMusicVolume();
    }

    private void ApplyCVVolume()
    {
        _behaviour.CVVolume = _cvVolume * _masterVolume;
        _behaviour.UpdateCVVolume();
    }

    private void ApplyAllVolumes()
    {
        _behaviour.MusicVolume = _musicVolume * _masterVolume;
        _behaviour.SFXVolume = _sfxVolume * _masterVolume;
        _behaviour.CVVolume = _cvVolume * _masterVolume;
        _behaviour.UpdateMusicVolume();
        _behaviour.UpdateCVVolume();
    }

    // ── Query ──

    public string CurrentMusicKey => _currentMusicKey;
}
