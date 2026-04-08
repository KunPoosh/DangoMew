using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// 普通敌人的生命组件。
/// 实现 IDamageable，因此可以被玩家攻击命中。
/// </summary>
public class EnemyHealth : MonoBehaviour, IDamageable
{
    [Header("Display")]
    [SerializeField] private string displayName = "Enemy";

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

    public string DisplayName => displayName;
    public int CurrentHp => _currentHp;
    public int MaxHp => maxHp;
    public float BaseToughness => baseToughness;
    public float CurrentToughness => _currentToughness + _actionToughnessBonus;
    public float CurrentPoise => _currentPoise;
    public float MaxPoise => maxPoise;
    public bool IsDead => _isDead;

    /// <summary>
    /// 按比例修正生命和韧性相关数值（用于变体敌人初始化）。
    /// 应在 Awake 之后、战斗开始前调用。
    /// </summary>
    public void ApplyModifier(float modifier)
    {
        modifier = Mathf.Max(modifier, 0.01f);

        maxHp = Mathf.Max(1, Mathf.RoundToInt(maxHp * modifier));
        maxPoise = maxPoise * modifier;
        baseToughness = baseToughness * modifier;

        _currentHp = maxHp;
        _currentPoise = maxPoise;
        _currentToughness = baseToughness;

        OnHpChanged?.Invoke(_currentHp, maxHp);
        OnPoiseChanged?.Invoke(_currentPoise, maxPoise);
    }

    public event Action<int, int> OnHpChanged;
    public event Action<float, float> OnPoiseChanged;
    public event Action OnDead;

    /// <summary>每次受到有效伤害时触发，参数为本次命中的反应类型。</summary>
    public event Action<HitReaction> OnHit;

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

    public void TakeDamage(HitContext ctx)
    {
        if (_isDead)
            return;

        _currentHp -= ctx.damage;
        if (_currentHp < 0)
            _currentHp = 0;

        Debug.Log($"{gameObject.name} took damage={ctx.damage}, poiseDamage={ctx.poiseDamage}, impact={ctx.impact}, HP={_currentHp}");

        if (hitFlash != null)
        {
            hitFlash.PlayFlash();
        }

        HitStopManager.Instance?.Play(hitStopDuration);

        OnHpChanged?.Invoke(_currentHp, maxHp);

        if (_currentHp <= 0)
        {
            ctx.reaction = HitReaction.None;
            HitEventBus.Publish(ctx);
            // 死亡走OnDead事件，不触发OnHit
            Die();
            return;
        }

        if (_staggerable != null && _staggerable.IsInPoiseBreak())
        {
            ctx.reaction = HitReaction.None;
            HitEventBus.Publish(ctx);
            OnHit?.Invoke(ctx.reaction);
            return;
        }

        _currentPoise = Mathf.Max(0f, _currentPoise - ctx.poiseDamage);
        OnPoiseChanged?.Invoke(_currentPoise, maxPoise);

        if (_currentPoise <= 0f)
        {
            ctx.reaction = HitReaction.PoiseBreak;
            HitEventBus.Publish(ctx);
            OnHit?.Invoke(ctx.reaction);
            HandlePoiseBreak(ctx.hitDirection);
            return;
        }

        if (staggerReceiver != null)
        {
            HitReaction reaction = staggerReceiver.ProcessImpact(ctx.impact, ctx.hitDirection);
            ctx.reaction = reaction;
            HitEventBus.Publish(ctx);
        }
        else
        {
            ctx.reaction = HitReaction.None;
            HitEventBus.Publish(ctx);
        }

        OnHit?.Invoke(ctx.reaction);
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
