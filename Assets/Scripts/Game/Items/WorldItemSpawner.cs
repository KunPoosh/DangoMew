using UnityEngine;
using VContainer;

/// <summary>
/// 掉落物生成器。
/// 监听 InventoryService.OnItemDropped 在玩家位置生成掉落物，
/// 也提供公开方法供敌人死亡等场景直接调用。
/// </summary>
public class WorldItemSpawner : MonoBehaviour
{
    [Header("Prefab")]
    [SerializeField] private WorldItem worldItemPrefab;

    [Header("Drop Velocity")]
    [SerializeField] private float dropHorizontalMin = 3f;
    [SerializeField] private float dropHorizontalMax = 5f;
    [SerializeField] private float dropVertical = 5f;

    private InventoryService _inventory;
    private PlayerController _player;

    [Inject]
    public void Construct(InventoryService inventory, PlayerController player)
    {
        _inventory = inventory;
        _player = player;
    }

    private void OnEnable()
    {
        if (_inventory != null)
            _inventory.OnItemDropped += HandleItemDropped;
    }

    private void OnDisable()
    {
        if (_inventory != null)
            _inventory.OnItemDropped -= HandleItemDropped;
    }

    private void HandleItemDropped(ItemDefinition item, int count)
    {
        if (_player == null || worldItemPrefab == null) return;

        Vector2 pos = _player.transform.position;
        float dir = _player.IsFacingRight ? 1f : -1f;
        float hSpeed = Random.Range(dropHorizontalMin, dropHorizontalMax) * dir;
        var velocity = new Vector2(hSpeed, dropVertical);

        SpawnDrop(item, count, pos, velocity);
    }

    public void SpawnDrop(ItemDefinition item, int count, Vector2 position, Vector2 velocity)
    {
        if (worldItemPrefab == null || item == null) return;

        if (!item.stackable && count > 1)
        {
            for (int i = 0; i < count; i++)
            {
                var jitter = new Vector2(Random.Range(-0.5f, 0.5f), Random.Range(0f, 1f));
                SpawnSingle(item, 1, position, velocity + jitter);
            }
            return;
        }

        SpawnSingle(item, count, position, velocity);
    }

    private void SpawnSingle(ItemDefinition item, int count, Vector2 position, Vector2 velocity)
    {
        var worldItem = Instantiate(worldItemPrefab, position, Quaternion.identity);
        worldItem.Init(item, count);

        var rb = worldItem.GetComponent<Rigidbody2D>();
        if (rb != null)
            rb.linearVelocity = velocity;
    }
}
