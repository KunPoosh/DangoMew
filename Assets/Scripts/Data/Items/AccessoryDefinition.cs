using UnityEngine;

[CreateAssetMenu(fileName = "NewAccessory", menuName = "DangoMew/Items/Accessory")]
public class AccessoryDefinition : ItemDefinition
{
    public StatModifier[] statBonuses;
    public PlayerAbility[] grantedAbilities;

    private void OnEnable()
    {
        itemType = ItemType.Accessory;
        stackable = false;
        maxStack = 1;
    }
}
