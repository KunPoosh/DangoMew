using System.Collections.Generic;

/// <summary>
/// Boss 击破计数服务（全局单例）。
/// 记录每个 Boss 的击破次数，用于决定是否自动生成。
/// 由 SaveService 在存读档时导入/导出。
/// </summary>
public class BossProgressService
{
    /// <summary>
    /// 静态访问器，供不走 DI 的场景组件（如 BossSpawnPoint）使用。
    /// VContainer 创建实例时由构造函数自动设置。
    /// </summary>
    public static BossProgressService Instance { get; private set; }

    private readonly Dictionary<string, int> _killCounts = new();

    public BossProgressService()
    {
        Instance = this;
    }

    /// <summary>
    /// 记录一次击破。
    /// </summary>
    public void RecordKill(string bossId)
    {
        if (string.IsNullOrEmpty(bossId)) return;
        _killCounts[bossId] = GetKillCount(bossId) + 1;
    }

    /// <summary>
    /// 获取指定 Boss 的击破次数。
    /// </summary>
    public int GetKillCount(string bossId)
    {
        if (string.IsNullOrEmpty(bossId)) return 0;
        return _killCounts.GetValueOrDefault(bossId, 0);
    }

    /// <summary>
    /// 是否已被击破过（击破次数 >= 1）。
    /// </summary>
    public bool HasBeenDefeated(string bossId)
    {
        return GetKillCount(bossId) >= 1;
    }

    public Dictionary<string, int> ExportData()
    {
        return new Dictionary<string, int>(_killCounts);
    }

    public void ImportData(Dictionary<string, int> data)
    {
        _killCounts.Clear();
        if (data == null) return;

        foreach (var kvp in data)
            _killCounts[kvp.Key] = kvp.Value;
    }

    public void ResetForNewGame()
    {
        _killCounts.Clear();
    }
}
