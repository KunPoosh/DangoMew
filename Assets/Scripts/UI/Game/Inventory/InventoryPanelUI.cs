using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;
using VContainer;

/// <summary>
/// 背包面板总控。
/// 使用拿起-放置模型：点击格子拿起物品吸附鼠标，再点击目标格子放下/交换。
/// </summary>
public class InventoryPanelUI : MonoBehaviour
{
    [Header("Panel")]
    [SerializeField] private GameObject panelRoot;

    [Header("Slots")]
    [SerializeField] private InventorySlotUI[] inventorySlots;

    [Header("Equipment")]
    [SerializeField] private EquipmentSlotUI[] equipmentSlots;

    [Header("Tooltip")]
    [SerializeField] private ItemTooltipUI tooltip;

    [Header("Cursor Item")]
    [SerializeField] private GameObject cursorItemRoot;
    [SerializeField] private Image cursorItemIcon;
    [SerializeField] private TextMeshProUGUI cursorItemCount;

    [Header("Context Menu")]
    [SerializeField] private GameObject contextMenuRoot;
    [SerializeField] private Button contextMenuDiscard;

    [Header("Sub Menu")]
    [SerializeField] private Button openSubMenuButton;
    [SerializeField] private GameObject subMenuRoot;
    [SerializeField] private Button continueButton;
    [SerializeField] private Button backToMenuButton;

    private InventoryService _inventory;
    private SceneFlowService _sceneFlow;
    private PlayerInputActions _inputActions;

    private ItemDefinition _heldItem;
    private int _heldCount;
    private bool _isOpen;
    private int _contextMenuSlotIndex = -1;
    private bool _isSubMenuOpen;

    private bool IsHolding => _heldItem != null;

    [Inject]
    public void Construct(InventoryService inventory, SceneFlowService sceneFlow)
    {
        _inventory = inventory;
        _sceneFlow = sceneFlow;
    }

    private void Awake()
    {
        _inputActions = new PlayerInputActions();

        for (int i = 0; i < inventorySlots.Length; i++)
        {
            var slot = inventorySlots[i];
            slot.Init(i);
            slot.OnSlotClicked += HandleInventorySlotClicked;
            slot.OnSlotRightClicked += HandleInventorySlotRightClicked;
            slot.OnSlotHoverEnter += HandleSlotHoverEnter;
            slot.OnSlotHoverExit += HandleSlotHoverExit;
        }

        foreach (var eqSlot in equipmentSlots)
        {
            eqSlot.OnSlotClicked += HandleEquipmentSlotClicked;
            eqSlot.OnSlotHoverEnter += HandleEquipSlotHoverEnter;
            eqSlot.OnSlotHoverExit += HandleSlotHoverExit;
        }

        if (contextMenuDiscard != null)
            contextMenuDiscard.onClick.AddListener(OnContextMenuDiscard);
        if (openSubMenuButton != null)
            openSubMenuButton.onClick.AddListener(OnOpenSubMenuClicked);
        if (continueButton != null)
            continueButton.onClick.AddListener(OnSubMenuContinueClicked);
        if (backToMenuButton != null)
            backToMenuButton.onClick.AddListener(OnSubMenuBackToMenuClicked);

        panelRoot.SetActive(false);
        if (cursorItemRoot != null)
            cursorItemRoot.SetActive(false);
        HideContextMenu();
        SetSubMenuVisible(false);
        _isOpen = false;
    }

    private void OnDestroy()
    {
        if (contextMenuDiscard != null)
            contextMenuDiscard.onClick.RemoveListener(OnContextMenuDiscard);
        if (openSubMenuButton != null)
            openSubMenuButton.onClick.RemoveListener(OnOpenSubMenuClicked);
        if (continueButton != null)
            continueButton.onClick.RemoveListener(OnSubMenuContinueClicked);
        if (backToMenuButton != null)
            backToMenuButton.onClick.RemoveListener(OnSubMenuBackToMenuClicked);
    }

    private void OnEnable()
    {
        _inputActions.Enable();
        _inputActions.UI.Inventory.performed += OnInventoryToggle;
        _inputActions.UI.QuickUse.performed += OnQuickUse;

        if (_inventory != null)
        {
            _inventory.OnInventoryChanged += RefreshAll;
            _inventory.OnEquipmentChanged += RefreshAll;
        }
    }

    private void OnDisable()
    {
        _inputActions.UI.Inventory.performed -= OnInventoryToggle;
        _inputActions.UI.QuickUse.performed -= OnQuickUse;
        _inputActions.Disable();

        if (_inventory != null)
        {
            _inventory.OnInventoryChanged -= RefreshAll;
            _inventory.OnEquipmentChanged -= RefreshAll;
        }
    }

