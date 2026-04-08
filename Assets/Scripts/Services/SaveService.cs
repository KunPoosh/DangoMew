using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// 存读档服务（全局单例）�?/// 负责将游戏状态序列化�?JSON 并持久化到磁盘，支持多栏位动态存档�?/// 存档文件位于项目根目录的 Saves/ 目录下�?/// </summary>
public class SaveService
{
    private const int CurrentVersion = 1;
    private const string SaveFolder = "Saves";

    private readonly PlayerStateService _playerState;
    private readonly InventoryService _inventory;
    private readonly ProgressService _progress;
    private readonly BossProgressService _bossProgress;
    private readonly ChestProgressService _chestProgress;
    private readonly ItemDatabase _itemDb;

    private SaveData _pendingLoadData;

    /// <summary>当前活动存档 ID（用于检查点覆盖存档）�?/summary>
    public string ActiveSaveId { get; private set; }

    /// <summary>当前活动世界 ID（用于区分同一 seed 下的不同世界线）�?/summary>
    public string ActiveWorldId { get; private set; }

    /// <summary>当前活动世界 seed（用于后续世界生成扩展）�?/summary>
    public int ActiveWorldSeed { get; private set; }

    /// <summary>当前进入 Game 的会话是否来自“新游戏”�?/summary>
    public bool IsCurrentSessionNewGame { get; private set; }

    private float _accumulatedPlayedSeconds;
    private float _sessionStartRealtime;
    private bool _isPlaySessionRunning;

    public SaveService(
        PlayerStateService playerState,
        InventoryService inventory,
        ProgressService progress,
        BossProgressService bossProgress,
        ChestProgressService chestProgress,
        ItemDatabase itemDb)
    {
        _playerState = playerState;
        _inventory = inventory;
        _progress = progress;
        _bossProgress = bossProgress;
        _chestProgress = chestProgress;
        _itemDb = itemDb;
    }

    // ── Save ──

    /// <summary>
    /// 开始一局新游戏：重置服务并创建新的世界上下文（worldId + worldSeed + saveId）�?    /// 注意：这里只建立上下文，实际文件在第一�?SaveCurrentSnapshot 时写入�?    /// </summary>
    public void BeginNewWorld()
    {
        ResetForNewGame();

        ActiveWorldId = GenerateId();
        ActiveWorldSeed = GenerateWorldSeed();
        ActiveSaveId = GenerateId();
        IsCurrentSessionNewGame = true;
    }

    /// <summary>
    /// 进入 Game 场景时调用，开始累计本次会话时长�?    /// </summary>
    public void StartPlaySession()
    {
        if (_isPlaySessionRunning)
            return;

        _sessionStartRealtime = Time.realtimeSinceStartup;
        _isPlaySessionRunning = true;
    }

    /// <summary>
    /// 离开 Game 场景时调用，结算本次会话时长到累计值�?    /// </summary>
    public void StopPlaySession()
    {
        if (!_isPlaySessionRunning)
            return;

        _accumulatedPlayedSeconds = GetCurrentPlayedSeconds();
        _isPlaySessionRunning = false;
    }

    /// <summary>
    /// 从各 Service 收集当前状态，组装完整存档快照�?    /// </summary>
    public SaveData CaptureSnapshot(string checkpointId, string roomId, Vector2 position)
    {
        EnsureActiveWorldContext();

        var data = new SaveData
        {
            version = CurrentVersion,
            saveId = ActiveSaveId,
            worldId = ActiveWorldId,
            worldSeed = ActiveWorldSeed,
            playedSeconds = GetCurrentPlayedSeconds(),
            saveTime = DateTime.Now.ToString("O"),
            player = _playerState.ExportSaveData(),
            inventory = _inventory.ExportSaveData(),
            world = new WorldSaveData
            {
                checkpointId = checkpointId,
                roomId = roomId,
                posX = position.x,
                posY = position.y
            },
            progress = ExportProgress(),
            bossProgress = ExportBossProgress(),
            chestProgress = ExportChestProgress()
        };

        return data;
    }

