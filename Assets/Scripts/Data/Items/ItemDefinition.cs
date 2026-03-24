using UnityEngine;

public enum ItemType
{
    Material,
    Consumable,
    Weapon,
    Accessory,
    Armor,
    Special
}

public enum ItemRarity
{
    Common,
    Rare,
    Scarce,
    Epic,
    Legendary,
    Special
}

[CreateAssetMenu(fileName = "NewItem", menuName = "DangoMew/Items/Item")]
public class ItemDefinition : ScriptableObject
{
    public string itemId;
    public string itemName;
    [TextArea] public string description;
    public Sprite icon;
    public ItemType itemType;
    public ItemRarity rarity = ItemRarity.Common;
    public bool stackable = true;
    public int maxStack = 99;
    [Tooltip("掉落到世界中时的显示缩放")]
    public float worldDropScale = 1f;
}
