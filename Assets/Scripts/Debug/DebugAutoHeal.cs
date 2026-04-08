using UnityEngine;

/// <summary>
/// 调试用：每秒给玩家恢复大量生命值。
/// 仅在 Unity Editor 中生效，可通过 Inspector 开关。
/// </summary>
public class DebugAutoHeal : MonoBehaviour
{
#if UNITY_EDITOR
    [SerializeField] private bool enableAutoHeal = true;
    [SerializeField] private int healPerSecond = 999;

    private PlayerHealth _playerHealth;
    private float _timer;

    private void Update()
    {
        if (!enableAutoHeal) return;

        if (_playerHealth == null)
        {
            _playerHealth = FindFirstObjectByType<PlayerHealth>();
            if (_playerHealth == null) return;
        }

        _timer += Time.deltaTime;
        if (_timer >= 1f)
        {
            _timer = 0f;
            _playerHealth.Heal(new HealContext { amount = healPerSecond });
        }
    }
#endif
}
