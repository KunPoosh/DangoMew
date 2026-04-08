using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;
using VContainer.Unity;
using VContainer;

/// <summary>
/// 存档点交互组件。
/// 玩家进入 Trigger 范围后显示高光和按键提示，按交互键恢复满血并存档。
/// </summary>
public class Checkpoint : MonoBehaviour
{
    [Tooltip("存档点唯一标识，读档时用于定位出生位置")]
    [SerializeField] private string checkpointId;

    [Header("Spawn")]
    [Tooltip("读档时玩家的出生位置，为空则使用 Checkpoint 自身位置")]
    [SerializeField] private Transform spawnPoint;

    [Header("Highlight")]
    [Tooltip("高光根节点，包含多个子 SpriteRenderer")]
    [SerializeField] private Transform highlightRoot;
    [SerializeField] private float highlightFadeDuration = 0.4f;

    [Header("Prompt")]
    [SerializeField] private Transform promptRoot;
    [SerializeField] private TextMeshPro promptText;
    [SerializeField] private string promptFormat = "{0} 休息并保存";
    [SerializeField] private float promptFadeDuration = 0.3f;
    [SerializeField] private float promptFloatAmplitude = 0.08f;
    [SerializeField] private float promptFloatSpeed = 2f;

    [Header("Interact SFX & VFX")]
    [SerializeField] private AudioClip interactSFX;
    [Range(0f, 1f)]
    [SerializeField] private float interactSFXVolume = 1f;
    [Tooltip("交互特效预制体（带 Animator + HitVFX，播完自动销毁）")]
    [SerializeField] private GameObject interactVFXPrefab;

    private SaveService _saveService;
    private RoomService _roomService;

    private PlayerInputActions _inputActions;
    private PlayerHealth _playerInRange;
    private SpriteRenderer[] _highlightRenderers;
    private SpriteRenderer[] _promptRenderers;
    private TextMeshPro[] _promptTexts;
    private Vector3 _promptBasePos;

    private Coroutine _highlightFade;
    private Coroutine _promptFade;
    private Coroutine _promptFloat;

    public string CheckpointId => checkpointId;

    private void Awake()
    {
        _inputActions = new PlayerInputActions();

        if (highlightRoot != null)
        {
            _highlightRenderers = highlightRoot.GetComponentsInChildren<SpriteRenderer>(true);
            SetRenderersAlpha(_highlightRenderers, 0f);
        }

        if (promptRoot != null)
        {
            _promptRenderers = promptRoot.GetComponentsInChildren<SpriteRenderer>(true);
            _promptTexts = promptRoot.GetComponentsInChildren<TextMeshPro>(true);
            _promptBasePos = promptRoot.localPosition;
            SetRenderersAlpha(_promptRenderers, 0f);
            SetTextsAlpha(_promptTexts, 0f);
        }
    }

    private void Start()
    {
        var scope = FindFirstObjectByType<GameLifetimeScope>();
        if (scope?.Container != null)
        {
            _saveService = scope.Container.Resolve<SaveService>();
            _roomService = scope.Container.Resolve<RoomService>();
        }

        UpdatePromptText();
    }

    private void OnEnable()
    {
        _inputActions.Enable();
        _inputActions.Player.Interact.performed += OnInteract;
    }

