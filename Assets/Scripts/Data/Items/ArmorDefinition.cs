using UnityEngine;

public enum ArmorSlotType
{
    Helmet,
    Chestplate,
    Leggings
}

[CreateAssetMenu(fileName = "NewArmor", menuName = "DangoMew/Items/Armor")]
public class ArmorDefinition : ItemDefinition
{
    public ArmorSlotType slotType;
    public StatModifier[] statBonuses;

    private void OnEnable()
    {
        itemType = ItemType.Armor;
        stackable = false;
        maxStack = 1;
    }
}
