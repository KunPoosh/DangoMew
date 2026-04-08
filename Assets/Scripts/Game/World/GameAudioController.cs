using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using VContainer;

/// <summary>
/// Game 场景级 BGM 管理器。
/// 根据房间环境类型播放对应 BGM，支持：
/// - 同环境切换无变化
/// - 不同环境交叉淡化（旧BGM淡出并记忆进度，新BGM淡入可从记忆点继续）
/// - 单曲循环首尾交叉淡化（避免静音空档）
/// - Boss BGM 覆盖机制
/// - 进度超时重置
/// </summary>
public class GameAudioController : MonoBehaviour
{
    // ── 映射 ──

    [Header("Environment → BGM Mapping")]
    [SerializeField] private EnvironmentBGMEntry[] bgmEntries;

    [Header("Crossfade")]
    [Tooltip("环境切换时的交叉淡化时长")]
    [SerializeField] private float crossfadeDuration = 1.5f;
    [Tooltip("单曲循环首尾交叉淡化时长")]
    [SerializeField] private float loopCrossfadeDuration = 2.0f;

    [Header("Progress Memory")]
    [Tooltip("超过此时间（秒）未播放的环境BGM进度重置")]
    [SerializeField] private float memoryTimeoutSeconds = 60f;

    // ── 运行时 ──

    private AudioSource _sourceA;
    private AudioSource _sourceB;
    private AudioSource _activeSource;   // 当前正在播放的 source
    private AudioSource _inactiveSource; // 空闲的 source

    private AudioService _audio;
    private RoomService _roomService;

    private RoomEnvironment _currentEnvironment = RoomEnvironment.None;
    private EnvironmentBGMEntry _currentEntry;
    private bool _isBossOverride;

    // 进度记忆：环境 → (播放位置, 离开时的真实时间)
    private readonly Dictionary<RoomEnvironment, ProgressMemory> _progressMap = new();

    private Coroutine _crossfadeRoutine;
    private Coroutine _loopWatchRoutine;

    [Inject]
    public void Construct(AudioService audio, RoomService roomService)
    {
        _audio = audio;
        _roomService = roomService;
    }

    private void Awake()
    {
        // 创建双 AudioSource
        _sourceA = gameObject.AddComponent<AudioSource>();
        _sourceB = gameObject.AddComponent<AudioSource>();

        ConfigureSource(_sourceA);
        ConfigureSource(_sourceB);

        _activeSource = _sourceA;
        _inactiveSource = _sourceB;
    }

    private void OnEnable()
    {
        if (_roomService != null)
            _roomService.OnRoomChanged += OnRoomChanged;
    }

    private void OnDisable()
    {
        if (_roomService != null)
            _roomService.OnRoomChanged -= OnRoomChanged;
    }

    private void Update()
    {
        // 实时跟随全局 MusicVolume
        if (_audio == null) return;

        float globalVol = _audio.MusicVolume * _audio.MasterVolume;

        // 只在非淡化期间更新（淡化协程自己管音量）
        if (_crossfadeRoutine == null && _currentEntry != null)
        {
            if (_activeSource.isPlaying)
                _activeSource.volume = _currentEntry.volume * globalVol;
        }
    }

    // ── 房间切换 ──

    private void OnRoomChanged(RoomController newRoom)
    {
        if (newRoom == null) return;
        if (_isBossOverride) return; // Boss 覆盖期间忽略房间切换

        RoomEnvironment newEnv = newRoom.Environment;

        if (newEnv == RoomEnvironment.None)
        {
            // 无BGM的房间 → 淡出当前
            if (_currentEnvironment != RoomEnvironment.None)
                FadeOutCurrent();
            return;
        }

        if (newEnv == _currentEnvironment)
            return; // 同环境，不变

        SwitchToEnvironment(newEnv);
    }

    private void SwitchToEnvironment(RoomEnvironment env)
    {
        var entry = FindEntry(env);
        if (entry == null)
        {
            Debug.LogWarning($"[GameAudioController] No BGM configured for environment: {env}");
            return;
        }

        // 记忆当前环境进度
        SaveCurrentProgress();

        // 停止循环监视
        StopLoopWatch();

        // 切换
        RoomEnvironment oldEnv = _currentEnvironment;
        _currentEnvironment = env;
        _currentEntry = entry;

        // 查找记忆进度
        float startTime = 0f;
        if (_progressMap.TryGetValue(env, out var memory))
        {
            if (Time.realtimeSinceStartup - memory.leaveRealTime < memoryTimeoutSeconds)
                startTime = memory.clipTime;
            else
                _progressMap.Remove(env);
        }

        // 交叉淡化
        if (_crossfadeRoutine != null)
            StopCoroutine(_crossfadeRoutine);

        _crossfadeRoutine = StartCoroutine(CrossfadeRoutine(entry, startTime, crossfadeDuration));
    }

