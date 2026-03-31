using UnityEngine;

[CreateAssetMenu(fileName = "NewWeapon", menuName = "DangoMew/Items/Weapon")]
public class WeaponDefinition : ItemDefinition
{
    public StatModifier[] statBonuses;
    public PlayerAbility[] grantedAbilities;

    private void OnEnable()
    {
        itemType = ItemType.Weapon;
        stackable = false;
        maxStack = 1;
    }
}
