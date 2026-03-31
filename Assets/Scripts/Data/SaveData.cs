using System;
using System.Collections.Generic;

[Serializable]
public class SaveData
{
    public int version = 1;
    public string saveId;
    public string worldId;
    public int worldSeed;
    public float playedSeconds;
    public string displayName;
    public string saveTime;

    public PlayerSaveData player;
    public InventorySaveData inventory;
    public WorldSaveData world;
    public ProgressSaveData progress;
}

[Serializable]
public class PlayerSaveData
{
    public int currentHp;
    public int snapshotEffectiveMaxHp;
    public float currentToughness;
}

[Serializable]
public class InventorySaveData
{
    public SlotSaveData[] bagSlots;
    public string[] weaponSlotItemIds;
    public string[] armorSlotItemIds;
    public string[] accessorySlotItemIds;
    public SlotSaveData quickSlot;
    public int unlockedAccessorySlots;
}

[Serializable]
public class SlotSaveData
{
    public string itemId;
    public int count;
}

[Serializable]
public class WorldSaveData
{
    public string checkpointId;
    public string roomId;
    public float posX;
    public float posY;
}

[Serializable]
public class ProgressSaveData
{
    public List<ProgressEntry> flags = new();
}

[Serializable]
public class ProgressEntry
{
    public string key;
    public bool value;
}

/// <summary>
/// 存档列表用的轻量摘要，无需反序列化完整存档即可展示。
/// </summary>
[Serializable]
public class SaveHeader
{
    public string saveId;
    public string worldId;
    public int worldSeed;
    public float playedSeconds;
    public string displayName;
    public string saveTime;
    public string roomId;
    public int currentHp;
    public int maxHp;
}