    // ── Boss BGM 覆盖 ──

    /// <summary>
    /// Boss 进场时调用。覆盖环境BGM，播放 Boss 专属BGM。
    /// </summary>
    public void RequestBGMOverride(AudioClip clip, float volume = 1f)
    {
        if (clip == null) return;

        _isBossOverride = true;
        SaveCurrentProgress();
        StopLoopWatch();

        // 构造一个临时 entry
        var bossEntry = new EnvironmentBGMEntry
        {
            environment = RoomEnvironment.None,
            clip = clip,
            volume = volume
        };

        _currentEntry = bossEntry;

        if (_crossfadeRoutine != null)
            StopCoroutine(_crossfadeRoutine);

        _crossfadeRoutine = StartCoroutine(CrossfadeRoutine(bossEntry, 0f, crossfadeDuration, isBossLoop: true));
    }

    /// <summary>
    /// Boss 死亡或玩家离开 Boss 房间时调用。恢复环境BGM。
    /// </summary>
    public void ReleaseBGMOverride()
    {
        if (!_isBossOverride) return;

        _isBossOverride = false;

        // 恢复当前房间的环境BGM
        if (_roomService?.CurrentRoom != null)
        {
            RoomEnvironment env = _roomService.CurrentRoom.Environment;
            _currentEnvironment = RoomEnvironment.None; // 强制重新切换
            if (env != RoomEnvironment.None)
                SwitchToEnvironment(env);
            else
                FadeOutCurrent();
        }
    }

    // ── 交叉淡化核心 ──

    private IEnumerator CrossfadeRoutine(EnvironmentBGMEntry entry, float startTime, float duration, bool isBossLoop = false)
    {
        float globalVol = _audio != null ? _audio.MusicVolume * _audio.MasterVolume : 1f;

        AudioSource fadingOut = _activeSource;
        AudioSource fadingIn = _inactiveSource;

        // 启动新 source
        fadingIn.clip = entry.clip;
        fadingIn.loop = true;
        fadingIn.time = Mathf.Clamp(startTime, 0f, entry.clip.length - 0.01f);
        fadingIn.volume = 0f;
        fadingIn.Play();

        float fadeOutStart = fadingOut.volume;
        float fadeInTarget = entry.volume * globalVol;

        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            float progress = t / duration;

            globalVol = _audio != null ? _audio.MusicVolume * _audio.MasterVolume : 1f;
            fadeInTarget = entry.volume * globalVol;

            fadingOut.volume = Mathf.Lerp(fadeOutStart, 0f, progress);
            fadingIn.volume = Mathf.Lerp(0f, fadeInTarget, progress);
            yield return null;
        }

        // 完成
        fadingOut.Stop();
        fadingOut.volume = 0f;
        fadingIn.volume = fadeInTarget;

        // 交换引用
        _activeSource = fadingIn;
        _inactiveSource = fadingOut;
        _crossfadeRoutine = null;

