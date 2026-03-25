using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

/// <summary>
/// 玩家 HUD 控制器。
/// 订阅 PlayerStateService 的 HP 变化事件，驱动血条 Slider 与数值文本。
/// </summary>
public class PlayerHUDController : MonoBehaviour
{
    [Header("HP")]
    [SerializeField] private Slider hpSlider;
    [SerializeField] private TMP_Text hpText;

    private PlayerStateService _playerState;

    [Inject]
    public void Construct(PlayerStateService playerState)
    {
        _playerState = playerState;
    }

    private void Start()
    {
        if (_playerState == null)
        {
            Debug.LogError("PlayerHUDController: PlayerStateService 未注入。");
            return;
        }

        _playerState.OnHpChanged += HandleHpChanged;
        RefreshHp();
    }

    private void OnDestroy()
    {
        if (_playerState != null)
            _playerState.OnHpChanged -= HandleHpChanged;
    }

    private void HandleHpChanged(int current, int max)
    {
        UpdateHpUI(current, max);
    }

    private void RefreshHp()
    {
        if (_playerState == null) return;
        UpdateHpUI(_playerState.CurrentHp, _playerState.GetEffectiveMaxHp());
    }

    private void UpdateHpUI(int current, int max)
    {
        if (hpSlider != null)
        {
            hpSlider.maxValue = max;
            hpSlider.value = current;
        }

        if (hpText != null)
        {
            hpText.text = $"{current} / {max}";
        }
    }
}
