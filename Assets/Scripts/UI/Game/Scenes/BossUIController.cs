using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Boss 血条 UI 控制器。
/// 负责监听战斗实体(EnemyHealth)的数值变化，并同步到 HP/Poise UI。
/// </summary>
public class BossUIController : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private GameObject root;
    [SerializeField] private Slider hpSlider;
    [SerializeField] private Slider poiseSlider;
    [SerializeField] private TMP_Text bossNameText;
    [SerializeField] private TMP_Text hpText;

    [Header("Display")]
    [SerializeField] private string bossDisplayName = "Gate Keeper";

    private EnemyHealth _bossHealth;

    private void Awake()
    {
        if (root == null)
            root = gameObject;

        if (bossNameText != null)
            bossNameText.text = bossDisplayName;

        SetVisible(false);
    }

    private void OnDestroy()
    {
        UnbindBoss();
    }

    public void BindBoss(EnemyHealth bossHealth)
    {
        UnbindBoss();

        _bossHealth = bossHealth;

        if (_bossHealth == null)
        {
            SetVisible(false);
            return;
        }

        _bossHealth.OnHpChanged += HandleHpChanged;
        _bossHealth.OnPoiseChanged += HandlePoiseChanged;
        _bossHealth.OnDead += HandleBossDead;

        SetVisible(true);
        RefreshNow();
    }

    private void UnbindBoss()
    {
        if (_bossHealth == null)
            return;

        _bossHealth.OnHpChanged -= HandleHpChanged;
        _bossHealth.OnPoiseChanged -= HandlePoiseChanged;
        _bossHealth.OnDead -= HandleBossDead;
        _bossHealth = null;
    }

    private void HandleHpChanged(int current, int max)
    {
        UpdateHpUI(current, max);
    }

    private void HandlePoiseChanged(float current, float max)
    {
        UpdatePoiseUI(current, max);
    }

    private void HandleBossDead()
    {
        SetVisible(false);
    }

    private void RefreshNow()
    {
        if (_bossHealth == null)
            return;

        UpdateHpUI(_bossHealth.CurrentHp, _bossHealth.MaxHp);
        UpdatePoiseUI(_bossHealth.CurrentPoise, _bossHealth.MaxPoise);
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

    private void UpdatePoiseUI(float current, float max)
    {
        if (poiseSlider == null)
            return;

        poiseSlider.maxValue = max;
        poiseSlider.value = current;
    }

    private void SetVisible(bool visible)
    {
        if (root != null)
            root.SetActive(visible);
    }
}
