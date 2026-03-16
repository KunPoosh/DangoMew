using UnityEngine;

public enum ConsumableEffectType
{
    Instant,
    Buff
}

[CreateAssetMenu(fileName = "NewConsumable", menuName = "DangoMew/Items/Consumable")]
public class ConsumableDefinition : ItemDefinition
{
    [Header("Effect")]
    public ConsumableEffectType effectType;
    public float instantValue;

    [Header("Buff (only when effectType = Buff)")]
    public StatType buffStat;
    public float buffValue;
    public float buffDuration;

    private void OnEnable()
    {
        itemType = ItemType.Consumable;
    }
}
