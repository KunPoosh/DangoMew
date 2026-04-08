using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

/// <summary>
/// 宝箱交互组件。
/// 玩家进入范围后显示交互提示和光晕，按交互键开启宝箱。
/// 开启后：生成配置好的物品（弹出） → 切换贴图 → 永久标记为已开启。
/// 持久化通过 ChestProgressService 管理。
/// </summary>
public class Chest : MonoBehaviour
{
    [Header("Identity")]
    [Tooltip("全局唯一宝箱 ID，用于持久化开启记录")]
    [SerializeField] private string chestId;

    [Header("Visuals")]
    [Tooltip("关闭状态的显示物体")]
    [SerializeField] private GameObject closedVisual;
    [Tooltip("开启状态的显示物体")]
    [SerializeField] private GameObject openedVisual;

    [Header("Loot")]
    [Tooltip("宝箱内容（100%掉落，不走概率）")]
    [SerializeField] private ChestLootEntry[] contents;
    [Tooltip("物品生成点，为空则使用宝箱自身位置")]
    [SerializeField] private Transform itemSpawnPoint;
    [Tooltip("物品弹出的水平散布速度")]
    [SerializeField] private float dropSpreadH = 3f;
    [Tooltip("物品弹出的垂直速度")]
    [SerializeField] private float dropVertical = 5f;

    [Header("Highlight")]
    [Tooltip("光晕根节点，包含子 SpriteRenderer")]
    [SerializeField] private Transform highlightRoot;
    [SerializeField] private float highlightFadeDuration = 0.4f;

    [Header("Prompt")]
    [SerializeField] private Transform promptRoot;
    [SerializeField] private TextMeshPro promptText;
    [SerializeField] private string promptFormat = "{0} 打开";
    [SerializeField] private float promptFadeDuration = 0.3f;
    [SerializeField] private float promptFloatAmplitude = 0.08f;
    [SerializeField] private float promptFloatSpeed = 2f;

    [Header("SFX")]
    [SerializeField] private AudioClip openSFX;
    [Range(0f, 1f)]
    [SerializeField] private float openSFXVolume = 1f;

    // ── Runtime ──
    private PlayerInputActions _inputActions;
    private bool _playerInRange;
    private bool _isOpened;
    private WorldItemSpawner _spawner;
    private Coroutine _checkOpenedRoutine;

    private SpriteRenderer[] _highlightRenderers;
    private SpriteRenderer[] _promptRenderers;
    private TextMeshPro[] _promptTexts;
    private Vector3 _promptBasePos;

    private Coroutine _highlightFade;
    private Coroutine _promptFade;
    private Coroutine _promptFloat;

    // ───────── Lifecycle ─────────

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

