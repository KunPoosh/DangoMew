using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 物品提示框，显示物品名称、描述和属性加成。
/// 由 InventoryPanelUI 统一控制显隐和内容。
/// </summary>
public class ItemTooltipUI : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI nameText;
    [SerializeField] private TextMeshProUGUI descriptionText;
    [SerializeField] private TextMeshProUGUI statsText;
    [SerializeField] private Vector2 offset = new(20f, -20f);

    [Tooltip("实际决定 Tooltip 尺寸的子节点（带 Content Size Fitter 的根）")]
    [SerializeField] private RectTransform tooltipRoot;

    private RectTransform _rect;
    private CanvasGroup _canvasGroup;
    private bool _isVisible;
    private bool _needsRebuild;

    private void Awake()
    {
        _rect = GetComponent<RectTransform>();

        _canvasGroup = GetComponent<CanvasGroup>();
        if (_canvasGroup == null)
            _canvasGroup = gameObject.AddComponent<CanvasGroup>();

        _canvasGroup.blocksRaycasts = false;
        _canvasGroup.interactable = false;

        Hide();
    }

    private void LateUpdate()
    {
        if (!_isVisible) return;

        if (_needsRebuild)
        {
            // 延迟一帧重建，让 Content Size Fitter 链完成计算
            LayoutRebuilder.ForceRebuildLayoutImmediate(tooltipRoot != null ? tooltipRoot : _rect);
            _needsRebuild = false;
        }

        UpdatePosition();
    }

    public void Show(ItemDefinition item)
    {
        if (item == null)
        {
            Hide();
            return;
        }

        gameObject.SetActive(true);
        _isVisible = true;

        nameText.text = item.itemName;
        descriptionText.text = item.description;
        statsText.text = BuildStatsText(item);

        // 标记需要重建布局，在 LateUpdate 中执行
        _needsRebuild = true;
    }

    public void Hide()
    {
        _isVisible = false;
        gameObject.SetActive(false);
    }

    private void UpdatePosition()
    {
        RectTransform sizeRect = tooltipRoot != null ? tooltipRoot : _rect;

        Vector2 mouse = Input.mousePosition;
        Vector2 pos = mouse + offset;

        // pivot 在左上角：右边缘 = pos.x + width，下边缘 = pos.y - height
        float scale = sizeRect.lossyScale.x;
        float width = sizeRect.rect.width * scale;
        float height = sizeRect.rect.height * scale;

        if (pos.x + width > Screen.width)
        {
            // 右侧超出：贴右边缘，Y 仍跟随鼠标
            pos.x = Screen.width - width;
        }

        if (pos.y - height < 0f)
        {
            // 下侧超出：贴底部，X 仍跟随鼠标
            pos.y = height;
        }

        _rect.position = pos;
    }

    private string BuildStatsText(ItemDefinition item)
    {
        // 优先使用手写的效果文本
        if (!string.IsNullOrEmpty(item.effectText))
            return item.effectText;

        // Fallback：自动从数值生成
        StatModifier[] modifiers = item switch
        {
            WeaponDefinition w => w.statBonuses,
            ArmorDefinition a => a.statBonuses,
            AccessoryDefinition acc => acc.statBonuses,
            _ => null
        };

        if (modifiers == null || modifiers.Length == 0)
        {
            if (item is ConsumableDefinition cons)
                return BuildConsumableText(cons);
            return "";
        }

        var sb = new System.Text.StringBuilder();
        foreach (var mod in modifiers)
        {
            string sign = mod.value >= 0 ? "+" : "";
            sb.AppendLine($"{GetStatName(mod.stat)} {sign}{mod.value}");
        }
        return sb.ToString().TrimEnd();
    }

    private string BuildConsumableText(ConsumableDefinition cons)
    {
        if (cons.effectType == ConsumableEffectType.Instant)
            return $"HP +{cons.instantValue}";

        return $"{GetStatName(cons.buffStat)} +{cons.buffValue} ({cons.buffDuration}s)";
    }

    private string GetStatName(StatType stat)
    {
        return stat switch
        {
            StatType.Attack => "ATK",
            StatType.PoiseDamage => "Poise DMG",
            StatType.Impact => "Impact",
            StatType.Defense => "DEF",
            StatType.MaxHp => "Max HP",
            StatType.MoveSpeed => "SPD",
            _ => stat.ToString()
        };
    }

}
