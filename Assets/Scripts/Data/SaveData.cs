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
    public BossProgressSaveData bossProgress;
    public ChestProgressSaveData chestProgress;
}

[Serializable]
public class PlayerSaveData
{
    /// <summary>存档时的有效最大生命值，仅用于存档列表UI展示。</summary>
    public int snapshotEffectiveMaxHp;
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

[Serializable]
public class BossProgressSaveData
{
    public List<BossKillEntry> kills = new();
}

[Serializable]
public class BossKillEntry
{
    public string bossId;
    public int count;
}

[Serializable]
public class ChestProgressSaveData
{
    public List<string> openedChestIds = new();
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
    public int maxHp;
}