        // 初始化为关闭状态（确保两个 Visual 不同时显示）
        SetVisual(opened: false);
    }

    private void Start()
    {
        _spawner = FindAnyObjectByType<WorldItemSpawner>();
        UpdatePromptText();
    }

    private void OnEnable()
    {
        _inputActions.Enable();
        _inputActions.Player.Interact.performed += OnInteract;

        // 延迟一帧检查开启状态，确保 SaveService.ConsumePendingLoad 已执行
        _checkOpenedRoutine = StartCoroutine(CheckOpenedStateDeferred());
    }

    private void OnDisable()
    {
        _inputActions.Player.Interact.performed -= OnInteract;
        _inputActions.Disable();

        if (_checkOpenedRoutine != null)
        {
            StopCoroutine(_checkOpenedRoutine);
            _checkOpenedRoutine = null;
        }
    }

    // ───────── Trigger ─────────

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (_isOpened) return;
        if (!other.TryGetComponent<PlayerHealth>(out _)) return;

        _playerInRange = true;
        ShowHighlight(true);
        ShowPrompt(true);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.TryGetComponent<PlayerHealth>(out _)) return;

        _playerInRange = false;
        ShowHighlight(false);
        ShowPrompt(false);
    }

    // ───────── Interact ─────────

    private void OnInteract(InputAction.CallbackContext context)
    {
        if (!_playerInRange || _isOpened) return;

        OpenChest();
    }

    private void OpenChest()
    {
        // 先隐藏交互提示和光晕（在设 _isOpened 之前，避免被提前拦截）
        ShowPrompt(false);
        ShowHighlight(false);

        _isOpened = true;

        // 记录开启
        ChestProgressService.Instance?.MarkOpened(chestId);

        // 切换显示
        SetVisual(opened: true);

        // 音效
        if (openSFX != null)
            AudioService.Instance?.PlaySFX(openSFX, openSFXVolume);

        // 生成物品
        SpawnLoot();
    }

    /// <summary>
    /// 读档时直接进入已开启状态（不生成物品、不播音效）。
    /// </summary>
    private IEnumerator CheckOpenedStateDeferred()
    {
        // 等一帧，让 RoomManager.Start → ConsumePendingLoad → ApplyToServices 先执行
        yield return null;
        _checkOpenedRoutine = null;

        // 当前局已开过 或 存档记录已开过
        if (_isOpened)
        {
            ApplyOpenedState();
            yield break;
        }

        var progress = ChestProgressService.Instance;
        if (progress != null && progress.IsOpened(chestId))
            ApplyOpenedState();
    }

    private void ApplyOpenedState()
    {
        _isOpened = true;
        SetVisual(opened: true);

        // 确保光晕和提示隐藏
        if (_highlightRenderers != null)
            SetRenderersAlpha(_highlightRenderers, 0f);
    }

    private void SetVisual(bool opened)
    {
        if (closedVisual != null) closedVisual.SetActive(!opened);
        if (openedVisual != null) openedVisual.SetActive(opened);
    }

    // ───────── Loot ─────────

    private void SpawnLoot()
    {
        if (_spawner == null || contents == null) return;

        Vector2 pos = itemSpawnPoint != null
            ? (Vector2)itemSpawnPoint.position
            : (Vector2)transform.position;

        foreach (var entry in contents)
        {
            if (entry.item == null) continue;

            int count = entry.item.stackable
                ? entry.count
                : 1;

            // 非堆叠物品逐个生成
            int spawnTimes = entry.item.stackable ? 1 : entry.count;

            for (int i = 0; i < spawnTimes; i++)
            {
                float hSpeed = Random.Range(-dropSpreadH, dropSpreadH);
                var velocity = new Vector2(hSpeed, dropVertical);
                _spawner.SpawnDrop(entry.item, count, pos, velocity);
            }
        }
    }

    // ───────── Prompt Text ─────────

    private void UpdatePromptText()
    {
        if (promptText == null) return;

        string key = _inputActions.Player.Interact.GetBindingDisplayString();
        promptText.text = string.Format(promptFormat, $"<b>{key}</b>");
    }

    // ───────── Highlight Fade ─────────

    private void ShowHighlight(bool show)
    {
        if (_highlightRenderers == null || _isOpened) return;

        if (_highlightFade != null)
            StopCoroutine(_highlightFade);
        _highlightFade = StartCoroutine(FadeRenderers(
            _highlightRenderers, null,
            show ? 1f : 0f, highlightFadeDuration));
    }

    // ───────── Prompt Fade & Float ─────────

    private void ShowPrompt(bool show)
    {
        if (promptRoot == null) return;

        if (_promptFade != null)
            StopCoroutine(_promptFade);

        if (show && !_isOpened)
        {
            _promptFade = StartCoroutine(FadeRenderers(
                _promptRenderers, _promptTexts,
                1f, promptFadeDuration));
            StartPromptFloat();
        }
        else
        {
            StopPromptFloat();
            _promptFade = StartCoroutine(FadeRenderers(
                _promptRenderers, _promptTexts,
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

    // ───────── Fade Helpers ─────────

    private IEnumerator FadeRenderers(SpriteRenderer[] renderers, TextMeshPro[] texts,
        float targetAlpha, float duration)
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

/// <summary>
/// 宝箱内容条目（100%掉落，不走概率）。
/// </summary>
[System.Serializable]
public class ChestLootEntry
{
    public ItemDefinition item;
    [Min(1)] public int count = 1;
}
