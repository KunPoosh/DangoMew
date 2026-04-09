using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// 背包与装备管理服务。
/// 管理 64 格背包、武器栏(2)、护甲栏(3)、饰品栏(10)，
/// 并在装备变化时通知 PlayerStateService 重算属性。
/// </summary>
public class InventoryService
{
    public const int InventorySize = 64;
    public const int WeaponSlotCount = 2;
    public const int ArmorSlotCount = 3;
    public const int AccessorySlotCount = 10;
    public const int DefaultUnlockedAccessorySlots = 5;

    private readonly InventorySlot[] _slots = new InventorySlot[InventorySize];
    private readonly ItemDefinition[] _weaponSlots = new ItemDefinition[WeaponSlotCount];
    private readonly ItemDefinition[] _armorSlots = new ItemDefinition[ArmorSlotCount];
    private readonly ItemDefinition[] _accessorySlots = new ItemDefinition[AccessorySlotCount];

    private readonly PlayerStateService _playerState;

    private readonly InventorySlot _quickSlot = new();

    public int UnlockedAccessorySlots { get; private set; } = DefaultUnlockedAccessorySlots;

    public event Action OnInventoryChanged;
    public event Action OnEquipmentChanged;
    public event Action<ItemDefinition, int> OnItemDropped;

    public InventoryService(PlayerStateService playerState)
    {
        _playerState = playerState;

        for (int i = 0; i < InventorySize; i++)
            _slots[i] = new InventorySlot();
    }

    // ── Inventory queries ──

    public InventorySlot GetSlot(int index)
    {
        if (index < 0 || index >= InventorySize) return null;
        return _slots[index];
    }

    public ItemDefinition GetWeapon(int index)
    {
        if (index < 0 || index >= WeaponSlotCount) return null;
        return _weaponSlots[index];
    }

    public ItemDefinition GetArmor(int index)
    {
        if (index < 0 || index >= ArmorSlotCount) return null;
        return _armorSlots[index];
    }

    public ItemDefinition GetAccessory(int index)
    {
        if (index < 0 || index >= AccessorySlotCount) return null;
        return _accessorySlots[index];
    }

    public bool IsAccessorySlotUnlocked(int index)
    {
        return index >= 0 && index < UnlockedAccessorySlots;
    }

    public InventorySlot GetQuickSlot()
    {
        return _quickSlot;
    }

    // ── Add / Remove ──

    public bool AddItem(ItemDefinition item, int count = 1)
    {
        if (item == null || count <= 0) return false;

        int remaining = count;

        if (item.stackable)
        {
            for (int i = 0; i < InventorySize && remaining > 0; i++)
            {
                if (_slots[i].Item == item && _slots[i].Count < item.maxStack)
                {
                    int canAdd = item.maxStack - _slots[i].Count;
                    int toAdd = Math.Min(canAdd, remaining);
                    _slots[i].Count += toAdd;
                    remaining -= toAdd;
                }
            }
        }

        for (int i = 0; i < InventorySize && remaining > 0; i++)
        {
            if (_slots[i].IsEmpty)
            {
                int toAdd = item.stackable ? Math.Min(item.maxStack, remaining) : 1;
                _slots[i].Item = item;
                _slots[i].Count = toAdd;
                remaining -= toAdd;
            }
        }

        if (remaining < count)
        {
            OnInventoryChanged?.Invoke();
            return remaining == 0;
        }

        return false;
    }

    public bool RemoveItem(int slotIndex, int count = 1)
    {
        if (slotIndex < 0 || slotIndex >= InventorySize) return false;

        var slot = _slots[slotIndex];
        if (slot.IsEmpty || count <= 0) return false;

        if (slot.Count < count) return false;

        slot.Count -= count;
        if (slot.Count <= 0)
            slot.Clear();

        OnInventoryChanged?.Invoke();
        return true;
    }

    // ── Move / Swap ──

