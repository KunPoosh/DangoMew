using UnityEngine;

[CreateAssetMenu(fileName = "NewAccessory", menuName = "DangoMew/Items/Accessory")]
public class AccessoryDefinition : ItemDefinition
{
    public StatModifier[] statBonuses;

    private void OnEnable()
    {
        itemType = ItemType.Accessory;
        stackable = false;
        maxStack = 1;
    }
}
