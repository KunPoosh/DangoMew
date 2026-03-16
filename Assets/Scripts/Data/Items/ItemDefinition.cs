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

[CreateAssetMenu(fileName = "NewItem", menuName = "DangoMew/Items/Item")]
public class ItemDefinition : ScriptableObject
{
    public string itemId;
    public string itemName;
    [TextArea] public string description;
    public Sprite icon;
    public ItemType itemType;
    public bool stackable = true;
    public int maxStack = 99;
}
