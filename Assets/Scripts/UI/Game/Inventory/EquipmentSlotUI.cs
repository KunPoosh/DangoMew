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
/// 显示已装备物品图标，支持点击、悬停高亮和图标缩放。
/// labelText 仅用于 QuickUse 栏位的堆叠数量显示。
/// </summary>
public class EquipmentSlotUI : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private Image iconImage;
    [SerializeField] private Image lockedOverlay;
    [SerializeField] private Image selectionHighlight;
    [SerializeField] private TextMeshProUGUI labelText;

    [Header("Rarity Glow")]
    [Tooltip("稀有度光晕基础 Material（使用 DangoMew/UI/RarityGlow Shader）")]
    [SerializeField] private Material rarityGlowMaterial;

    [Header("Slot Config")]
    [SerializeField] private EquipSlotCategory category;
    [SerializeField] private int slotIndex;

    private ItemDefinition _currentItem;
    private bool _isLocked;
    private float _iconScale = 1f;
    private float _hoverScaleMultiplier = 1.15f;

    public EquipSlotCategory Category => category;
    public int SlotIndex => slotIndex;
    public ItemDefinition CurrentItem => _currentItem;

    public event Action<EquipmentSlotUI> OnSlotClicked;
    public event Action<EquipmentSlotUI> OnSlotHoverEnter;
    public event Action<EquipmentSlotUI> OnSlotHoverExit;

    /// <summary>
    /// 由 InventoryPanelUI 在初始化时调用，设置图标缩放参数。
    /// </summary>
    public void SetScaleParams(float iconScale, float hoverScaleMultiplier)
    {
        _iconScale = iconScale;
        _hoverScaleMultiplier = hoverScaleMultiplier;
        SetHighlight(false);
    }

    public void Refresh(ItemDefinition item, bool locked = false, int count = 0)
    {
        _currentItem = item;
        _isLocked = locked;

        if (lockedOverlay != null)
            lockedOverlay.enabled = locked;

        // 仅 QuickUse 栏显示堆叠数量
        if (labelText != null)
        {
            bool showCount = category == EquipSlotCategory.QuickUse
                             && item != null && count > 1;
            labelText.enabled = showCount;
            if (showCount) labelText.text = count.ToString();
        }

        if (item == null)
        {
            iconImage.enabled = false;
            RarityGlowHelper.ClearGlow(iconImage);
            return;
        }

        iconImage.enabled = true;
        iconImage.sprite = item.icon;
        ApplyIconScale();
        RarityGlowHelper.ApplyGlow(iconImage, item, rarityGlowMaterial);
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
        if (_isLocked) return;
        OnSlotClicked?.Invoke(this);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!_isLocked)
        {
            SetHighlight(true);
            if (_currentItem != null)
                iconImage.rectTransform.localScale = Vector3.one * _hoverScaleMultiplier;
        }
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