    /// <summary>
    /// 将当前运行状态保存到“活动存档”�?    /// - 若活动存档文件不存在：创建新文件
    /// - 若活动存档文件存在：覆盖原文�?    /// 返回实际写入�?saveId�?    /// </summary>
    public string SaveCurrentSnapshot(string checkpointId, string roomId, Vector2 position)
    {
        EnsureActiveWorldContext();

        if (string.IsNullOrEmpty(ActiveSaveId))
            ActiveSaveId = GenerateId();

        SaveData snapshot = CaptureSnapshot(checkpointId, roomId, position);
        string path = GetSavePath(ActiveSaveId);

        if (File.Exists(path))
        {
            OverwriteSave(ActiveSaveId, snapshot);
        }
        else
        {
            snapshot.displayName = $"Save {GetSaveCount() + 1}";
            Save(ActiveSaveId, snapshot);
        }

        return ActiveSaveId;
    }

    /// <summary>
    /// 将存档数据序列化并写入指定栏位文件�?
    /// </summary>
    public void Save(string saveId, SaveData data)
    {
        if (string.IsNullOrEmpty(saveId) || data == null) return;

        data.saveId = saveId;

        string json = JsonUtility.ToJson(data, true);
        string path = GetSavePath(saveId);

        EnsureSaveDirectory();
        File.WriteAllText(path, json);

        Debug.Log($"[SaveService] Saved to {path}");
    }

    /// <summary>
    /// 创建一个新的存档栏位（自动生成 GUID），返回 saveId�?
    /// </summary>
    public string CreateNewSave(SaveData data)
    {
        string saveId = Guid.NewGuid().ToString("N");
        data.displayName = $"Save {GetSaveCount() + 1}";
        Save(saveId, data);
        return saveId;
    }

    /// <summary>
    /// 覆盖已有存档栏位，保留原 displayName（除非为空）�?
    /// </summary>
    public void OverwriteSave(string saveId, SaveData data)
    {
        var existing = Load(saveId);
        if (existing != null && !string.IsNullOrEmpty(existing.displayName))
        {
            data.displayName = existing.displayName;
        }
        else if (string.IsNullOrEmpty(data.displayName))
        {
            data.displayName = $"Save {Math.Max(1, GetSaveCount())}";
        }

        Save(saveId, data);
    }

    // ── Load ──

    /// <summary>
    /// 从文件加载指定栏位的存档数据�?
    /// </summary>
    public SaveData Load(string saveId)
    {
        if (string.IsNullOrEmpty(saveId)) return null;

        string path = GetSavePath(saveId);
        if (!File.Exists(path)) return null;

        try
        {
            string json = File.ReadAllText(path);
            var data = JsonUtility.FromJson<SaveData>(json);
            NormalizeLoadedData(data, saveId);
            return data;
        }
        catch (Exception e)
        {
            Debug.LogError($"[SaveService] Failed to load save '{saveId}': {e.Message}");
            return null;
        }
    }

    // ── Delete ──

    /// <summary>
    /// 删除指定栏位的存档文件�?
    /// </summary>
    public bool Delete(string saveId)
    {
        if (string.IsNullOrEmpty(saveId)) return false;

        string path = GetSavePath(saveId);
        if (!File.Exists(path)) return false;

        try
        {
            File.Delete(path);
            Debug.Log($"[SaveService] Deleted save '{saveId}'");
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError($"[SaveService] Failed to delete save '{saveId}': {e.Message}");
            return false;
        }
    }

    // ── Query ──

