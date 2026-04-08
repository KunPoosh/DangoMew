using System.Collections.Generic;

/// <summary>
/// 宝箱开启记录服务（全局单例）。
/// 记录每个宝箱是否已被开启，用于持久化状态。
/// 由 SaveService 在存读档时导入/导出。
/// </summary>
public class ChestProgressService
{
    /// <summary>
    /// 静态访问器，供不走 DI 的场景组件（如 Chest）使用。
    /// VContainer 创建实例时由构造函数自动设置。
    /// </summary>
    public static ChestProgressService Instance { get; private set; }

    private readonly HashSet<string> _openedChests = new();

    public ChestProgressService()
    {
        Instance = this;
    }

    /// <summary>
    /// 标记宝箱为已开启。
    /// </summary>
    public void MarkOpened(string chestId)
    {
        if (string.IsNullOrEmpty(chestId)) return;
        _openedChests.Add(chestId);
    }

    /// <summary>
    /// 查询宝箱是否已开启。
    /// </summary>
    public bool IsOpened(string chestId)
    {
        if (string.IsNullOrEmpty(chestId)) return false;
        return _openedChests.Contains(chestId);
    }

    public HashSet<string> ExportData()
    {
        return new HashSet<string>(_openedChests);
    }

    public void ImportData(HashSet<string> data)
    {
        _openedChests.Clear();
        if (data == null) return;

        foreach (var id in data)
            _openedChests.Add(id);
    }

    public void ResetForNewGame()
    {
        _openedChests.Clear();
    }
}
