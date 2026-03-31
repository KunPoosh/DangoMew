using System.Collections.Generic;

/// <summary>
/// 游戏进度标记服务（全局单例）。
/// 通用 key-value 标记系统，用于跟踪 Boss 击败、物品拾取、事件触发等进度状态。
/// 由 SaveService 在存读档时导入/导出。
/// </summary>
public class ProgressService
{
    private readonly Dictionary<string, bool> _flags = new();

    public void SetFlag(string key, bool value)
    {
        _flags[key] = value;
    }

    public bool GetFlag(string key)
    {
        return _flags.GetValueOrDefault(key, false);
    }

    public Dictionary<string, bool> ExportFlags()
    {
        return new Dictionary<string, bool>(_flags);
    }

    public void ImportFlags(Dictionary<string, bool> flags)
    {
        _flags.Clear();
        if (flags == null) return;

        foreach (var kvp in flags)
            _flags[kvp.Key] = kvp.Value;
    }

    public void ResetForNewGame()
    {
        _flags.Clear();
    }
}
