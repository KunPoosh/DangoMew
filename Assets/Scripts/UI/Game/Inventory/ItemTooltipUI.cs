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

    private RectTransform _rect;
    private CanvasGroup _canvasGroup;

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

    public void Show(ItemDefinition item, Vector2 screenPosition)
    {
        if (item == null)
        {
            Hide();
            return;
        }

        gameObject.SetActive(true);

        nameText.text = item.itemName;
        descriptionText.text = item.description;
        statsText.text = BuildStatsText(item);

        _rect.position = screenPosition + offset;
        ClampToScreen();
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    private string BuildStatsText(ItemDefinition item)
    {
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

    private void ClampToScreen()
    {
        Vector3 pos = _rect.position;
        Vector2 size = _rect.sizeDelta * _rect.lossyScale;

        pos.x = Mathf.Clamp(pos.x, size.x * 0.5f, Screen.width - size.x * 0.5f);
        pos.y = Mathf.Clamp(pos.y, size.y * 0.5f, Screen.height - size.y * 0.5f);

        _rect.position = pos;
    }
}