    private void OnDisable()
    {
        _inputActions.Player.Interact.performed -= OnInteract;
        _inputActions.Disable();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.TryGetComponent<PlayerHealth>(out var health))
        {
            _playerInRange = health;
            ShowHighlight(true);
            ShowPrompt(true);
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.TryGetComponent<PlayerHealth>(out _))
        {
            _playerInRange = null;
            ShowHighlight(false);
            ShowPrompt(false);
        }
    }

    private void OnInteract(InputAction.CallbackContext context)
    {
        if (_playerInRange == null) return;

        // 恢复满血
        _playerInRange.Heal(new HealContext
        {
            amount = 0,
            source = HealSource.Checkpoint,
            fullHeal = true
        });

        // 音效 & 特效（在玩家位置生成）
        if (interactSFX != null)
            AudioService.Instance?.PlaySFX(interactSFX, interactSFXVolume);

        if (interactVFXPrefab != null)
        {
            Vector3 playerPos = _playerInRange.transform.position;
            Instantiate(interactVFXPrefab, playerPos, Quaternion.identity);
        }

        // 存档
        if (_saveService != null)
        {
            string roomId = _roomService?.CurrentRoomId ?? "";
            Vector2 pos = spawnPoint != null ? (Vector2)spawnPoint.position : (Vector2)transform.position;
            _saveService.SaveCurrentSnapshot(checkpointId, roomId, pos);
        }
    }

    // ── Prompt Text ──

    private void UpdatePromptText()
    {
        if (promptText == null) return;

        string key = _inputActions.Player.Interact.GetBindingDisplayString();
        promptText.text = string.Format(promptFormat, $"<b>{key}</b>");
    }

    // ── Highlight Fade ──

    private void ShowHighlight(bool show)
    {
        if (_highlightRenderers == null) return;

        if (_highlightFade != null)
            StopCoroutine(_highlightFade);
        _highlightFade = StartCoroutine(FadeRenderers(
            _highlightRenderers, null, null,
            show ? 1f : 0f, highlightFadeDuration));
    }

    // ── Prompt Fade & Float ──

    private void ShowPrompt(bool show)
    {
        if (promptRoot == null) return;

        if (_promptFade != null)
            StopCoroutine(_promptFade);

        if (show)
        {
            _promptFade = StartCoroutine(FadeRenderers(
                _promptRenderers, _promptTexts, null,
                1f, promptFadeDuration));
            StartPromptFloat();
        }
        else
        {
            StopPromptFloat();
            _promptFade = StartCoroutine(FadeRenderers(
                _promptRenderers, _promptTexts, null,
                0f, promptFadeDuration));
        }
    }

    private void StartPromptFloat()
    {
        if (_promptFloat != null) return;
        _promptFloat = StartCoroutine(PromptFloatRoutine());
    }

    private void StopPromptFloat()
    {
        if (_promptFloat != null)
        {
            StopCoroutine(_promptFloat);
            _promptFloat = null;
        }
        if (promptRoot != null)
            promptRoot.localPosition = _promptBasePos;
    }

    private IEnumerator PromptFloatRoutine()
    {
        float t = 0f;
        while (true)
        {
            t += Time.deltaTime * promptFloatSpeed;
            float offsetY = Mathf.Sin(t) * promptFloatAmplitude;
            promptRoot.localPosition = _promptBasePos + new Vector3(0f, offsetY, 0f);
            yield return null;
        }
    }

    // ── Fade Helpers ──

    private IEnumerator FadeRenderers(SpriteRenderer[] renderers, TextMeshPro[] texts,
        System.Action onComplete, float targetAlpha, float duration)
    {
        float startAlpha = 0f;
        if (renderers != null && renderers.Length > 0)
            startAlpha = renderers[0].color.a;
        else if (texts != null && texts.Length > 0)
            startAlpha = texts[0].color.a;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float a = Mathf.Lerp(startAlpha, targetAlpha, Mathf.Clamp01(elapsed / duration));
            SetRenderersAlpha(renderers, a);
            SetTextsAlpha(texts, a);
            yield return null;
        }

        SetRenderersAlpha(renderers, targetAlpha);
        SetTextsAlpha(texts, targetAlpha);
        onComplete?.Invoke();
    }

    private static void SetRenderersAlpha(SpriteRenderer[] renderers, float alpha)
    {
        if (renderers == null) return;
        foreach (var sr in renderers)
        {
            if (sr == null) continue;
            var c = sr.color;
            c.a = alpha;
            sr.color = c;
        }
    }

    private static void SetTextsAlpha(TextMeshPro[] texts, float alpha)
    {
        if (texts == null) return;
        foreach (var tmp in texts)
        {
            if (tmp == null) continue;
            var c = tmp.color;
            c.a = alpha;
            tmp.color = c;
        }
    }
}