    /// <summary>
    /// 扫描存档目录，返回所有存档的轻量摘要（按保存时间倒序）�?
    /// </summary>
    public List<SaveHeader> GetAllSaveHeaders()
    {
        var headers = new List<SaveHeader>();
        string dir = GetSaveDirectory();

        if (!Directory.Exists(dir)) return headers;

        foreach (var file in Directory.GetFiles(dir, "*.json"))
        {
            try
            {
                string json = File.ReadAllText(file);
                var data = JsonUtility.FromJson<SaveData>(json);
                if (data == null) continue;

                string saveIdFromFile = Path.GetFileNameWithoutExtension(file);
                NormalizeLoadedData(data, saveIdFromFile);

                headers.Add(new SaveHeader
                {
                    saveId = data.saveId,
                    worldId = data.worldId,
                    worldSeed = data.worldSeed,
                    playedSeconds = data.playedSeconds,
                    displayName = data.displayName,
                    saveTime = data.saveTime,
                    roomId = data.world?.roomId ?? "",
                    maxHp = data.player?.snapshotEffectiveMaxHp ?? 0
                });
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[SaveService] Skipped corrupt save file '{file}': {e.Message}");
            }
        }

        headers.Sort((a, b) => string.Compare(b.saveTime, a.saveTime, StringComparison.Ordinal));
        return headers;
    }

    public bool HasAnySave()
    {
        string dir = GetSaveDirectory();
        return Directory.Exists(dir) && Directory.GetFiles(dir, "*.json").Length > 0;
    }

    public int GetSaveCount()
    {
        string dir = GetSaveDirectory();
        if (!Directory.Exists(dir)) return 0;
        return Directory.GetFiles(dir, "*.json").Length;
    }

    // ── New Game ──

    /// <summary>
    /// 重置所有服务到初始状态（新游戏）�?
    /// </summary>
    public void ResetForNewGame()
    {
        _playerState.ResetForNewGame();
        _inventory.ResetForNewGame();
        _progress.ResetForNewGame();
        _bossProgress.ResetForNewGame();
        _chestProgress.ResetForNewGame();
        ActiveSaveId = null;
        ActiveWorldId = null;
        ActiveWorldSeed = 0;
        _accumulatedPlayedSeconds = 0f;
        _sessionStartRealtime = 0f;
        _isPlaySessionRunning = false;
        IsCurrentSessionNewGame = false;
        _pendingLoadData = null;
    }

    // ── Pending Load (跨场景读�? ──

    /// <summary>
    /// 设置待加载的存档数据。主菜单选择存档后调用，切场景后�?Game 场景初始化逻辑消费�?
    /// </summary>
    public void SetPendingLoad(SaveData data)
    {
        BindLoadedSave(data);
        IsCurrentSessionNewGame = false;
        _pendingLoadData = data;
    }

    public bool HasPendingLoad => _pendingLoadData != null;

    /// <summary>
    /// 消费待加载数据，将存档状态恢复到�?Service。返�?WorldSaveData 供调用方定位玩家�?
    /// 调用后清�?pending 状态�?
    /// </summary>
    public WorldSaveData ConsumePendingLoad()
    {
        if (_pendingLoadData == null) return null;

        var data = _pendingLoadData;
        _pendingLoadData = null;

        BindLoadedSave(data);
        IsCurrentSessionNewGame = false;
        ApplyToServices(data);
        return data.world;
    }

    /// <summary>
    /// 将已加载存档绑定为当前活动上下文�?    /// 后续 checkpoint 保存将覆盖该 saveId�?    /// </summary>
    public void BindLoadedSave(SaveData data)
    {
        if (data == null) return;

        NormalizeLoadedData(data, data.saveId);

        ActiveSaveId = data.saveId;
        ActiveWorldId = data.worldId;
        ActiveWorldSeed = data.worldSeed;
        _accumulatedPlayedSeconds = Mathf.Max(0f, data.playedSeconds);

        if (_isPlaySessionRunning)
            _sessionStartRealtime = Time.realtimeSinceStartup;
    }

    /// <summary>
    /// 将存档数据恢复到�?Service（不含位�?房间，由调用方处理）�?
    /// </summary>
    public void ApplyToServices(SaveData data)
    {
        if (data == null) return;

        _inventory.ImportSaveData(data.inventory, _itemDb);
        _playerState.ImportSaveData(data.player);
        ImportProgress(data.progress);
        ImportBossProgress(data.bossProgress);
        ImportChestProgress(data.chestProgress);
    }

    // ── Progress helpers ──

