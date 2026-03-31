using UnityEngine;
using VContainer;

/// <summary>
/// 调试用：新游戏进入 Game 场景时给背包发放起始物品。
/// 仅在 Unity Editor 生效；读档进入不会触发。
/// </summary>
public class DebugStartingItemsGiver : MonoBehaviour
{
    [SerializeField] private bool enableInEditor = true;
    [SerializeField] private bool autoEquipFirstAvailable = true;
    [SerializeField] private ItemDefinition[] startingItems;

    private InventoryService _inventory;
    private SaveService _saveService;
    private bool _applied;

    private void Awake()
    {
        var scope = FindFirstObjectByType<GameLifetimeScope>();
        if (scope?.Container == null)
            return;

        _inventory = scope.Container.Resolve<InventoryService>();
        _saveService = scope.Container.Resolve<SaveService>();
    }

    private void Start()
    {
        if (_applied)
            return;

#if !UNITY_EDITOR
        return;
#else
        if (!enableInEditor)
            return;
#endif

        if (_inventory == null || _saveService == null)
        {
            Debug.LogWarning("[DEBUG-ITEMS] Missing service injection, skip.");
            return;
        }

        if (!_saveService.IsCurrentSessionNewGame)
        {
            Debug.Log("[DEBUG-ITEMS] Session is loaded from save, skip.");
            return;
        }

        if (startingItems == null || startingItems.Length == 0)
            return;

        foreach (var item in startingItems)
        {
            if (item == null) continue;

            _inventory.AddItem(item);
            Debug.Log($"[DEBUG-ITEMS] Added item: {item.itemName}");
        }

        if (autoEquipFirstAvailable)
            TryAutoEquipFirstAvailable();

        _applied = true;
    }

    private void TryAutoEquipFirstAvailable()
    {
        for (int i = 0; i < InventoryService.InventorySize; i++)
        {
            var slot = _inventory.GetSlot(i);
            if (slot == null || slot.IsEmpty) continue;

            if (slot.Item is WeaponDefinition or ArmorDefinition or AccessoryDefinition)
            {
                if (_inventory.EquipItem(i))
                    Debug.Log($"[DEBUG-ITEMS] Auto-equipped: {slot.Item?.itemName ?? "(swapped)"}");
            }
        }
    }
}
