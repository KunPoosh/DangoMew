using System;
using System.Collections;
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

    [Header("Death")]
    [SerializeField] private bool destroyOnDeath = true;
    [SerializeField] private float deathDestroyDelay = 0f;
    [SerializeField] private bool disableCollidersOnDeath = true;
    [SerializeField] private bool disableRigidbodySimulationOnDeath = true;
    [SerializeField] private MonoBehaviour[] extraDisableOnDeath = Array.Empty<MonoBehaviour>();

    [Header("Refs")]
    [SerializeField] private EnemyHitFlash hitFlash;
    [SerializeField] private EnemyStaggerReceiver staggerReceiver;

    private IStaggerable _staggerable;
    private Rigidbody2D _rb;
    private int _currentHp;
    private float _currentToughness;
    private float _actionToughnessBonus;
    private float _currentPoise;
    private bool _isDead;
    private Coroutine _destroyRoutine;

    public int CurrentHp => _currentHp;
    public int MaxHp => maxHp;
    public float BaseToughness => baseToughness;
    public float CurrentToughness => _currentToughness + _actionToughnessBonus;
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
    }

    private void Awake()
    {
        _currentHp = maxHp;
        _currentToughness = baseToughness;
        _actionToughnessBonus = 0f;
        _currentPoise = maxPoise;

        if (hitFlash == null)
            hitFlash = GetComponent<EnemyHitFlash>();

        if (staggerReceiver == null)
            staggerReceiver = GetComponent<EnemyStaggerReceiver>();

        _staggerable = GetComponent<IStaggerable>();
        _rb = GetComponent<Rigidbody2D>();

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

        if (_staggerable != null && _staggerable.IsInPoiseBreak())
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

    /// <summary>
    /// 行为期间的额外韧性加成（例如 Boss 攻击前摇霸体）。
    /// </summary>
    public void SetActionToughnessBonus(float amount)
    {
        _actionToughnessBonus = Mathf.Max(0f, amount);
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
        if (_isDead || _staggerable == null)
            return;

        if (!_staggerable.ConsumePoiseBreakEnded())
            return;

        _currentPoise = maxPoise;
        OnPoiseChanged?.Invoke(_currentPoise, maxPoise);
    }

    private void Die()
    {
        if (_isDead)
            return;

        _isDead = true;
        SetActionToughnessBonus(0f);

        DisableDeathCollisionAndMotion();
        DisableExtraBehavioursOnDeath();

        OnDead?.Invoke();

        if (!destroyOnDeath)
            return;

        if (deathDestroyDelay <= 0f)
        {
            Destroy(gameObject);
            return;
        }

        if (_destroyRoutine != null)
            StopCoroutine(_destroyRoutine);
        _destroyRoutine = StartCoroutine(DestroyAfterDelay(deathDestroyDelay));
    }

    private void HandlePoiseBreak(Vector2 hitDirection)
    {
        _staggerable?.OnPoiseBreak(hitDirection);
    }

    private void DisableDeathCollisionAndMotion()
    {
        if (disableCollidersOnDeath)
        {
            var colliders = GetComponentsInChildren<Collider2D>(true);
            foreach (var col in colliders)
                col.enabled = false;
        }

        if (disableRigidbodySimulationOnDeath && _rb != null)
        {
            _rb.linearVelocity = Vector2.zero;
            _rb.simulated = false;
        }
    }

    private void DisableExtraBehavioursOnDeath()
    {
        if (extraDisableOnDeath == null)
            return;

        foreach (var behaviour in extraDisableOnDeath)
        {
            if (behaviour == null || behaviour == this)
                continue;

            behaviour.enabled = false;
        }
    }

    private IEnumerator DestroyAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        Destroy(gameObject);
    }
}