    private void Update()
    {
        if (IsHolding && !_isSubMenuOpen && cursorItemRoot != null && cursorItemRoot.activeSelf)
            cursorItemRoot.transform.position = Input.mousePosition;
    }

    private void OnInventoryToggle(InputAction.CallbackContext context)
    {
        if (_isOpen)
            Close();
        else
            Open();
    }

    private void OnQuickUse(InputAction.CallbackContext context)
    {
        if (_isOpen || _isSubMenuOpen) return;
        _inventory?.UseQuickSlot();
    }

    public void Open()
    {
        _isOpen = true;
        panelRoot.SetActive(true);
        SetSubMenuVisible(false);
        ClearHeldItem();
        RefreshAll();
        Time.timeScale = 0f;
    }

    public void Close()
    {
        SetSubMenuVisible(false);

        if (IsHolding)
        {
            if (!_inventory.AddItem(_heldItem, _heldCount))
                _inventory.DropItem(_heldItem, _heldCount);
            ClearHeldItem();
        }

        HideContextMenu();
        _isOpen = false;
        panelRoot.SetActive(false);
        tooltip.Hide();
        Time.timeScale = 1f;
    }

    public void OnSortClicked()
    {
        if (_isSubMenuOpen) return;
        _inventory?.SortInventory();
    }

    // ── Held item ──

    private void SetHeldItem(ItemDefinition item, int count)
    {
        _heldItem = item;
        _heldCount = count;

        if (item != null && cursorItemRoot != null)
        {
            cursorItemIcon.sprite = item.icon;

            bool showCount = item.stackable && count > 1;
            cursorItemCount.enabled = showCount;
            if (showCount) cursorItemCount.text = count.ToString();

            cursorItemRoot.transform.position = Input.mousePosition;
            RefreshCursorVisual();
        }
        else
        {
            ClearHeldItem();
        }
    }

    private void ClearHeldItem()
    {
        _heldItem = null;
        _heldCount = 0;
        RefreshCursorVisual();
    }

    private void RefreshCursorVisual()
    {
        if (cursorItemRoot == null)
            return;

        bool visible = _isOpen && !_isSubMenuOpen && IsHolding;
        cursorItemRoot.SetActive(visible);
    }

    // ── Refresh ──

    private void RefreshAll()
    {
        RefreshInventorySlots();
        RefreshEquipmentSlots();
    }

    private void RefreshInventorySlots()
    {
        if (_inventory == null) return;

        for (int i = 0; i < inventorySlots.Length; i++)
        {
            var data = _inventory.GetSlot(i);
            if (data != null)
                inventorySlots[i].Refresh(data.Item, data.Count);
            else
                inventorySlots[i].Refresh(null, 0);
        }
    }

    private void RefreshEquipmentSlots()
    {
        if (_inventory == null) return;

        foreach (var eqSlot in equipmentSlots)
        {
            if (eqSlot.Category == EquipSlotCategory.QuickUse)
            {
                var qs = _inventory.GetQuickSlot();
                eqSlot.Refresh(qs.Item, false, qs.Count);
                continue;
            }

            ItemDefinition item = eqSlot.Category switch
            {
                EquipSlotCategory.Weapon => _inventory.GetWeapon(eqSlot.SlotIndex),
                EquipSlotCategory.Armor => _inventory.GetArmor(eqSlot.SlotIndex),
                EquipSlotCategory.Accessory => _inventory.GetAccessory(eqSlot.SlotIndex),
                _ => null
            };

            bool locked = eqSlot.Category == EquipSlotCategory.Accessory
                          && !_inventory.IsAccessorySlotUnlocked(eqSlot.SlotIndex);

            eqSlot.Refresh(item, locked);
        }
    }

    // ── Context Menu ──

    private void HandleInventorySlotRightClicked(InventorySlotUI slot)
    {
        if (_isSubMenuOpen) return;
        if (IsHolding) return;
        if (slot.CurrentItem == null) return;

        _contextMenuSlotIndex = slot.SlotIndex;
        ShowContextMenu();
    }

    private void ShowContextMenu()
    {
        if (_isSubMenuOpen) return;
        if (contextMenuRoot == null) return;
        contextMenuRoot.SetActive(true);
        contextMenuRoot.transform.position = Input.mousePosition;
    }

    private void HideContextMenu()
    {
        _contextMenuSlotIndex = -1;
        if (contextMenuRoot != null)
            contextMenuRoot.SetActive(false);
    }

