using UnityEngine;
using VContainer;

/// <summary>
/// 玩家拾取区域。
/// 挂在 Player 子对象 PickupZone 上，通过 Trigger 检测 WorldItem 并触发磁吸拾取。
/// </summary>
public class PlayerPickup : MonoBehaviour
{
    private InventoryService _inventory;
    private Transform _playerRoot;

    [Inject]
    public void Construct(InventoryService inventory)
    {
        _inventory = inventory;
    }

    private void Awake()
    {
        _playerRoot = transform.parent != null ? transform.parent : transform;
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (_inventory == null) return;

        if (other.TryGetComponent<WorldItem>(out var worldItem))
        {
            if (!worldItem.IsProtected)
                worldItem.StartMagnet(_playerRoot, _inventory);
        }
    }
}