        // Boss 用普通 loop，不需要首尾交叉
        if (!isBossLoop)
            StartLoopWatch();
    }

    // ── 首尾循环交叉淡化 ──

    private void StartLoopWatch()
    {
        StopLoopWatch();
        if (_currentEntry != null && _currentEntry.clip != null)
            _loopWatchRoutine = StartCoroutine(LoopWatchRoutine());
    }

    private void StopLoopWatch()
    {
        if (_loopWatchRoutine != null)
        {
            StopCoroutine(_loopWatchRoutine);
            _loopWatchRoutine = null;
        }
    }

    private IEnumerator LoopWatchRoutine()
    {
        // 暂时关闭 activeSource 的内置 loop，手动控制循环
        _activeSource.loop = false;

        while (true)
        {
            if (_activeSource == null || !_activeSource.isPlaying || _currentEntry == null)
            {
                yield return null;
                continue;
            }

            float clipLen = _activeSource.clip.length;
            float remaining = clipLen - _activeSource.time;

            // 快到末尾时启动下一轮的交叉淡入
            if (remaining <= loopCrossfadeDuration)
            {
                yield return StartCoroutine(LoopCrossfadeRoutine());
                // 交叉完成后继续监视下一轮
            }
            else
            {
                yield return null;
            }
        }
    }

    private IEnumerator LoopCrossfadeRoutine()
    {
        if (_currentEntry == null) yield break;

        float globalVol = _audio != null ? _audio.MusicVolume * _audio.MasterVolume : 1f;

        AudioSource fadingOut = _activeSource;
        AudioSource fadingIn = _inactiveSource;

        // 新一轮从头开始
        fadingIn.clip = _currentEntry.clip;
        fadingIn.loop = false;
        fadingIn.time = 0f;
        fadingIn.volume = 0f;
        fadingIn.Play();

        float fadeOutStart = fadingOut.volume;
        float fadeInTarget = _currentEntry.volume * globalVol;

        float t = 0f;
        while (t < loopCrossfadeDuration)
        {
            t += Time.unscaledDeltaTime;
            float progress = t / loopCrossfadeDuration;

            globalVol = _audio != null ? _audio.MusicVolume * _audio.MasterVolume : 1f;
            fadeInTarget = _currentEntry.volume * globalVol;

            fadingOut.volume = Mathf.Lerp(fadeOutStart, 0f, progress);
            fadingIn.volume = Mathf.Lerp(0f, fadeInTarget, progress);
            yield return null;
        }

        fadingOut.Stop();
        fadingOut.volume = 0f;
        fadingIn.volume = fadeInTarget;

        // 交换
        _activeSource = fadingIn;
        _inactiveSource = fadingOut;
    }

    // ── 淡出 ──

    /// <summary>
    /// 快速淡出当前 BGM（用于玩家死亡等场景）。
    /// </summary>
    public void FadeOutImmediate(float duration = 0.5f)
    {
        SaveCurrentProgress();
        StopLoopWatch();

        if (_crossfadeRoutine != null)
            StopCoroutine(_crossfadeRoutine);

        _crossfadeRoutine = StartCoroutine(FadeOutRoutineWithDuration(duration));
    }

    private IEnumerator FadeOutRoutineWithDuration(float duration)
    {
        float startVol = _activeSource.volume;
        float t = 0f;

        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            _activeSource.volume = Mathf.Lerp(startVol, 0f, t / duration);
            yield return null;
        }

        _activeSource.Stop();
        _activeSource.volume = 0f;
        _crossfadeRoutine = null;
    }

    private void FadeOutCurrent()
    {
        SaveCurrentProgress();
        StopLoopWatch();
        _currentEnvironment = RoomEnvironment.None;
        _currentEntry = null;

        if (_crossfadeRoutine != null)
            StopCoroutine(_crossfadeRoutine);

        _crossfadeRoutine = StartCoroutine(FadeOutRoutine());
    }

    private IEnumerator FadeOutRoutine()
    {
        float startVol = _activeSource.volume;
        float t = 0f;

        while (t < crossfadeDuration)
        {
            t += Time.unscaledDeltaTime;
            _activeSource.volume = Mathf.Lerp(startVol, 0f, t / crossfadeDuration);
            yield return null;
        }

        _activeSource.Stop();
        _activeSource.volume = 0f;
        _crossfadeRoutine = null;
    }

    // ── 进度记忆 ──

    private void SaveCurrentProgress()
    {
        if (_currentEnvironment == RoomEnvironment.None) return;
        if (_activeSource == null || !_activeSource.isPlaying) return;

        _progressMap[_currentEnvironment] = new ProgressMemory
        {
            clipTime = _activeSource.time,
            leaveRealTime = Time.realtimeSinceStartup
        };
    }

    // ── 工具 ──

    private EnvironmentBGMEntry FindEntry(RoomEnvironment env)
    {
        if (bgmEntries == null) return null;
        foreach (var e in bgmEntries)
            if (e.environment == env) return e;
        return null;
    }

    private static void ConfigureSource(AudioSource source)
    {
        source.playOnAwake = false;
        source.loop = true;
        source.spatialBlend = 0f;
        source.volume = 0f;
    }

    // ── 数据结构 ──

    [Serializable]
    public class EnvironmentBGMEntry
    {
        public RoomEnvironment environment;
        public AudioClip clip;
        [Range(0f, 1f)] public float volume = 1f;
    }

    private struct ProgressMemory
    {
        public float clipTime;
        public float leaveRealTime;
    }
}
