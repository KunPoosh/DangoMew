using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 安全区组件。
/// 挂载在带有 Trigger Collider2D 的对象上。
/// 当敌人进入/离开区域时，通过 ISafeZoneReactive 接口通知敌人。
/// </summary>
public class SafeZone : MonoBehaviour
{
    /// <summary>当前区域内的所有响应者，用于敌人销毁时清理。</summary>
    private readonly HashSet<ISafeZoneReactive> _occupants = new();

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.TryGetComponent<ISafeZoneReactive>(out var reactive))
        {
            reactive.IsInSafeZone = true;
            _occupants.Add(reactive);
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.TryGetComponent<ISafeZoneReactive>(out var reactive))
        {
            reactive.IsInSafeZone = false;
            _occupants.Remove(reactive);
        }
    }

    private void OnDisable()
    {
        // 安全区被禁用/销毁时，释放所有占用者的标记
        foreach (var reactive in _occupants)
        {
            // 敌人可能已被销毁，Unity 空引用保护
            if (reactive is Component comp && comp != null)
                reactive.IsInSafeZone = false;
        }
        _occupants.Clear();
    }
}
