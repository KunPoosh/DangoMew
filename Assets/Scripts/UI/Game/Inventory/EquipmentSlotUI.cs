using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public enum EquipSlotCategory
{
    Weapon,
    Armor,
    Accessory,
    QuickUse
}

/// <summary>
/// 装备栏单个格子的 UI。
/// 显示已装备物品图标，支持点击卸下和悬停提示。
/// </summary>
public class EquipmentSlotUI : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private Image iconImage;
    [SerializeField] private Image lockedOverlay;
    [SerializeField] private TextMeshProUGUI labelText;

    [Header("Slot Config")]
    [SerializeField] private EquipSlotCategory category;
    [SerializeField] private int slotIndex;

    private ItemDefinition _currentItem;
    private bool _isLocked;

    public EquipSlotCategory Category => category;
    public int SlotIndex => slotIndex;
    public ItemDefinition CurrentItem => _currentItem;

    public event Action<EquipmentSlotUI> OnSlotClicked;
    public event Action<EquipmentSlotUI> OnSlotHoverEnter;
    public event Action<EquipmentSlotUI> OnSlotHoverExit;

    public void Refresh(ItemDefinition item, bool locked = false, int count = 0)
    {
        _currentItem = item;
        _isLocked = locked;

        if (lockedOverlay != null)
            lockedOverlay.enabled = locked;

        if (labelText != null)
        {
            bool showCount = item != null && count > 1;
            labelText.enabled = showCount;
            if (showCount) labelText.text = count.ToString();
        }

        if (item == null)
        {
            iconImage.enabled = false;
            return;
        }

        iconImage.enabled = true;
        iconImage.sprite = item.icon;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (_isLocked) return;
        OnSlotClicked?.Invoke(this);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        OnSlotHoverEnter?.Invoke(this);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        OnSlotHoverExit?.Invoke(this);
    }
}
