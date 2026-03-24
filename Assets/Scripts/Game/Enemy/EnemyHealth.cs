using System;
using UnityEngine;

/// <summary>
/// 普通敌人的生命组件。
/// 实现 IDamageable，因此可以被玩家攻击命中。
/// </summary>
public class EnemyHealth : MonoBehaviour, IDamageable
{
    [Header("Health")]
    [SerializeField] private int maxHp = 45;

    [Header("Stagger")]
    [SerializeField] private float baseToughness = 25f;
    [SerializeField] private float maxPoise = 30f;
    [SerializeField] private float toughnessRecoverRate = 20f;

    [Header("Hit Stop")]
    [SerializeField] private float hitStopDuration = 0.03f;

    [Header("Refs")]
    [SerializeField] private EnemyHitFlash hitFlash;
    [SerializeField] private EnemyStaggerReceiver staggerReceiver;
    [SerializeField] private EnemyController enemyController;

    private int _currentHp;
    private float _currentToughness;
    private float _currentPoise;
    private bool _isDead;

    public int CurrentHp => _currentHp;
    public int MaxHp => maxHp;
    public float BaseToughness => baseToughness;
    public float CurrentToughness => _currentToughness;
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
            staggerReceiver = GetComponent<EnemyStaggerReceiver>();

        if (enemyController == null)
            enemyController = GetComponent<EnemyController>();
    }

    private void Awake()
    {
        _currentHp = maxHp;
        _currentToughness = baseToughness;
        _currentPoise = maxPoise;

        if (hitFlash == null)
            hitFlash = GetComponent<EnemyHitFlash>();

        if (staggerReceiver == null)
            staggerReceiver = GetComponent<EnemyStaggerReceiver>();

        if (enemyController == null)
            enemyController = GetComponent<EnemyController>();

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

        if (enemyController != null && enemyController.IsInPoiseBreak())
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

        _currentToughness += amount;
    }

    private void RecoverToughness()
    {
        if (_isDead)
            return;

        if (_currentToughness <= baseToughness)
        {
            _currentToughness = baseToughness;
            return;
        }

        _currentToughness = Mathf.MoveTowards(
            _currentToughness,
            baseToughness,
            toughnessRecoverRate * Time.deltaTime
        );
    }

    private void RestorePoiseAfterBreak()
    {
        if (_isDead || enemyController == null)
            return;

        if (!enemyController.ConsumePoiseBreakEnded())
            return;

        _currentPoise = maxPoise;
        OnPoiseChanged?.Invoke(_currentPoise, maxPoise);
    }

    private void Die()
    {
        _isDead = true;
        OnDead?.Invoke();
        Destroy(gameObject);
    }

    private void HandlePoiseBreak(Vector2 hitDirection)
    {
        enemyController?.OnPoiseBreak(hitDirection);
    }
}