    private void OnContextMenuDiscard()
    {
        if (_isSubMenuOpen) return;
        if (_contextMenuSlotIndex < 0) return;

        var (item, count) = _inventory.TakeFromSlot(_contextMenuSlotIndex);
        if (item != null)
            _inventory.DropItem(item, count);

        HideContextMenu();
    }

    // ── Interaction: inventory slot clicked ──

    private void HandleInventorySlotClicked(InventorySlotUI slot)
    {
        if (_isSubMenuOpen) return;
        HideContextMenu();
        if (IsHolding)
        {
            var (remaining, remainingCount) = _inventory.PutInSlot(
                slot.SlotIndex, _heldItem, _heldCount);

            if (remaining != null)
                SetHeldItem(remaining, remainingCount);
            else
                ClearHeldItem();
        }
        else
        {
            var (item, count) = _inventory.TakeFromSlot(slot.SlotIndex);
            if (item != null)
                SetHeldItem(item, count);
        }
    }

    // ── Interaction: equipment slot clicked ──

    private void HandleEquipmentSlotClicked(EquipmentSlotUI eqSlot)
    {
        if (_isSubMenuOpen) return;
        HideContextMenu();

        if (eqSlot.Category == EquipSlotCategory.QuickUse)
        {
            HandleQuickUseSlotClicked();
            return;
        }

        if (IsHolding)
        {
            var (accepted, displaced) = eqSlot.Category switch
            {
                EquipSlotCategory.Weapon => _inventory.PutInWeaponSlot(eqSlot.SlotIndex, _heldItem),
                EquipSlotCategory.Armor => _inventory.PutInArmorSlot(eqSlot.SlotIndex, _heldItem),
                EquipSlotCategory.Accessory => _inventory.PutInAccessorySlot(eqSlot.SlotIndex, _heldItem),
                _ => (false, (ItemDefinition)null)
            };

            if (!accepted) return;

            if (displaced != null)
                SetHeldItem(displaced, 1);
            else
                ClearHeldItem();
        }
        else
        {
            ItemDefinition taken = eqSlot.Category switch
            {
                EquipSlotCategory.Weapon => _inventory.TakeFromWeaponSlot(eqSlot.SlotIndex),
                EquipSlotCategory.Armor => _inventory.TakeFromArmorSlot(eqSlot.SlotIndex),
                EquipSlotCategory.Accessory => _inventory.TakeFromAccessorySlot(eqSlot.SlotIndex),
                _ => null
            };

            if (taken != null)
                SetHeldItem(taken, 1);
        }
    }

    private void HandleQuickUseSlotClicked()
    {
        if (IsHolding)
        {
            var (accepted, remaining, remainingCount) =
                _inventory.PutInQuickSlot(_heldItem, _heldCount);

            if (!accepted) return;

            if (remaining != null)
                SetHeldItem(remaining, remainingCount);
            else
                ClearHeldItem();
        }
        else
        {
            var (item, count) = _inventory.TakeFromQuickSlot();
            if (item != null)
                SetHeldItem(item, count);
        }
    }

    // ── Tooltip ──

    private void HandleSlotHoverEnter(InventorySlotUI slot)
    {
        if (_isSubMenuOpen) return;
        if (IsHolding) return;
        if (slot.CurrentItem != null)
            tooltip.Show(slot.CurrentItem, Input.mousePosition);
    }

    private void HandleEquipSlotHoverEnter(EquipmentSlotUI eqSlot)
    {
        if (_isSubMenuOpen) return;
        if (IsHolding) return;
        if (eqSlot.CurrentItem != null)
            tooltip.Show(eqSlot.CurrentItem, Input.mousePosition);
    }

    private void HandleSlotHoverExit(InventorySlotUI slot)
    {
        tooltip.Hide();
    }

    private void HandleSlotHoverExit(EquipmentSlotUI eqSlot)
    {
        tooltip.Hide();
    }

    // ── Sub Menu ──

    private void OnOpenSubMenuClicked()
    {
        SetSubMenuVisible(true);
    }

    private void OnSubMenuContinueClicked()
    {
        SetSubMenuVisible(false);
    }

    private async void OnSubMenuBackToMenuClicked()
    {
        if (_sceneFlow == null)
            return;

        Close();
        await _sceneFlow.LoadMainMenuAsync();
    }

    private void SetSubMenuVisible(bool visible)
    {
        _isSubMenuOpen = visible;

        if (subMenuRoot != null)
            subMenuRoot.SetActive(visible);

        HideContextMenu();
        tooltip.Hide();
        RefreshCursorVisual();
    }
}