    public void MoveItem(int fromIndex, int toIndex)
    {
        if (fromIndex < 0 || fromIndex >= InventorySize) return;
        if (toIndex < 0 || toIndex >= InventorySize) return;
        if (fromIndex == toIndex) return;

        var fromSlot = _slots[fromIndex];
        var toSlot = _slots[toIndex];

        // Same stackable item: merge
        if (!fromSlot.IsEmpty && !toSlot.IsEmpty
            && fromSlot.Item == toSlot.Item
            && fromSlot.Item.stackable)
        {
            int canAdd = fromSlot.Item.maxStack - toSlot.Count;
            int toMove = Math.Min(canAdd, fromSlot.Count);
            toSlot.Count += toMove;
            fromSlot.Count -= toMove;
            if (fromSlot.Count <= 0)
                fromSlot.Clear();
        }
        else
        {
            (_slots[fromIndex], _slots[toIndex]) = (_slots[toIndex], _slots[fromIndex]);
        }

        OnInventoryChanged?.Invoke();
    }

    // ── Sort ──

    public void SortInventory()
    {
        var items = _slots
            .Where(s => !s.IsEmpty)
            .Select(s => (s.Item, s.Count))
            .OrderBy(t => t.Item.itemType)
            .ThenBy(t => t.Item.itemName)
            .ThenByDescending(t => t.Count)
            .ToList();

        for (int i = 0; i < InventorySize; i++)
        {
            if (i < items.Count)
            {
                _slots[i].Item = items[i].Item;
                _slots[i].Count = items[i].Count;
            }
            else
            {
                _slots[i].Clear();
            }
        }

        OnInventoryChanged?.Invoke();
    }

    // ── Equip / Unequip ──

    public bool EquipItem(int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= InventorySize) return false;

        var slot = _slots[slotIndex];
        if (slot.IsEmpty) return false;

        var item = slot.Item;

