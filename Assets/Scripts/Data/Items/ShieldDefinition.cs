using UnityEngine;

[CreateAssetMenu(fileName = "NewShield", menuName = "DangoMew/Items/Shield")]
public class ShieldDefinition : ItemDefinition
{
    public StatModifier[] statBonuses;
    public PlayerAbility[] grantedAbilities;

    private void OnEnable()
    {
        itemType = ItemType.Shield;
        stackable = false;
        maxStack = 1;
    }
}
