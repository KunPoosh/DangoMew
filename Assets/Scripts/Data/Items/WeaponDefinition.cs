using UnityEngine;

[CreateAssetMenu(fileName = "NewWeapon", menuName = "DangoMew/Items/Weapon")]
public class WeaponDefinition : ItemDefinition
{
    [Tooltip("允许双持：两个武器栏可以同时装备（前提是两把武器都允许）")]
    public bool allowDualWield;

    [Tooltip("必须双手共持：装备时另一个武器栏必须为空")]
    public bool requireTwoHands;

    public StatModifier[] statBonuses;
    public PlayerAbility[] grantedAbilities;

    private void OnEnable()
    {
        itemType = ItemType.Weapon;
        stackable = false;
        maxStack = 1;
    }
}
