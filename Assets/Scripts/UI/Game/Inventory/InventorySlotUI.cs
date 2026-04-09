using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

/// <summary>
/// 背包单个格子的 UI。
/// 显示物品图标和堆叠数量，支持点击、悬停高亮和图标缩放。
/// </summary>
public class InventorySlotUI : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private Image iconImage;
    [SerializeField] private TextMeshProUGUI countText;
    [SerializeField] private Image selectionHighlight;

    [Header("Rarity Glow")]
    [Tooltip("稀有度光晕基础 Material（使用 DangoMew/UI/RarityGlow Shader）")]
    [SerializeField] private Material rarityGlowMaterial;

    private int _slotIndex;
    private ItemDefinition _currentItem;
    private float _iconScale = 1f;
    private float _hoverScaleMultiplier = 1.15f;

    public int SlotIndex => _slotIndex;
    public ItemDefinition CurrentItem => _currentItem;

    public event Action<InventorySlotUI> OnSlotClicked;
    public event Action<InventorySlotUI> OnSlotRightClicked;
    public event Action<InventorySlotUI> OnSlotHoverEnter;
    public event Action<InventorySlotUI> OnSlotHoverExit;

    public void Init(int index, float iconScale, float hoverScaleMultiplier)
    {
        _slotIndex = index;
        _iconScale = iconScale;
        _hoverScaleMultiplier = hoverScaleMultiplier;
        SetHighlight(false);
    }

    public void Refresh(ItemDefinition item, int count)
    {
        _currentItem = item;

        if (item == null)
        {
            iconImage.enabled = false;
            countText.enabled = false;
            RarityGlowHelper.ClearGlow(iconImage);
            return;
        }

        iconImage.enabled = true;
        iconImage.sprite = item.icon;
        ApplyIconScale();
        RarityGlowHelper.ApplyGlow(iconImage, item, rarityGlowMaterial);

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

    private void ApplyIconScale()
    {
        if (_currentItem == null) return;
        iconImage.SetNativeSize();
        float scale = _currentItem.worldDropScale * _iconScale;
        iconImage.rectTransform.sizeDelta *= scale;
    }

    public void ResetHighlight()
    {
        SetHighlight(false);
        if (iconImage != null)
            iconImage.rectTransform.localScale = Vector3.one;
    }

    private void SetHighlight(bool visible)
    {
        if (selectionHighlight != null)
            selectionHighlight.enabled = visible;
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
        SetHighlight(true);
        if (_currentItem != null)
            iconImage.rectTransform.localScale = Vector3.one * _hoverScaleMultiplier;
        OnSlotHoverEnter?.Invoke(this);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        SetHighlight(false);
        if (iconImage != null)
            iconImage.rectTransform.localScale = Vector3.one;
        OnSlotHoverExit?.Invoke(this);
    }
}
