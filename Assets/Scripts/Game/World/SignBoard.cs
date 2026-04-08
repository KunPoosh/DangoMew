using System.Collections;
using System.Text.RegularExpressions;
using UnityEngine;
using TMPro;
using UnityEngine.InputSystem;

/// <summary>
/// 告示牌组件。
/// 玩家进入 Trigger 范围后渐变显示内容面板（背景贴图 + 文本），离开后渐变隐藏。
/// 告示牌本体 Sprite 始终可见，不受脚本控制。
///
/// 模板语法：在 templateText 中使用 {ActionMap/Action} 引用 InputSystem 按键绑定。
/// 示例：
///   "使用 {Player/Move} 移动\n按 {Player/Jump} 跳跃\n按 {UI/Inventory} 开启背包"
/// 运行时自动解析为当前绑定的按键名称。
/// </summary>
public class SignBoard : MonoBehaviour
{
    [Header("Content")]
    [Tooltip("内容面板根节点，包含背景 SpriteRenderer 和 TextMeshPro")]
    [SerializeField] private Transform contentRoot;
    [SerializeField] private TextMeshPro contentText;
    [TextArea(3, 10)]
    [SerializeField] private string templateText;

    [Header("Fade")]
    [SerializeField] private float fadeDuration = 0.3f;

    private SpriteRenderer[] _contentRenderers;
    private TextMeshPro[] _contentTexts;
    private float[] _rendererOriginalAlphas;
    private float[] _textOriginalAlphas;
    private float _currentFade;
    private Coroutine _fadeCoroutine;

    private static readonly Regex BindingTag = new(@"\{(\w+)/(\w+)\}", RegexOptions.Compiled);

    private void Awake()
    {
        if (contentRoot != null)
        {
            _contentRenderers = contentRoot.GetComponentsInChildren<SpriteRenderer>(true);
            _contentTexts = contentRoot.GetComponentsInChildren<TextMeshPro>(true);

            // 记录每个组件的初始 alpha
            _rendererOriginalAlphas = new float[_contentRenderers.Length];
            for (int i = 0; i < _contentRenderers.Length; i++)
                _rendererOriginalAlphas[i] = _contentRenderers[i].color.a;

            _textOriginalAlphas = new float[_contentTexts.Length];
            for (int i = 0; i < _contentTexts.Length; i++)
                _textOriginalAlphas[i] = _contentTexts[i].color.a;

            // 初始隐藏
            _currentFade = 0f;
            ApplyFade(0f);
        }
    }

    private void Start()
    {
        ResolveBindings();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.TryGetComponent<PlayerHealth>(out _))
            FadeTo(1f);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.TryGetComponent<PlayerHealth>(out _))
            FadeTo(0f);
    }

    // ── Binding Resolution ──

    private void ResolveBindings()
    {
        if (contentText == null || string.IsNullOrEmpty(templateText)) return;

        var actions = new PlayerInputActions();
        string resolved = BindingTag.Replace(templateText, match =>
        {
            string mapName = match.Groups[1].Value;
            string actionName = match.Groups[2].Value;

            var map = actions.asset.FindActionMap(mapName);
            if (map == null) return match.Value;

            var action = map.FindAction(actionName);
            if (action == null) return match.Value;

            string display = action.GetBindingDisplayString();
            return $"<b>{display}</b>";
        });
        actions.Dispose();

        contentText.text = resolved;
    }

    // ── Fade ──

    private void FadeTo(float target)
    {
        if (_fadeCoroutine != null)
            StopCoroutine(_fadeCoroutine);
        _fadeCoroutine = StartCoroutine(FadeRoutine(target));
    }

    private IEnumerator FadeRoutine(float target)
    {
        float start = _currentFade;
        float elapsed = 0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            _currentFade = Mathf.Lerp(start, target, Mathf.Clamp01(elapsed / fadeDuration));
            ApplyFade(_currentFade);
            yield return null;
        }

        _currentFade = target;
        ApplyFade(target);
        _fadeCoroutine = null;
    }

    /// <summary>
    /// 将 0~1 的渐变系数应用到所有组件，每个组件的实际 alpha = 初始alpha × fade。
    /// </summary>
    private void ApplyFade(float fade)
    {
        if (_contentRenderers != null)
        {
            for (int i = 0; i < _contentRenderers.Length; i++)
            {
                if (_contentRenderers[i] == null) continue;
                Color c = _contentRenderers[i].color;
                c.a = _rendererOriginalAlphas[i] * fade;
                _contentRenderers[i].color = c;
            }
        }

        if (_contentTexts != null)
        {
            for (int i = 0; i < _contentTexts.Length; i++)
            {
                if (_contentTexts[i] == null) continue;
                Color c = _contentTexts[i].color;
                c.a = _textOriginalAlphas[i] * fade;
                _contentTexts[i].color = c;
            }
        }
    }
}