    private ProgressSaveData ExportProgress()
    {
        var flags = _progress.ExportFlags();
        var saveData = new ProgressSaveData();

        foreach (var kvp in flags)
        {
            saveData.flags.Add(new ProgressEntry
            {
                key = kvp.Key,
                value = kvp.Value
            });
        }

        return saveData;
    }

    private void ImportProgress(ProgressSaveData data)
    {
        if (data?.flags == null)
        {
            _progress.ImportFlags(null);
            return;
        }

        var dict = new Dictionary<string, bool>();
        foreach (var entry in data.flags)
        {
            if (!string.IsNullOrEmpty(entry.key))
                dict[entry.key] = entry.value;
        }

        _progress.ImportFlags(dict);
    }

    // ── Boss Progress helpers ──

    private BossProgressSaveData ExportBossProgress()
    {
        var data = new BossProgressSaveData();
        foreach (var kvp in _bossProgress.ExportData())
        {
            data.kills.Add(new BossKillEntry
            {
                bossId = kvp.Key,
                count = kvp.Value
            });
        }
        return data;
    }

    private void ImportBossProgress(BossProgressSaveData data)
    {
        if (data?.kills == null)
        {
            _bossProgress.ImportData(null);
            return;
        }

        var dict = new Dictionary<string, int>();
        foreach (var entry in data.kills)
        {
            if (!string.IsNullOrEmpty(entry.bossId))
                dict[entry.bossId] = entry.count;
        }
        _bossProgress.ImportData(dict);
    }

    // ── Chest Progress helpers ──

    private ChestProgressSaveData ExportChestProgress()
    {
        var data = new ChestProgressSaveData();
        data.openedChestIds.AddRange(_chestProgress.ExportData());
        return data;
    }

    private void ImportChestProgress(ChestProgressSaveData data)
    {
        if (data?.openedChestIds == null)
        {
            _chestProgress.ImportData(null);
            return;
        }

        _chestProgress.ImportData(new System.Collections.Generic.HashSet<string>(data.openedChestIds));
    }

    // ── Path helpers ──

    private static string GetSaveDirectory()
    {
        string gameRoot = Path.GetDirectoryName(Application.dataPath);
        return Path.Combine(gameRoot, SaveFolder);
    }

    private static string GetSavePath(string saveId)
    {
        return Path.Combine(GetSaveDirectory(), $"{saveId}.json");
    }

    private static void EnsureSaveDirectory()
    {
        string dir = GetSaveDirectory();
        if (!Directory.Exists(dir))
            Directory.CreateDirectory(dir);
    }

    private void EnsureActiveWorldContext()
    {
        if (string.IsNullOrEmpty(ActiveWorldId))
            ActiveWorldId = GenerateId();

        if (ActiveWorldSeed == 0)
            ActiveWorldSeed = GenerateWorldSeed();
    }

    private static void NormalizeLoadedData(SaveData data, string fallbackSaveId)
    {
        if (data == null) return;

        if (string.IsNullOrEmpty(data.saveId))
            data.saveId = fallbackSaveId;

        if (string.IsNullOrEmpty(data.worldId))
            data.worldId = GenerateId();

        if (data.worldSeed == 0)
            data.worldSeed = GenerateWorldSeed();

        if (data.playedSeconds < 0f)
            data.playedSeconds = 0f;

        if (string.IsNullOrEmpty(data.displayName) && !string.IsNullOrEmpty(data.saveId))
            data.displayName = $"Save {data.saveId[..Math.Min(6, data.saveId.Length)]}";
    }

    private float GetCurrentPlayedSeconds()
    {
        if (!_isPlaySessionRunning)
            return Mathf.Max(0f, _accumulatedPlayedSeconds);

        float delta = Time.realtimeSinceStartup - _sessionStartRealtime;
        return Mathf.Max(0f, _accumulatedPlayedSeconds + Mathf.Max(0f, delta));
    }

    private static string GenerateId()
    {
        return Guid.NewGuid().ToString("N");
    }

    private static int GenerateWorldSeed()
    {
        int seed = BitConverter.ToInt32(Guid.NewGuid().ToByteArray(), 0);
        return seed == 0 ? 1 : seed;
    }
}