        switch (item)
        {
            case WeaponDefinition:
            case ShieldDefinition:
                return TryEquipWeaponSlot(slotIndex);
            case ArmorDefinition armor:
                int armorIdx = (int)armor.slotType;
                return TryEquipToSpecificSlot(_armorSlots, armorIdx, slotIndex);
            case AccessoryDefinition:
                return TryEquipToArray(_accessorySlots, UnlockedAccessorySlots, slotIndex);
            default:
                return false;
        }
    }

    public bool UnequipWeapon(int equipIndex)
    {
        return UnequipFromArray(_weaponSlots, equipIndex);
    }

    public bool UnequipArmor(int equipIndex)
    {
        return UnequipFromArray(_armorSlots, equipIndex);
    }

    public bool UnequipAccessory(int equipIndex)
    {
        return UnequipFromArray(_accessorySlots, equipIndex);
    }

    /// <summary>
    /// 武器/盾牌专用装备逻辑：找到第一个兼容的空槽位装备，都满则替换槽位 0。
    /// </summary>
    private bool TryEquipWeaponSlot(int bagIndex)
    {
        var item = _slots[bagIndex].Item;

        // 找第一个兼容的空槽位
        int targetSlot = -1;
        for (int i = 0; i < WeaponSlotCount; i++)
        {
            if (_weaponSlots[i] == null && CanEquipInWeaponSlot(i, item))
            {
                targetSlot = i;
                break;
            }
        }

        // 没有空的兼容槽位 → 尝试替换槽位 0（如果兼容）
        if (targetSlot == -1)
        {
            if (CanEquipInWeaponSlot(0, item, replacing: true))
                targetSlot = 0;
            else if (CanEquipInWeaponSlot(1, item, replacing: true))
                targetSlot = 1;
            else
                return false;
        }

        return TryEquipToSpecificSlot(_weaponSlots, targetSlot, bagIndex);
    }

    /// <summary>
    /// 检查能否将物品装入指定武器槽位。
    /// replacing=true 时表示会替换掉该槽位已有物品（验证时不考虑该槽位当前内容）。
    /// </summary>
    private bool CanEquipInWeaponSlot(int index, ItemDefinition item, bool replacing = false)
    {
        int otherIndex = 1 - index;
        var otherItem = _weaponSlots[otherIndex];

        if (item is ShieldDefinition)
        {
            // 盾牌：另一槽必须为空，或为非双手共持的武器
            if (otherItem == null) return true;
            if (otherItem is ShieldDefinition) return false;
            if (otherItem is WeaponDefinition otherWeapon) return !otherWeapon.requireTwoHands;
            return false;
        }

        if (item is WeaponDefinition weapon)
        {
            if (weapon.requireTwoHands)
            {
                // 双手共持：另一槽必须为空
                return otherItem == null;
            }

            if (otherItem == null) return true;

            // 另一槽是盾牌：非双手共持的武器永远可以和盾牌共存
            if (otherItem is ShieldDefinition) return true;

            // 另一槽是武器：两者都必须允许双持
            if (otherItem is WeaponDefinition otherWeapon)
                return weapon.allowDualWield && otherWeapon.allowDualWield;

            return false;
        }

        return false;
    }

    private bool TryEquipToArray(ItemDefinition[] equipSlots, int maxSlots, int bagIndex)
    {
        int targetSlot = -1;
        for (int i = 0; i < maxSlots; i++)
        {
            if (equipSlots[i] == null)
            {
                targetSlot = i;
                break;
            }
        }

        if (targetSlot == -1)
            targetSlot = 0;

        return TryEquipToSpecificSlot(equipSlots, targetSlot, bagIndex);
    }

    private bool TryEquipToSpecificSlot(ItemDefinition[] equipSlots, int equipIndex, int bagIndex)
    {
        if (equipIndex < 0 || equipIndex >= equipSlots.Length) return false;

        var previousItem = equipSlots[equipIndex];
        equipSlots[equipIndex] = _slots[bagIndex].Item;

        _slots[bagIndex].Clear();

        if (previousItem != null)
        {
            _slots[bagIndex].Item = previousItem;
            _slots[bagIndex].Count = 1;
        }

        RecalculateEquipment();
        OnEquipmentChanged?.Invoke();
        OnInventoryChanged?.Invoke();
        return true;
    }

    private bool UnequipFromArray(ItemDefinition[] equipSlots, int equipIndex)
    {
        if (equipIndex < 0 || equipIndex >= equipSlots.Length) return false;
        if (equipSlots[equipIndex] == null) return false;

        int emptySlot = FindEmptySlot();
        if (emptySlot == -1) return false;

        _slots[emptySlot].Item = equipSlots[equipIndex];
        _slots[emptySlot].Count = 1;
        equipSlots[equipIndex] = null;

        RecalculateEquipment();
        OnEquipmentChanged?.Invoke();
        OnInventoryChanged?.Invoke();
        return true;
    }

    // ── Use consumable ──

    public bool UseItem(int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= InventorySize) return false;

        var slot = _slots[slotIndex];
        if (slot.IsEmpty) return false;

        if (slot.Item is not ConsumableDefinition consumable) return false;

        ApplyConsumable(consumable);
        RemoveItem(slotIndex, 1);
        return true;
    }

    private void ApplyConsumable(ConsumableDefinition consumable)
    {
        switch (consumable.effectType)
        {
            case ConsumableEffectType.Instant:
                _playerState.ChangeHp((int)consumable.instantValue);
                break;
            case ConsumableEffectType.Buff:
                _playerState.AddBuff(consumable.buffStat, consumable.buffValue, consumable.buffDuration);
                break;
        }
    }

    // ── Quick slot ──

    public bool SetQuickSlot(int bagIndex)
    {
        if (bagIndex < 0 || bagIndex >= InventorySize) return false;

        var slot = _slots[bagIndex];
        if (slot.IsEmpty) return false;
        if (slot.Item is not ConsumableDefinition) return false;

        if (!_quickSlot.IsEmpty)
        {
            // Same consumable: merge back first, then re-assign
            if (_quickSlot.Item == slot.Item)
            {
                int canAdd = slot.Item.maxStack - _quickSlot.Count;
                int toMove = Math.Min(canAdd, slot.Count);
                _quickSlot.Count += toMove;
                slot.Count -= toMove;
                if (slot.Count <= 0) slot.Clear();

                OnInventoryChanged?.Invoke();
                OnEquipmentChanged?.Invoke();
                return true;
            }

            // Different item: swap back to inventory first
            if (!UnsetQuickSlot()) return false;
        }

        _quickSlot.Item = slot.Item;
        _quickSlot.Count = slot.Count;
        slot.Clear();

        OnInventoryChanged?.Invoke();
        OnEquipmentChanged?.Invoke();
        return true;
    }

    public bool UseQuickSlot()
    {
        if (_quickSlot.IsEmpty) return false;
        if (_quickSlot.Item is not ConsumableDefinition consumable) return false;

        ApplyConsumable(consumable);

        _quickSlot.Count--;
        if (_quickSlot.Count <= 0)
            _quickSlot.Clear();

        OnInventoryChanged?.Invoke();
        OnEquipmentChanged?.Invoke();
        return true;
    }

    public bool UnsetQuickSlot()
    {
        if (_quickSlot.IsEmpty) return false;

        if (!AddItem(_quickSlot.Item, _quickSlot.Count)) return false;

        _quickSlot.Clear();
        OnEquipmentChanged?.Invoke();
        return true;
    }

    // ── Held-item support: atomic Take / Put ──

    public (ItemDefinition item, int count) TakeFromSlot(int index)
    {
        if (index < 0 || index >= InventorySize) return (null, 0);
        var slot = _slots[index];
        if (slot.IsEmpty) return (null, 0);

        var result = (slot.Item, slot.Count);
        slot.Clear();
        OnInventoryChanged?.Invoke();
        return result;
    }

    public (ItemDefinition remaining, int remainingCount) PutInSlot(int index, ItemDefinition item, int count)
    {
        if (index < 0 || index >= InventorySize) return (item, count);
        if (item == null || count <= 0) return (null, 0);

        var slot = _slots[index];

        if (!slot.IsEmpty && slot.Item == item && item.stackable)
        {
            int canAdd = item.maxStack - slot.Count;
            int toAdd = Math.Min(canAdd, count);
            slot.Count += toAdd;
            count -= toAdd;
            OnInventoryChanged?.Invoke();
            return count > 0 ? (item, count) : (null, 0);
        }

        if (slot.IsEmpty)
        {
            slot.Item = item;
            slot.Count = count;
            OnInventoryChanged?.Invoke();
            return (null, 0);
        }

        var prevItem = slot.Item;
        var prevCount = slot.Count;
        slot.Item = item;
        slot.Count = count;
        OnInventoryChanged?.Invoke();
        return (prevItem, prevCount);
    }

    public ItemDefinition TakeFromWeaponSlot(int index)
    {
        return TakeFromEquipArray(_weaponSlots, index);
    }

    public ItemDefinition TakeFromArmorSlot(int index)
    {
        return TakeFromEquipArray(_armorSlots, index);
    }

    public ItemDefinition TakeFromAccessorySlot(int index)
    {
        if (!IsAccessorySlotUnlocked(index)) return null;
        return TakeFromEquipArray(_accessorySlots, index);
    }

    public (bool accepted, ItemDefinition displaced) PutInWeaponSlot(int index, ItemDefinition item)
    {
        if (item is not WeaponDefinition && item is not ShieldDefinition) return (false, null);
        if (index < 0 || index >= WeaponSlotCount) return (false, null);
        if (!CanEquipInWeaponSlot(index, item)) return (false, null);
        return PutInEquipArray(_weaponSlots, index, item);
    }

    public (bool accepted, ItemDefinition displaced) PutInArmorSlot(int index, ItemDefinition item)
    {
        if (item is not ArmorDefinition armor) return (false, null);
        if ((int)armor.slotType != index) return (false, null);
        if (index < 0 || index >= ArmorSlotCount) return (false, null);
        return PutInEquipArray(_armorSlots, index, item);
    }

    public (bool accepted, ItemDefinition displaced) PutInAccessorySlot(int index, ItemDefinition item)
    {
        if (item is not AccessoryDefinition) return (false, null);
        if (!IsAccessorySlotUnlocked(index)) return (false, null);
        return PutInEquipArray(_accessorySlots, index, item);
    }

    private ItemDefinition TakeFromEquipArray(ItemDefinition[] slots, int index)
    {
        if (index < 0 || index >= slots.Length) return null;
        if (slots[index] == null) return null;

        var item = slots[index];
        slots[index] = null;
        RecalculateEquipment();
        OnEquipmentChanged?.Invoke();
        return item;
    }

    private (bool accepted, ItemDefinition displaced) PutInEquipArray(
        ItemDefinition[] slots, int index, ItemDefinition item)
    {
        if (index < 0 || index >= slots.Length) return (false, null);

        var displaced = slots[index];
        slots[index] = item;
        RecalculateEquipment();
        OnEquipmentChanged?.Invoke();
        return (true, displaced);
    }

    public (ItemDefinition item, int count) TakeFromQuickSlot()
    {
        if (_quickSlot.IsEmpty) return (null, 0);
        var result = (_quickSlot.Item, _quickSlot.Count);
        _quickSlot.Clear();
        OnEquipmentChanged?.Invoke();
        return result;
    }

    public (bool accepted, ItemDefinition remaining, int remainingCount) PutInQuickSlot(
        ItemDefinition item, int count)
    {
        if (item is not ConsumableDefinition) return (false, null, 0);

        if (!_quickSlot.IsEmpty && _quickSlot.Item == item)
        {
            int canAdd = item.maxStack - _quickSlot.Count;
            int toAdd = Math.Min(canAdd, count);
            _quickSlot.Count += toAdd;
            count -= toAdd;
            OnEquipmentChanged?.Invoke();
            return count > 0 ? (true, item, count) : (true, null, 0);
        }

        var displaced = _quickSlot.IsEmpty ? null : _quickSlot.Item;
        var displacedCount = _quickSlot.Count;
        _quickSlot.Item = item;
        _quickSlot.Count = count;
        OnEquipmentChanged?.Invoke();

        if (displaced != null)
            return (true, displaced, displacedCount);
        return (true, null, 0);
    }

    public void DropItem(ItemDefinition item, int count)
    {
        OnItemDropped?.Invoke(item, count);
    }

    // ── Accessory unlock ──

    public void UnlockAccessorySlot()
    {
        if (UnlockedAccessorySlots < AccessorySlotCount)
            UnlockedAccessorySlots++;
    }

    // ── Equipment stat recalculation ──

    private void RecalculateEquipment()
    {
        var allModifiers = new List<StatModifier>();
        var allAbilities = new HashSet<PlayerAbility>();

        foreach (var weapon in _weaponSlots)
        {
            if (weapon is WeaponDefinition w)
            {
                if (w.statBonuses != null)
                    allModifiers.AddRange(w.statBonuses);
                AddAbilities(allAbilities, w.grantedAbilities);
            }
            else if (weapon is ShieldDefinition s)
            {
                if (s.statBonuses != null)
                    allModifiers.AddRange(s.statBonuses);
                AddAbilities(allAbilities, s.grantedAbilities);
            }
        }

        foreach (var armor in _armorSlots)
            if (armor is ArmorDefinition a)
            {
                if (a.statBonuses != null)
                    allModifiers.AddRange(a.statBonuses);
                AddAbilities(allAbilities, a.grantedAbilities);
            }

        for (int i = 0; i < UnlockedAccessorySlots; i++)
            if (_accessorySlots[i] is AccessoryDefinition acc)
            {
                if (acc.statBonuses != null)
                    allModifiers.AddRange(acc.statBonuses);
                AddAbilities(allAbilities, acc.grantedAbilities);
            }

        _playerState.RecalculateEquipment(allModifiers, allAbilities);
    }

    private static void AddAbilities(HashSet<PlayerAbility> target, PlayerAbility[] source)
    {
        if (target == null || source == null) return;

        foreach (var ability in source)
            if (ability != PlayerAbility.None)
                target.Add(ability);
    }

    // ── Helpers ──

    private int FindEmptySlot()
    {
        for (int i = 0; i < InventorySize; i++)
            if (_slots[i].IsEmpty)
                return i;
        return -1;
    }

    // ── Save / Load ──

    public InventorySaveData ExportSaveData()
    {
        var data = new InventorySaveData
        {
            bagSlots = new SlotSaveData[InventorySize],
            weaponSlotItemIds = new string[WeaponSlotCount],
            armorSlotItemIds = new string[ArmorSlotCount],
            accessorySlotItemIds = new string[AccessorySlotCount],
            quickSlot = new SlotSaveData(),
            unlockedAccessorySlots = UnlockedAccessorySlots
        };

        for (int i = 0; i < InventorySize; i++)
        {
            data.bagSlots[i] = new SlotSaveData
            {
                itemId = _slots[i].IsEmpty ? null : _slots[i].Item.itemId,
                count = _slots[i].Count
            };
        }

        for (int i = 0; i < WeaponSlotCount; i++)
            data.weaponSlotItemIds[i] = _weaponSlots[i] != null ? _weaponSlots[i].itemId : null;

        for (int i = 0; i < ArmorSlotCount; i++)
            data.armorSlotItemIds[i] = _armorSlots[i] != null ? _armorSlots[i].itemId : null;

        for (int i = 0; i < AccessorySlotCount; i++)
            data.accessorySlotItemIds[i] = _accessorySlots[i] != null ? _accessorySlots[i].itemId : null;

        data.quickSlot.itemId = _quickSlot.IsEmpty ? null : _quickSlot.Item.itemId;
        data.quickSlot.count = _quickSlot.Count;

        return data;
    }

    public void ImportSaveData(InventorySaveData data, ItemDatabase itemDb)
    {
        if (data == null || itemDb == null) return;

        for (int i = 0; i < InventorySize; i++)
            _slots[i].Clear();

        for (int i = 0; i < WeaponSlotCount; i++)
            _weaponSlots[i] = null;

        for (int i = 0; i < ArmorSlotCount; i++)
            _armorSlots[i] = null;

        for (int i = 0; i < AccessorySlotCount; i++)
            _accessorySlots[i] = null;

        _quickSlot.Clear();

        if (data.bagSlots != null)
        {
            int count = System.Math.Min(data.bagSlots.Length, InventorySize);
            for (int i = 0; i < count; i++)
            {
                var slot = data.bagSlots[i];
                if (string.IsNullOrEmpty(slot?.itemId)) continue;

                var item = itemDb.FindById(slot.itemId);
                if (item == null) continue;

                _slots[i].Item = item;
                _slots[i].Count = slot.count;
            }
        }

        if (data.weaponSlotItemIds != null)
        {
            int count = System.Math.Min(data.weaponSlotItemIds.Length, WeaponSlotCount);
            for (int i = 0; i < count; i++)
                _weaponSlots[i] = itemDb.FindById(data.weaponSlotItemIds[i]);
        }

        if (data.armorSlotItemIds != null)
        {
            int count = System.Math.Min(data.armorSlotItemIds.Length, ArmorSlotCount);
            for (int i = 0; i < count; i++)
                _armorSlots[i] = itemDb.FindById(data.armorSlotItemIds[i]);
        }

        if (data.accessorySlotItemIds != null)
        {
            int count = System.Math.Min(data.accessorySlotItemIds.Length, AccessorySlotCount);
            for (int i = 0; i < count; i++)
                _accessorySlots[i] = itemDb.FindById(data.accessorySlotItemIds[i]);
        }

        if (data.quickSlot != null && !string.IsNullOrEmpty(data.quickSlot.itemId))
        {
            var qItem = itemDb.FindById(data.quickSlot.itemId);
            if (qItem != null)
            {
                _quickSlot.Item = qItem;
                _quickSlot.Count = data.quickSlot.count;
            }
        }

        UnlockedAccessorySlots = data.unlockedAccessorySlots > 0
            ? data.unlockedAccessorySlots
            : DefaultUnlockedAccessorySlots;

        RecalculateEquipment();
        OnInventoryChanged?.Invoke();
        OnEquipmentChanged?.Invoke();
    }

    // ── Reset ──

    public void ResetForNewGame()
    {
        for (int i = 0; i < InventorySize; i++)
            _slots[i].Clear();

        for (int i = 0; i < WeaponSlotCount; i++)
            _weaponSlots[i] = null;

        for (int i = 0; i < ArmorSlotCount; i++)
            _armorSlots[i] = null;

        for (int i = 0; i < AccessorySlotCount; i++)
            _accessorySlots[i] = null;

        _quickSlot.Clear();
        UnlockedAccessorySlots = DefaultUnlockedAccessorySlots;

        RecalculateEquipment();
        OnInventoryChanged?.Invoke();
        OnEquipmentChanged?.Invoke();
    }
}

/// <summary>
/// 背包单个格子的数据。
/// </summary>
public class InventorySlot
{
    public ItemDefinition Item;
    public int Count;

    public bool IsEmpty => Item == null || Count <= 0;

    public void Clear()
    {
        Item = null;
        Count = 0;
    }
}
