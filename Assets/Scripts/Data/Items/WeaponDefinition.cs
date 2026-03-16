using UnityEngine;

[CreateAssetMenu(fileName = "NewWeapon", menuName = "DangoMew/Items/Weapon")]
public class WeaponDefinition : ItemDefinition
{
    public StatModifier[] statBonuses;

    private void OnEnable()
    {
        itemType = ItemType.Weapon;
        stackable = false;
        maxStack = 1;
    }
}
