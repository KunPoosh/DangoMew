using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 物品注册表。集中持有所有 ItemDefinition 资产的引用，
/// 供存档系统通过 itemId 反查运行时 ScriptableObject 引用。
/// </summary>
[CreateAssetMenu(fileName = "ItemDatabase", menuName = "DangoMew/ItemDatabase")]
public class ItemDatabase : ScriptableObject
{
    [SerializeField] private ItemDefinition[] items;

    private Dictionary<string, ItemDefinition> _lookup;

    public ItemDefinition FindById(string itemId)
    {
        if (string.IsNullOrEmpty(itemId)) return null;
        EnsureLookup();
        return _lookup.GetValueOrDefault(itemId);
    }

    public IReadOnlyList<ItemDefinition> AllItems => items;

    private void EnsureLookup()
    {
        if (_lookup != null) return;

        _lookup = new Dictionary<string, ItemDefinition>();
        if (items == null) return;

        foreach (var item in items)
        {
            if (item == null || string.IsNullOrEmpty(item.itemId)) continue;

            if (!_lookup.TryAdd(item.itemId, item))
                Debug.LogWarning($"[ItemDatabase] Duplicate itemId: {item.itemId}");
        }
    }

    private void OnEnable()
    {
        _lookup = null;
    }
}
