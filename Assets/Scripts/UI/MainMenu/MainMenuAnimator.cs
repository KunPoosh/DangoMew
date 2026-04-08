using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 主菜单动画控制器。
/// 管理背景鼠标视差、面板进场滑入、子面板淡入淡出、退出黑屏渐隐。
/// </summary>
public class MainMenuAnimator : MonoBehaviour
{
    [Header("Background Parallax")]
    [SerializeField] private RectTransform backgroundImage;
    [SerializeField] private float maxOffset = 20f;
    [SerializeField] private float followSpeed = 2f;

    [Header("Slide In")]
    [SerializeField] private RectTransform gameName;
    [SerializeField] private RectTransform mainPanel;
    [SerializeField] private float slideDistance = 300f;
    [SerializeField] private float slideDuration = 0.5f;

    [Header("Panel Fade")]
    [SerializeField] private CanvasGroup saveSlotPanelGroup;
    [SerializeField] private CanvasGroup settingsPanelGroup;
    [SerializeField] private float panelFadeDuration = 0.3f;

    [Header("Quit Fade")]
    [SerializeField] private CanvasGroup fadeOverlay;
    [SerializeField] private float quitFadeDuration = 1f;

    private Vector2 _bgDefaultPos;
    private Vector2 _gameNameTargetPos;
    private Vector2 _mainPanelTargetPos;
    private Coroutine _panelFadeCoroutine;

    private void Awake()
    {
        if (backgroundImage != null)
            _bgDefaultPos = backgroundImage.anchoredPosition;

        // 记录最终位置，然后移到左侧屏幕外
        if (gameName != null)
        {
            _gameNameTargetPos = gameName.anchoredPosition;
            gameName.anchoredPosition = _gameNameTargetPos + Vector2.left * slideDistance;
        }

        if (mainPanel != null)
        {
            _mainPanelTargetPos = mainPanel.anchoredPosition;
            mainPanel.anchoredPosition = _mainPanelTargetPos + Vector2.left * slideDistance;
        }

        // 确保淡出遮罩初始透明且不拦截射线
        if (fadeOverlay != null)
        {
            fadeOverlay.alpha = 0f;
            fadeOverlay.blocksRaycasts = false;
        }
    }

    private void Start()
    {
        StartCoroutine(SlideInRoutine());
    }

    private void Update()
    {
        UpdateBackgroundParallax();
    }

    // ── Background Parallax ──

    private void UpdateBackgroundParallax()
    {
        if (backgroundImage == null) return;

        // 鼠标位置归一化到 -1 ~ 1（屏幕中心为 0）
        Vector2 mousePos = Input.mousePosition;
        float nx = (mousePos.x / Screen.width - 0.5f) * 2f;
        float ny = (mousePos.y / Screen.height - 0.5f) * 2f;

        Vector2 target = _bgDefaultPos - new Vector2(nx, ny) * maxOffset;
        backgroundImage.anchoredPosition = Vector2.Lerp(
            backgroundImage.anchoredPosition, target, Time.deltaTime * followSpeed);
    }

    // ── Slide In ──

    private IEnumerator SlideInRoutine()
    {
        float elapsed = 0f;

        Vector2 gnStart = gameName != null ? gameName.anchoredPosition : Vector2.zero;
        Vector2 mpStart = mainPanel != null ? mainPanel.anchoredPosition : Vector2.zero;

        while (elapsed < slideDuration)
        {
            elapsed += Time.deltaTime;
            float t = EaseOutCubic(Mathf.Clamp01(elapsed / slideDuration));

            if (gameName != null)
                gameName.anchoredPosition = Vector2.LerpUnclamped(gnStart, _gameNameTargetPos, t);
            if (mainPanel != null)
                mainPanel.anchoredPosition = Vector2.LerpUnclamped(mpStart, _mainPanelTargetPos, t);

            yield return null;
        }

        if (gameName != null) gameName.anchoredPosition = _gameNameTargetPos;
        if (mainPanel != null) mainPanel.anchoredPosition = _mainPanelTargetPos;
    }

    // ── Panel Fade ──

    public void ShowPanel(GameObject panel, CanvasGroup group)
    {
        if (_panelFadeCoroutine != null)
            StopCoroutine(_panelFadeCoroutine);

        panel.SetActive(true);

        if (group != null)
        {
            group.alpha = 0f;
            _panelFadeCoroutine = StartCoroutine(FadeCanvasGroup(group, 0f, 1f, panelFadeDuration, null));
        }
    }

    public void HidePanel(GameObject panel, CanvasGroup group, Action onComplete = null)
    {
        if (_panelFadeCoroutine != null)
            StopCoroutine(_panelFadeCoroutine);

        if (group != null)
        {
            _panelFadeCoroutine = StartCoroutine(FadeCanvasGroup(group, 1f, 0f, panelFadeDuration, () =>
            {
                panel.SetActive(false);
                onComplete?.Invoke();
            }));
        }
        else
        {
            panel.SetActive(false);
            onComplete?.Invoke();
        }
    }

    // ── Quit Fade ──

    public void PlayFadeToBlack(Action onComplete)
    {
        if (fadeOverlay == null)
        {
            onComplete?.Invoke();
            return;
        }

        fadeOverlay.blocksRaycasts = true;
        StartCoroutine(FadeCanvasGroup(fadeOverlay, 0f, 1f, quitFadeDuration, onComplete));
    }

    // ── Helpers ──

    private IEnumerator FadeCanvasGroup(CanvasGroup group, float from, float to, float duration, Action onComplete)
    {
        float elapsed = 0f;
        group.alpha = from;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            group.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / duration));
            yield return null;
        }

        group.alpha = to;
        onComplete?.Invoke();

        if (_panelFadeCoroutine != null)
            _panelFadeCoroutine = null;
    }

    private static float EaseOutCubic(float t)
    {
        return 1f - Mathf.Pow(1f - t, 3f);
    }
}
