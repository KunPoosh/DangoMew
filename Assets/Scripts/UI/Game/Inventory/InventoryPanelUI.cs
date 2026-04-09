using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;
using VContainer;

/// <summary>
/// 背包面板总控。
/// 使用拿起-放置模型：点击格子拿起物品吸附鼠标，再点击目标格子放下/交换。
/// 支持按住 QuickAction 快捷装备/卸下，自动暂停切换，图标缩放显示。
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

    [Header("Toolbar")]
    [SerializeField] private Button sortButton;
    [SerializeField] private Button autoPauseButton;
    [SerializeField] private TextMeshProUGUI autoPauseLabel;

    [Header("Settings")]
    [SerializeField] private Button settingsButton;
    [SerializeField] private GameObject settingsPanelRoot;
    [SerializeField] private SettingsPanelUI settingsPanelUI;

    [Header("Sub Menu")]
    [SerializeField] private Button openSubMenuButton;
    [SerializeField] private GameObject subMenuRoot;
    [SerializeField] private Button continueButton;
    [SerializeField] private Button backToMenuButton;

    [Header("Panel Background")]
    [Tooltip("PanelRoot/Background Image，自动暂停关闭时变透明")]
    [SerializeField] private Image panelBackground;

    [Header("Panel Fade")]
    [SerializeField] private CanvasGroup panelRootGroup;
    [SerializeField] private CanvasGroup subMenuRootGroup;
    [SerializeField] private CanvasGroup settingsPanelRootGroup;
    [SerializeField] private float panelFadeDuration = 0.15f;

    [Header("Inventory SFX")]
    [SerializeField] private AudioClip openBagClip;
    [SerializeField] private AudioClip closeBagClip;
    [SerializeField] private AudioClip pickupClip;
    [SerializeField] private AudioClip placeClip;
    [SerializeField] private AudioClip equipClip;

    [Header("Icon Display")]
    [Tooltip("背包图标缩放系数：最终大小 = 原始像素 × worldDropScale × 此值")]
    [SerializeField] private float inventoryIconScale = 0.5f;
    [Tooltip("鼠标悬停时图标额外放大倍率")]
    [SerializeField] private float hoverIconScaleMultiplier = 1.15f;

    private InventoryService _inventory;
    private SceneFlowService _sceneFlow;
    private PlayerInputActions _inputActions;

    private ItemDefinition _heldItem;
    private int _heldCount;
    private bool _isOpen;
    private int _contextMenuSlotIndex = -1;
    private bool _isSubMenuOpen;
    private bool _autoPause = true;
    private bool _isPaused;
    private float _bgOriginalAlpha;
    private Coroutine _bgFadeCoroutine;

    private bool IsHolding => _heldItem != null;
    private bool IsQuickActionHeld => _inputActions.UI.QuickAction.IsPressed();

    /// <summary>
    /// 自动暂停开关，供外部（存档等）读写。
    /// </summary>
    public bool AutoPause
    {
        get => _autoPause;
        set
        {
            _autoPause = value;
            UpdateAutoPauseVisual();
            if (_isOpen)
                ApplyPauseState();
        }
    }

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
            slot.Init(i, inventoryIconScale, hoverIconScaleMultiplier);
            slot.OnSlotClicked += HandleInventorySlotClicked;
            slot.OnSlotRightClicked += HandleInventorySlotRightClicked;
            slot.OnSlotHoverEnter += HandleSlotHoverEnter;
            slot.OnSlotHoverExit += HandleSlotHoverExit;
        }

        foreach (var eqSlot in equipmentSlots)
        {
            eqSlot.SetScaleParams(inventoryIconScale, hoverIconScaleMultiplier);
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
        if (sortButton != null)
            sortButton.onClick.AddListener(OnSortClicked);
        if (autoPauseButton != null)
            autoPauseButton.onClick.AddListener(OnAutoPauseClicked);
        if (settingsButton != null)
            settingsButton.onClick.AddListener(OnSettingsClicked);
        if (settingsPanelUI != null)
            settingsPanelUI.OnBackRequested += OnSettingsBack;

        if (panelBackground != null)
            _bgOriginalAlpha = panelBackground.color.a;

        panelRoot.SetActive(false);
        if (settingsPanelRoot != null)
            settingsPanelRoot.SetActive(false);
        if (cursorItemRoot != null)
            cursorItemRoot.SetActive(false);
        HideContextMenu();
        SetSubMenuVisible(false);
        UpdateAutoPauseVisual();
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
        if (sortButton != null)
            sortButton.onClick.RemoveListener(OnSortClicked);
        if (autoPauseButton != null)
            autoPauseButton.onClick.RemoveListener(OnAutoPauseClicked);
        if (settingsButton != null)
            settingsButton.onClick.RemoveListener(OnSettingsClicked);
        if (settingsPanelUI != null)
            settingsPanelUI.OnBackRequested -= OnSettingsBack;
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

    // ── Open / Close ──

    public void Open()
    {
        _isOpen = true;
        SetSubMenuVisible(false);
        ClearHeldItem();
        FadeIn(panelRoot, panelRootGroup);
        RefreshAll();
        ClearAllHighlights();
        ApplyPauseState();
        CursorManager.Instance?.SetGameCursorVisible(true);
        if (openBagClip != null)
            AudioService.Instance?.PlaySFX(openBagClip);
    }

    public void Close()
    {
        SetSubMenuVisible(false);
        OnSettingsBack();

        if (IsHolding)
        {
            if (!_inventory.AddItem(_heldItem, _heldCount))
                _inventory.DropItem(_heldItem, _heldCount);
            ClearHeldItem();
        }

        HideContextMenu();
        _isOpen = false;
        tooltip.Hide();
        FadeOut(panelRoot, panelRootGroup);
        CursorManager.Instance?.SetGameCursorVisible(false);
        if (closeBagClip != null)
            AudioService.Instance?.PlaySFX(closeBagClip);

        if (_isPaused)
        {
            Time.timeScale = 1f;
            _isPaused = false;
        }
    }

    private void ClearAllHighlights()
    {
        foreach (var slot in inventorySlots)
            slot.ResetHighlight();
        foreach (var eqSlot in equipmentSlots)
            eqSlot.ResetHighlight();
    }

    // ── Auto Pause ──

    private void OnAutoPauseClicked()
    {
        AutoPause = !_autoPause;
    }

    private void ApplyPauseState()
    {
        if (_autoPause)
        {
            Time.timeScale = 0f;
            _isPaused = true;
        }
        else
        {
            Time.timeScale = 1f;
            _isPaused = false;
        }
    }

    private void UpdateAutoPauseVisual()
    {
        if (autoPauseLabel != null)
            autoPauseLabel.text = _autoPause ? "自动暂停：是" : "自动暂停：否";

        if (panelBackground != null)
        {
            float targetAlpha = _autoPause ? _bgOriginalAlpha : 0f;

            if (_bgFadeCoroutine != null)
                StopCoroutine(_bgFadeCoroutine);

            // 面板未激活时直接设值，不走协程
            if (!panelRoot.activeSelf)
            {
                Color c = panelBackground.color;
                c.a = targetAlpha;
                panelBackground.color = c;
            }
            else
            {
                _bgFadeCoroutine = StartCoroutine(BgFadeRoutine(panelBackground.color.a, targetAlpha));
            }
        }
    }

    private IEnumerator BgFadeRoutine(float from, float to)
    {
        float elapsed = 0f;
        while (elapsed < panelFadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float a = Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / panelFadeDuration));
            Color c = panelBackground.color;
            c.a = a;
            panelBackground.color = c;
            yield return null;
        }

        Color final_ = panelBackground.color;
        final_.a = to;
        panelBackground.color = final_;
        _bgFadeCoroutine = null;
    }

    // ── Sort ──

    private void OnSortClicked()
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
            cursorItemIcon.SetNativeSize();
            float scale = item.worldDropScale * inventoryIconScale;
            cursorItemIcon.rectTransform.sizeDelta *= scale;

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

        // 手持物品时正常放置（忽略快捷操作）
        if (IsHolding)
        {
            var (remaining, remainingCount) = _inventory.PutInSlot(
                slot.SlotIndex, _heldItem, _heldCount);

            if (remaining != null)
            {
                // 替换（放下的同时拿起了另一个）→ 只播拿起
                SetHeldItem(remaining, remainingCount);
                PlayPickupSFX();
            }
            else
            {
                // 纯放下
                ClearHeldItem();
                PlayPlaceSFX();
            }
            return;
        }

        // 没有手持物品：尝试快捷装备
        if (IsQuickActionHeld && slot.CurrentItem != null)
        {
            if (TryQuickEquip(slot.SlotIndex, slot.CurrentItem))
            {
                PlayEquipSFX();
                return;
            }
            // 不可装备的物品降级为普通拿起
        }

        // 普通拿起
        var (item, count) = _inventory.TakeFromSlot(slot.SlotIndex);
        if (item != null)
        {
            SetHeldItem(item, count);
            PlayPickupSFX();
        }
    }

    // ── Interaction: equipment slot clicked ──

    private void HandleEquipmentSlotClicked(EquipmentSlotUI eqSlot)
    {
        if (_isSubMenuOpen) return;
        HideContextMenu();

        // 手持物品时正常装备/放置（忽略快捷操作）
        if (IsHolding)
        {
            HandleEquipmentSlotPlace(eqSlot);
            return;
        }

        // 没有手持物品：尝试快捷卸下到背包
        if (IsQuickActionHeld && eqSlot.CurrentItem != null)
        {
            if (TryQuickUnequip(eqSlot))
            {
                PlayEquipSFX();
                return;
            }
            // 背包满时降级为普通拿起
        }

        // 普通拿起（从装备栏取出）
        HandleEquipmentSlotTake(eqSlot);
    }

    private void HandleEquipmentSlotPlace(EquipmentSlotUI eqSlot)
    {
        if (eqSlot.Category == EquipSlotCategory.QuickUse)
        {
            var (accepted, remaining, remainingCount) =
                _inventory.PutInQuickSlot(_heldItem, _heldCount);

            if (!accepted) return;

            PlayEquipSFX();
            if (remaining != null)
                SetHeldItem(remaining, remainingCount);
            else
                ClearHeldItem();
            return;
        }

        var (acc, displaced) = eqSlot.Category switch
        {
            EquipSlotCategory.Weapon => _inventory.PutInWeaponSlot(eqSlot.SlotIndex, _heldItem),
            EquipSlotCategory.Armor => _inventory.PutInArmorSlot(eqSlot.SlotIndex, _heldItem),
            EquipSlotCategory.Accessory => _inventory.PutInAccessorySlot(eqSlot.SlotIndex, _heldItem),
            _ => (false, (ItemDefinition)null)
        };

        if (!acc) return;

        PlayEquipSFX();
        if (displaced != null)
            SetHeldItem(displaced, 1);
        else
            ClearHeldItem();
    }

    private void HandleEquipmentSlotTake(EquipmentSlotUI eqSlot)
    {
        if (eqSlot.Category == EquipSlotCategory.QuickUse)
        {
            var (item, count) = _inventory.TakeFromQuickSlot();
            if (item != null)
            {
                SetHeldItem(item, count);
                PlayEquipSFX();
            }
            return;
        }

        ItemDefinition taken = eqSlot.Category switch
        {
            EquipSlotCategory.Weapon => _inventory.TakeFromWeaponSlot(eqSlot.SlotIndex),
            EquipSlotCategory.Armor => _inventory.TakeFromArmorSlot(eqSlot.SlotIndex),
            EquipSlotCategory.Accessory => _inventory.TakeFromAccessorySlot(eqSlot.SlotIndex),
            _ => null
        };

        if (taken != null)
        {
            SetHeldItem(taken, 1);
            PlayEquipSFX();
        }
    }

    // ── Quick Equip / Unequip ──

    /// <summary>
    /// 快捷装备：从背包格自动装备到对应装备栏。
    /// 被替换的物品放回原背包格。
    /// </summary>
    private bool TryQuickEquip(int bagSlotIndex, ItemDefinition item)
    {
        switch (item)
        {
            case WeaponDefinition:
            case ShieldDefinition:
            {
                int target = FindEmptyEquipSlot(EquipSlotCategory.Weapon);
                if (target == -1) target = 0;
                return DoQuickEquip(bagSlotIndex, EquipSlotCategory.Weapon, target);
            }
            case ArmorDefinition armor:
            {
                int target = (int)armor.slotType;
                return DoQuickEquip(bagSlotIndex, EquipSlotCategory.Armor, target);
            }
            case AccessoryDefinition:
            {
                int target = FindEmptyEquipSlot(EquipSlotCategory.Accessory);
                if (target == -1) target = 0;
                return DoQuickEquip(bagSlotIndex, EquipSlotCategory.Accessory, target);
            }
            case ConsumableDefinition:
                return DoQuickEquipQuickSlot(bagSlotIndex);
            default:
                return false; // 不可装备，降级为普通拿起
        }
    }

    private int FindEmptyEquipSlot(EquipSlotCategory category)
    {
        int count = category switch
        {
            EquipSlotCategory.Weapon => InventoryService.WeaponSlotCount,
            EquipSlotCategory.Accessory => _inventory.UnlockedAccessorySlots,
            _ => 0
        };

        for (int i = 0; i < count; i++)
        {
            ItemDefinition equipped = category switch
            {
                EquipSlotCategory.Weapon => _inventory.GetWeapon(i),
                EquipSlotCategory.Accessory => _inventory.GetAccessory(i),
                _ => null
            };
            if (equipped == null) return i;
        }
        return -1;
    }

    private bool DoQuickEquip(int bagSlotIndex, EquipSlotCategory category, int equipIndex)
    {
        var (item, count) = _inventory.TakeFromSlot(bagSlotIndex);
        if (item == null) return false;

        var (accepted, displaced) = category switch
        {
            EquipSlotCategory.Weapon => _inventory.PutInWeaponSlot(equipIndex, item),
            EquipSlotCategory.Armor => _inventory.PutInArmorSlot(equipIndex, item),
            EquipSlotCategory.Accessory => _inventory.PutInAccessorySlot(equipIndex, item),
            _ => (false, (ItemDefinition)null)
        };

        if (!accepted)
        {
            // 装备失败，放回原位
            _inventory.PutInSlot(bagSlotIndex, item, count);
            return false;
        }

        // 被替换的装备放回原来的背包格
        if (displaced != null)
            _inventory.PutInSlot(bagSlotIndex, displaced, 1);

        return true;
    }

    private bool DoQuickEquipQuickSlot(int bagSlotIndex)
    {
        var (item, count) = _inventory.TakeFromSlot(bagSlotIndex);
        if (item == null) return false;

        var (accepted, remaining, remainingCount) = _inventory.PutInQuickSlot(item, count);
        if (!accepted)
        {
            _inventory.PutInSlot(bagSlotIndex, item, count);
            return false;
        }

        // 被替换出来的消耗品放回原背包格
        if (remaining != null)
            _inventory.PutInSlot(bagSlotIndex, remaining, remainingCount);

        return true;
    }

    /// <summary>
    /// 快捷卸下：从装备栏卸下到背包空格。
    /// 背包满时返回 false，调用方降级为普通拿起。
    /// </summary>
    private bool TryQuickUnequip(EquipmentSlotUI eqSlot)
    {
        if (eqSlot.Category == EquipSlotCategory.QuickUse)
            return _inventory.UnsetQuickSlot();

        return eqSlot.Category switch
        {
            EquipSlotCategory.Weapon => _inventory.UnequipWeapon(eqSlot.SlotIndex),
            EquipSlotCategory.Armor => _inventory.UnequipArmor(eqSlot.SlotIndex),
            EquipSlotCategory.Accessory => _inventory.UnequipAccessory(eqSlot.SlotIndex),
            _ => false
        };
    }

    // ── Tooltip ──

    private void HandleSlotHoverEnter(InventorySlotUI slot)
    {
        if (_isSubMenuOpen) return;
        if (IsHolding) return;
        if (slot.CurrentItem != null)
            tooltip.Show(slot.CurrentItem);
    }

    private void HandleEquipSlotHoverEnter(EquipmentSlotUI eqSlot)
    {
        if (_isSubMenuOpen) return;
        if (IsHolding) return;
        if (eqSlot.CurrentItem != null)
            tooltip.Show(eqSlot.CurrentItem);
    }

    private void HandleSlotHoverExit(InventorySlotUI slot)
    {
        tooltip.Hide();
    }

    private void HandleSlotHoverExit(EquipmentSlotUI eqSlot)
    {
        tooltip.Hide();
    }

    // ── Settings Panel ──

    private void OnSettingsClicked()
    {
        SetSubMenuVisible(false);
        ShowSettingsPanel();
    }

    private void ShowSettingsPanel()
    {
        settingsPanelUI?.RefreshFromService();
        FadeIn(settingsPanelRoot, settingsPanelRootGroup);

        HideContextMenu();
        tooltip.Hide();
    }

    private void OnSettingsBack()
    {
        FadeOut(settingsPanelRoot, settingsPanelRootGroup);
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

        if (visible)
            FadeIn(subMenuRoot, subMenuRootGroup);
        else
            FadeOut(subMenuRoot, subMenuRootGroup);

        HideContextMenu();
        tooltip.Hide();
        RefreshCursorVisual();
    }

    // ── Panel Fade ──

    private Coroutine _panelFadeCoroutine;
    private Coroutine _subMenuFadeCoroutine;
    private Coroutine _settingsFadeCoroutine;

    private void FadeIn(GameObject root, CanvasGroup group)
    {
        if (root == null) return;
        root.SetActive(true);

        if (group != null)
        {
            ref Coroutine co = ref GetFadeCoroutineRef(root);
            if (co != null) StopCoroutine(co);
            co = StartCoroutine(FadeRoutine(group, 0f, 1f, panelFadeDuration, null));
        }
    }

    private void FadeOut(GameObject root, CanvasGroup group, System.Action onComplete = null)
    {
        if (root == null || !root.activeSelf)
        {
            onComplete?.Invoke();
            return;
        }

        if (group != null)
        {
            ref Coroutine co = ref GetFadeCoroutineRef(root);
            if (co != null) StopCoroutine(co);
            co = StartCoroutine(FadeRoutine(group, 1f, 0f, panelFadeDuration, () =>
            {
                root.SetActive(false);
                onComplete?.Invoke();
            }));
        }
        else
        {
            root.SetActive(false);
            onComplete?.Invoke();
        }
    }

    private ref Coroutine GetFadeCoroutineRef(GameObject root)
    {
        if (root == subMenuRoot) return ref _subMenuFadeCoroutine;
        if (root == settingsPanelRoot) return ref _settingsFadeCoroutine;
        return ref _panelFadeCoroutine;
    }

    private IEnumerator FadeRoutine(CanvasGroup group, float from, float to, float duration, System.Action onComplete)
    {
        float elapsed = 0f;
        group.alpha = from;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            group.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / duration));
            yield return null;
        }

        group.alpha = to;
        onComplete?.Invoke();
    }

    // ── Inventory SFX ──

    private void PlayPickupSFX()
    {
        if (pickupClip != null)
            AudioService.Instance?.PlaySFX(pickupClip);
    }

    private void PlayPlaceSFX()
    {
        if (placeClip != null)
            AudioService.Instance?.PlaySFX(placeClip);
    }

    private void PlayEquipSFX()
    {
        if (equipClip != null)
            AudioService.Instance?.PlaySFX(equipClip);
    }
}
