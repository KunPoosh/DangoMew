using UnityEngine;
using UnityEngine.InputSystem;
using VContainer;

/// <summary>
/// 背包面板总控。
/// 管理开关面板、刷新格子、处理点击交互（选中→装备/使用/移动）、排序。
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

    private InventoryService _inventory;
    private PlayerInputActions _inputActions;

    private int _selectedSlotIndex = -1;
    private bool _isOpen;

    [Inject]
    public void Construct(InventoryService inventory)
    {
        _inventory = inventory;
    }

    private void Awake()
    {
        _inputActions = new PlayerInputActions();

        for (int i = 0; i < inventorySlots.Length; i++)
        {
            var slot = inventorySlots[i];
            slot.Init(i);
            slot.OnSlotClicked += HandleInventorySlotClicked;
            slot.OnSlotHoverEnter += HandleSlotHoverEnter;
            slot.OnSlotHoverExit += HandleSlotHoverExit;
        }

        foreach (var eqSlot in equipmentSlots)
        {
            eqSlot.OnSlotClicked += HandleEquipmentSlotClicked;
            eqSlot.OnSlotHoverEnter += HandleEquipSlotHoverEnter;
            eqSlot.OnSlotHoverExit += HandleSlotHoverExit;
        }

        panelRoot.SetActive(false);
        _isOpen = false;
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

    private void OnInventoryToggle(InputAction.CallbackContext context)
    {
        if (_isOpen)
            Close();
        else
            Open();
    }

    private void OnQuickUse(InputAction.CallbackContext context)
    {
        if (_isOpen) return;
        _inventory?.UseQuickSlot();
    }

    public void Open()
    {
        _isOpen = true;
        panelRoot.SetActive(true);
        ClearSelection();
        RefreshAll();
        Time.timeScale = 0f;
    }

    public void Close()
    {
        _isOpen = false;
        panelRoot.SetActive(false);
        ClearSelection();
        tooltip.Hide();
        Time.timeScale = 1f;
    }

    public void OnSortClicked()
    {
        _inventory?.SortInventory();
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

    // ── Interaction: inventory slot clicked ──

    private void HandleInventorySlotClicked(InventorySlotUI slot)
    {
        var data = _inventory.GetSlot(slot.SlotIndex);

        if (_selectedSlotIndex >= 0 && _selectedSlotIndex != slot.SlotIndex)
        {
            _inventory.MoveItem(_selectedSlotIndex, slot.SlotIndex);
            ClearSelection();
            return;
        }

        if (data == null || data.IsEmpty)
        {
            ClearSelection();
            return;
        }

        if (_selectedSlotIndex == slot.SlotIndex)
        {
            // Double click on same slot: try equip or use
            if (data.Item is WeaponDefinition or ArmorDefinition or AccessoryDefinition)
            {
                _inventory.EquipItem(slot.SlotIndex);
                ClearSelection();
                return;
            }

            if (data.Item is ConsumableDefinition)
            {
                _inventory.UseItem(slot.SlotIndex);
                ClearSelection();
                return;
            }

            ClearSelection();
            return;
        }

        // First click: select
        _selectedSlotIndex = slot.SlotIndex;
        slot.SetSelected(true);
    }

    // ── Interaction: equipment slot clicked ──

    private void HandleEquipmentSlotClicked(EquipmentSlotUI eqSlot)
    {
        // Quick-use slot: place selected consumable or unset
        if (eqSlot.Category == EquipSlotCategory.QuickUse)
        {
            if (_selectedSlotIndex >= 0)
            {
                var data = _inventory.GetSlot(_selectedSlotIndex);
                if (data != null && !data.IsEmpty && data.Item is ConsumableDefinition)
                {
                    _inventory.SetQuickSlot(_selectedSlotIndex);
                    ClearSelection();
                    return;
                }
            }

            if (eqSlot.CurrentItem != null)
            {
                _inventory.UnsetQuickSlot();
                ClearSelection();
            }
            return;
        }

        if (eqSlot.CurrentItem == null) return;

        bool success = eqSlot.Category switch
        {
            EquipSlotCategory.Weapon => _inventory.UnequipWeapon(eqSlot.SlotIndex),
            EquipSlotCategory.Armor => _inventory.UnequipArmor(eqSlot.SlotIndex),
            EquipSlotCategory.Accessory => _inventory.UnequipAccessory(eqSlot.SlotIndex),
            _ => false
        };

        if (success) ClearSelection();
    }

    // ── Tooltip ──

    private void HandleSlotHoverEnter(InventorySlotUI slot)
    {
        if (slot.CurrentItem != null)
            tooltip.Show(slot.CurrentItem, Input.mousePosition);
    }

    private void HandleEquipSlotHoverEnter(EquipmentSlotUI eqSlot)
    {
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

    // ── Selection ──

    private void ClearSelection()
    {
        if (_selectedSlotIndex >= 0 && _selectedSlotIndex < inventorySlots.Length)
            inventorySlots[_selectedSlotIndex].SetSelected(false);

        _selectedSlotIndex = -1;
    }
}
