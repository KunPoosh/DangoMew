using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 普通敌人的局部状态 UI。
/// 负责显示血条、韧性条，并在受击后一段时间内显示。
/// </summary>
public class EnemyStatusUIController : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private EnemyHealth enemyHealth;
    [SerializeField] private GameObject root;
    [SerializeField] private Image hpFill;
    [SerializeField] private Image poiseFill;

    [Header("Display")]
    [SerializeField] private float visibleDurationAfterHit = 2f;

    private float _visibleTimer;

    private void Reset()
    {
        if (enemyHealth == null)
            enemyHealth = GetComponentInParent<EnemyHealth>();
    }

    private void Awake()
    {
        if (enemyHealth == null)
            enemyHealth = GetComponentInParent<EnemyHealth>();

        if (root == null)
            root = gameObject;

        SetVisible(false);
    }

    private void OnEnable()
    {
        Bind();
    }

    private void OnDisable()
    {
        Unbind();
    }

    private void Update()
    {
        if (_visibleTimer <= 0f)
            return;

        _visibleTimer -= Time.deltaTime;
        if (_visibleTimer <= 0f)
        {
            _visibleTimer = 0f;
            SetVisible(false);
        }
    }

    private void Bind()
    {
        if (enemyHealth == null)
            return;

        enemyHealth.OnHpChanged += HandleHpChanged;
        enemyHealth.OnPoiseChanged += HandlePoiseChanged;
        enemyHealth.OnDead += HandleDead;

        RefreshNow();
    }

    private void Unbind()
    {
        if (enemyHealth == null)
            return;

        enemyHealth.OnHpChanged -= HandleHpChanged;
        enemyHealth.OnPoiseChanged -= HandlePoiseChanged;
        enemyHealth.OnDead -= HandleDead;
    }

    private void RefreshNow()
    {
        if (enemyHealth == null)
            return;

        UpdateHpUI(enemyHealth.CurrentHp, enemyHealth.MaxHp);
        UpdatePoiseUI(enemyHealth.CurrentPoise, enemyHealth.MaxPoise);
    }

    private void HandleHpChanged(int current, int max)
    {
        UpdateHpUI(current, max);
        ShowTemporarily();
    }

    private void HandlePoiseChanged(float current, float max)
    {
        UpdatePoiseUI(current, max);
        ShowTemporarily();
    }

    private void HandleDead()
    {
        SetVisible(false);
    }

    private void UpdateHpUI(int current, int max)
    {
        if (hpFill == null)
            return;

        hpFill.fillAmount = max > 0 ? (float)current / max : 0f;
    }

    private void UpdatePoiseUI(float current, float max)
    {
        if (poiseFill == null)
            return;

        poiseFill.fillAmount = max > 0f ? current / max : 0f;
    }

    private void ShowTemporarily()
    {
        _visibleTimer = visibleDurationAfterHit;
        SetVisible(true);
    }

    private void SetVisible(bool visible)
    {
        if (root != null)
            root.SetActive(visible);
    }
}
