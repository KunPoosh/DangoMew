using UnityEngine;
using VContainer;

/// <summary>
/// 正式环境：新游戏进入 Game 场景时给背包发放起始物品。
/// 读档进入不会触发。通过 VContainer 注入服务。
/// </summary>
public class NewGameItemsGiver : MonoBehaviour
{
    [SerializeField] private bool autoEquipFirstAvailable = true;
    [SerializeField] private ItemDefinition[] startingItems;

    private InventoryService _inventory;
    private SaveService _saveService;
    private bool _applied;

    [Inject]
    public void Construct(InventoryService inventory, SaveService saveService)
    {
        _inventory = inventory;
        _saveService = saveService;
    }

    private void Start()
    {
        if (_applied) return;
        if (_inventory == null || _saveService == null) return;
        if (!_saveService.IsCurrentSessionNewGame) return;
        if (startingItems == null || startingItems.Length == 0) return;

        foreach (var item in startingItems)
        {
            if (item != null)
                _inventory.AddItem(item);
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
                _inventory.EquipItem(i);
        }
    }
}
