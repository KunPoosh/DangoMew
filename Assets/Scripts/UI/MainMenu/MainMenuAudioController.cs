using System.Collections;
using UnityEngine;
using VContainer;

/// <summary>
/// 主菜单场景 BGM 控制器。
/// 自行管理双 AudioSource，实现单曲循环首尾交叉淡化，
/// 实时跟随 AudioService 的 MusicVolume × MasterVolume。
/// </summary>
public class MainMenuAudioController : MonoBehaviour
{
    [Header("BGM")]
    [SerializeField] private AudioClip bgmClip;
    [Range(0f, 1f)]
    [SerializeField] private float bgmVolume = 1f;

    [Header("Crossfade")]
    [Tooltip("首尾交叉淡化时长")]
    [SerializeField] private float loopCrossfadeDuration = 2f;
    [Tooltip("启动时淡入时长")]
    [SerializeField] private float fadeInDuration = 1f;

    private AudioSource _sourceA;
    private AudioSource _sourceB;
    private AudioSource _activeSource;
    private AudioSource _inactiveSource;

    private AudioService _audio;
    private Coroutine _loopWatchRoutine;
    private Coroutine _fadeInRoutine;

    [Inject]
    public void Construct(AudioService audio)
    {
        _audio = audio;
    }

    private void Awake()
    {
        _sourceA = gameObject.AddComponent<AudioSource>();
        _sourceB = gameObject.AddComponent<AudioSource>();

        ConfigureSource(_sourceA);
        ConfigureSource(_sourceB);

        _activeSource = _sourceA;
        _inactiveSource = _sourceB;
    }

    private void Start()
    {
        if (bgmClip == null) return;

        // 停止 AudioService 管理的 BGM，避免冲突
        _audio?.StopMusic(false);

        // 启动播放（淡入）
        _activeSource.clip = bgmClip;
        _activeSource.loop = false;
        _activeSource.time = 0f;
        _activeSource.volume = 0f;
        _activeSource.Play();

        _fadeInRoutine = StartCoroutine(FadeInRoutine());
        _loopWatchRoutine = StartCoroutine(LoopWatchRoutine());
    }

    private void OnDestroy()
    {
        if (_loopWatchRoutine != null)
            StopCoroutine(_loopWatchRoutine);
        if (_fadeInRoutine != null)
            StopCoroutine(_fadeInRoutine);
    }

    private void Update()
    {
        // 实时跟随全局音量（淡化协程自行处理音量，这里只管稳态）
        if (_fadeInRoutine == null && _activeSource != null && _activeSource.isPlaying)
            _activeSource.volume = bgmVolume * GetEffectiveMusicVolume();
    }

    // ── 启动淡入 ──

    private IEnumerator FadeInRoutine()
    {
        float t = 0f;
        while (t < fadeInDuration)
        {
            t += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(t / fadeInDuration);
            _activeSource.volume = bgmVolume * GetEffectiveMusicVolume() * progress;
            yield return null;
        }

        _activeSource.volume = bgmVolume * GetEffectiveMusicVolume();
        _fadeInRoutine = null;
    }

    // ── 首尾循环交叉淡化 ──

    private IEnumerator LoopWatchRoutine()
    {
        while (true)
        {
            if (_activeSource == null || !_activeSource.isPlaying || bgmClip == null)
            {
                yield return null;
                continue;
            }

            float remaining = bgmClip.length - _activeSource.time;

            if (remaining <= loopCrossfadeDuration)
            {
                yield return StartCoroutine(LoopCrossfadeRoutine());
            }
            else
            {
                yield return null;
            }
        }
    }

    private IEnumerator LoopCrossfadeRoutine()
    {
        AudioSource fadingOut = _activeSource;
        AudioSource fadingIn = _inactiveSource;

        // 新一轮从头开始
        fadingIn.clip = bgmClip;
        fadingIn.loop = false;
        fadingIn.time = 0f;
        fadingIn.volume = 0f;
        fadingIn.Play();

        float fadeOutStart = fadingOut.volume;

        float t = 0f;
        while (t < loopCrossfadeDuration)
        {
            t += Time.unscaledDeltaTime;
            float progress = t / loopCrossfadeDuration;
            float globalVol = bgmVolume * GetEffectiveMusicVolume();

            fadingOut.volume = Mathf.Lerp(fadeOutStart, 0f, progress);
            fadingIn.volume = Mathf.Lerp(0f, globalVol, progress);
            yield return null;
        }

        fadingOut.Stop();
        fadingOut.volume = 0f;
        fadingIn.volume = bgmVolume * GetEffectiveMusicVolume();

        // 交换
        _activeSource = fadingIn;
        _inactiveSource = fadingOut;
    }

    // ── 工具 ──

    private float GetEffectiveMusicVolume()
    {
        if (_audio == null) return 1f;
        return _audio.MusicVolume * _audio.MasterVolume;
    }

    private static void ConfigureSource(AudioSource source)
    {
        source.playOnAwake = false;
        source.loop = false;
        source.spatialBlend = 0f;
        source.volume = 0f;
    }
}
