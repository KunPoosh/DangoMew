using UnityEngine;
using VContainer;

/// <summary>
/// Game 场景 UI 的装配入口。
/// 负责把 Boss、Boss 血条 UI、胜利 UI 这些独立对象连起来。
/// </summary>
public class GameUIBootstrap : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private BossHealth bossHealth;
    [SerializeField] private BossUIController bossUIController;
    [SerializeField] private VictoryUIController victoryUIController;

    [Header("Debug: Starting Items (drag SOs here to test)")]
    [SerializeField] private ItemDefinition[] debugStartingItems;

    private InventoryService _inventory;

    [Inject]
    public void Construct(InventoryService inventory)
    {
        _inventory = inventory;
    }

    private void Start()
    {
        if (bossHealth == null)
            bossHealth = FindFirstObjectByType<BossHealth>();

        if (bossUIController != null)
        {
            bossUIController.BindBoss(bossHealth);
        }

        if (bossHealth != null && victoryUIController != null)
        {
            bossHealth.OnDead += HandleBossDead;
        }

        ApplyDebugStartingItems();
    }

    private void ApplyDebugStartingItems()
    {
        if (_inventory == null || debugStartingItems == null) return;

        foreach (var item in debugStartingItems)
        {
            if (item == null) continue;

            _inventory.AddItem(item);
            Debug.Log($"[Debug] Added item: {item.itemName}");
        }

        // Auto-equip: try to equip the first weapon/armor/accessory found
        for (int i = 0; i < InventoryService.InventorySize; i++)
        {
            var slot = _inventory.GetSlot(i);
            if (slot == null || slot.IsEmpty) continue;

            if (slot.Item is WeaponDefinition or ArmorDefinition or AccessoryDefinition)
            {
                if (_inventory.EquipItem(i))
                    Debug.Log($"[Debug] Auto-equipped: {slot.Item?.itemName ?? "(swapped)"}");
            }
        }
    }

    private void OnDestroy()
    {
        if (bossHealth != null)
        {
            bossHealth.OnDead -= HandleBossDead;
        }
    }

    private void HandleBossDead()
    {
        if (victoryUIController != null)
        {
            victoryUIController.Show();
        }
    }
}
