using System;
using UnityEngine;

/// <summary>
/// Boss 生命组件。
/// 和普通敌人的区别在于，它会通过事件通知 UI 和结算逻辑。
/// </summary>
public class BossHealth : MonoBehaviour, IDamageable
{
    [Header("Health")]
    [SerializeField] private int maxHp = 400;

    [Header("Stagger")]
    [SerializeField] private float baseToughness = 30f;
    [SerializeField] private float maxPoise = 100f;
    [SerializeField] private float toughnessRecoverRate = 15f;

    [Header("Hit Stop")]
    [SerializeField] private float hitStopDuration = 0.03f;

    [Header("Refs")]
    [SerializeField] private EnemyHitFlash hitFlash;
    [SerializeField] private BossStaggerReceiver staggerReceiver;
    [SerializeField] private BossController bossController;

    private int _currentHp;
    private float _temporaryToughnessBonus;
    private float _actionToughnessBonus;
    private float _currentPoise;
    private bool _isDead;

    public int CurrentHp => _currentHp;
    public int MaxHp => maxHp;
    public float BaseToughness => baseToughness;
    public float CurrentToughness => baseToughness + _temporaryToughnessBonus + _actionToughnessBonus;
    public float CurrentPoise => _currentPoise;
    public float MaxPoise => maxPoise;
    public bool IsDead => _isDead;

    public event Action<int, int> OnHpChanged;
    public event Action<float, float> OnPoiseChanged;
    public event Action OnDead;

    private void Reset()
    {
        if (hitFlash == null)
            hitFlash = GetComponent<EnemyHitFlash>();

        if (staggerReceiver == null)
            staggerReceiver = GetComponent<BossStaggerReceiver>();

        if (bossController == null)
            bossController = GetComponent<BossController>();
    }

    private void Awake()
    {
        _currentHp = maxHp;
        _temporaryToughnessBonus = 0f;
        _actionToughnessBonus = 0f;
        _currentPoise = maxPoise;

        if (hitFlash == null)
            hitFlash = GetComponent<EnemyHitFlash>();

        if (staggerReceiver == null)
            staggerReceiver = GetComponent<BossStaggerReceiver>();

        if (bossController == null)
            bossController = GetComponent<BossController>();

        OnHpChanged?.Invoke(_currentHp, maxHp);
        OnPoiseChanged?.Invoke(_currentPoise, maxPoise);
    }

    private void Update()
    {
        RestorePoiseAfterBreak();
        RecoverToughness();
    }

    public void TakeDamage(int amount, float poiseDamage, float impact, Vector2 hitDirection)
    {
        if (_isDead)
            return;

        _currentHp -= amount;
        if (_currentHp < 0)
            _currentHp = 0;

        Debug.Log($"{gameObject.name} took damage={amount}, poiseDamage={poiseDamage}, impact={impact}, HP={_currentHp}");

        if (hitFlash != null)
        {
            hitFlash.PlayFlash();
        }

        HitStopManager.Instance?.Play(hitStopDuration);

        OnHpChanged?.Invoke(_currentHp, maxHp);

        if (_currentHp <= 0)
        {
            Die();
            return;
        }

        if (bossController != null && bossController.IsInPoiseBreak())
        {
            return;
        }

        _currentPoise = Mathf.Max(0f, _currentPoise - poiseDamage);
        OnPoiseChanged?.Invoke(_currentPoise, maxPoise);

        if (_currentPoise <= 0f)
        {
            HandlePoiseBreak(hitDirection);
            return;
        }

        if (staggerReceiver != null)
        {
            staggerReceiver.ProcessImpact(impact, hitDirection);
        }
    }

    public void AddTemporaryToughness(float amount)
    {
        if (amount <= 0f)
            return;

        _temporaryToughnessBonus += amount;
    }

    public void SetActionToughnessBonus(float amount)
    {
        _actionToughnessBonus = Mathf.Max(0f, amount);
    }

    private void RecoverToughness()
    {
        if (_isDead)
            return;

        _temporaryToughnessBonus = Mathf.MoveTowards(
            _temporaryToughnessBonus,
            0f,
            toughnessRecoverRate * Time.deltaTime
        );
    }

    private void RestorePoiseAfterBreak()
    {
        if (_isDead || bossController == null)
            return;

        if (!bossController.ConsumePoiseBreakEnded())
            return;

        _currentPoise = maxPoise;
        OnPoiseChanged?.Invoke(_currentPoise, maxPoise);
    }

    private void HandlePoiseBreak(Vector2 hitDirection)
    {
        bossController?.OnPoiseBreak(hitDirection);
    }

    private void Die()
    {
        if (_isDead)
            return;

        _isDead = true;

        Debug.Log("Boss Dead");
        OnDead?.Invoke();
    }
}
