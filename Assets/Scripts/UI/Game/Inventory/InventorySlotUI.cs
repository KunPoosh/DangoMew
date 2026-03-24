using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

/// <summary>
/// 背包单个格子的 UI。
/// 显示物品图标和堆叠数量，支持点击选中和悬停提示。
/// </summary>
public class InventorySlotUI : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private Image iconImage;
    [SerializeField] private TextMeshProUGUI countText;
    [SerializeField] private Image selectionHighlight;

    private int _slotIndex;
    private ItemDefinition _currentItem;

    public int SlotIndex => _slotIndex;
    public ItemDefinition CurrentItem => _currentItem;

    public event Action<InventorySlotUI> OnSlotClicked;
    public event Action<InventorySlotUI> OnSlotRightClicked;
    public event Action<InventorySlotUI> OnSlotHoverEnter;
    public event Action<InventorySlotUI> OnSlotHoverExit;

    public void Init(int index)
    {
        _slotIndex = index;
        SetSelected(false);
    }

    public void Refresh(ItemDefinition item, int count)
    {
        _currentItem = item;

        if (item == null)
        {
            iconImage.enabled = false;
            countText.enabled = false;
            return;
        }

        iconImage.enabled = true;
        iconImage.sprite = item.icon;

        if (item.stackable && count > 1)
        {
            countText.enabled = true;
            countText.text = count.ToString();
        }
        else
        {
            countText.enabled = false;
        }
    }

    public void SetSelected(bool selected)
    {
        if (selectionHighlight != null)
            selectionHighlight.enabled = selected;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Right)
            OnSlotRightClicked?.Invoke(this);
        else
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
