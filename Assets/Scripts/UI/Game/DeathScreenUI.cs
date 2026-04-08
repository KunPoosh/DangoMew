using System.Collections;
using UnityEngine;
using VContainer;

/// <summary>
/// 死亡黑屏遮罩 UI 控制器。
/// 挂载在 Canvas 下的一个全屏 Image + CanvasGroup 节点上。
/// 监听 DeathSequenceService 阶段事件，驱动黑屏渐变。
/// 场景重载后新实例会检查当前阶段，保持黑屏连续性。
/// </summary>
[RequireComponent(typeof(CanvasGroup))]
public class DeathScreenUI : MonoBehaviour
{
    private CanvasGroup _canvasGroup;
    private DeathSequenceService _deathSequence;
    private Coroutine _fadeCoroutine;

    [Inject]
    public void Construct(DeathSequenceService deathSequence)
    {
        _deathSequence = deathSequence;
    }

    private void Awake()
    {
        _canvasGroup = GetComponent<CanvasGroup>();
    }

    private void Start()
    {
        if (_deathSequence == null) return;

        _deathSequence.OnPhaseChanged += HandlePhaseChanged;

        // 场景重载后检查当前阶段，保持黑屏连续性
        var phase = _deathSequence.CurrentPhase;
        if (phase == DeathPhase.Reloading || phase == DeathPhase.FadeIn)
        {
            // 死亡重载，保持黑屏
            SetAlpha(1f);
        }
        else if (phase == DeathPhase.None)
        {
            // 非死亡进入（新游戏/读档），触发入场淡入
            SetAlpha(1f);
            _deathSequence.BeginSceneEntrance();
        }
    }

    private void OnDestroy()
    {
        if (_deathSequence != null)
            _deathSequence.OnPhaseChanged -= HandlePhaseChanged;
    }

    private void HandlePhaseChanged(DeathPhase phase)
    {
        switch (phase)
        {
            case DeathPhase.FadeOut:
                StartFade(0f, 1f, _deathSequence.FadeOutDuration);
                break;

            case DeathPhase.Reloading:
                // 确保黑屏完全不透明
                SetAlpha(1f);
                break;

            case DeathPhase.FadeIn:
                StartFade(1f, 0f, _deathSequence.FadeInDuration);
                break;

            case DeathPhase.None:
                SetAlpha(0f);
                break;
        }
    }

    private void StartFade(float from, float to, float duration)
    {
        if (_fadeCoroutine != null)
            StopCoroutine(_fadeCoroutine);
        _fadeCoroutine = StartCoroutine(FadeRoutine(from, to, duration));
    }

    private IEnumerator FadeRoutine(float from, float to, float duration)
    {
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            SetAlpha(Mathf.Lerp(from, to, t));
            yield return null;
        }

        SetAlpha(to);
        _fadeCoroutine = null;
    }

    private void SetAlpha(float alpha)
    {
        if (_canvasGroup == null) return;
        _canvasGroup.alpha = alpha;
        _canvasGroup.blocksRaycasts = alpha > 0.01f;
    }
}
