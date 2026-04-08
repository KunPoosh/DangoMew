using System;
using System.Collections;
using UnityEngine;
using VContainer;

public enum PlayerHitReaction
{
    Light,
    Heavy,
    Launch
}

/// <summary>
/// 玩家生命组件。
/// 三级受击判定：Light / Heavy / Launch，基于 impact 与 toughness 比较。
/// </summary>
public class PlayerHealth : MonoBehaviour, IDamageable
{
    [Header("Refs")]
    [SerializeField] private PlayerController playerController;
    [SerializeField] private PlayerAttack playerAttack;
    [SerializeField] private Transform visualRoot;

    [Header("Light Hit (impact ≤ toughness)")]
    [SerializeField] private float lightKnockbackX = 4f;
    [SerializeField] private float lightInvincibleDuration = 0.3f;
    [Tooltip("Light受击期间的移动速度乘数（0.2 = 减速到20%）")]
    [SerializeField] private float lightSpeedMultiplier = 0.2f;
    [Tooltip("Light减速持续时间")]
    [SerializeField] private float lightSlowDuration = 0.3f;

    [Header("Heavy Hit (toughness < impact ≤ toughness×1.5)")]
    [SerializeField] private Vector2 heavyKnockbackForce = new(8f, 5f);
    [SerializeField] private float heavyLockDuration = 0.35f;
    [SerializeField] private float heavyInvincibleDuration = 0.8f;
    [SerializeField] private float heavyHitStopDuration = 0.04f;

    [Header("Launch Hit (impact > toughness×1.5)")]
    [SerializeField] private Vector2 launchKnockbackForce = new(12f, 8f);
    [SerializeField] private float launchLockDuration = 0.55f;
    [SerializeField] private float launchInvincibleDuration = 1.2f;
    [SerializeField] private float launchHitStopDuration = 0.08f;

    [Header("Knockback Physics")]
    [Tooltip("击退后自由飞行时间，此期间不减速")]
    [SerializeField] private float knockbackFreeTime = 0.2f;
    [Tooltip("落地后水平速度线性阻尼（单位/秒²）")]
    [SerializeField] private float knockbackGroundDamping = 40f;

    private PlayerStateService _playerState;
    private DeathSequenceService _deathSequence;
    private bool _isInvincible;
    private bool _isDead;
    private Coroutine _invincibleRoutine;
    private Coroutine _hurtRoutine;
    private Coroutine _lightSlowRoutine;
    private SpriteRenderer[] _renderers;

    public event Action OnLightHit;
    public event Action OnHeavyHit;
    public event Action OnLaunchHit;
    public event Action OnDied;
    public event Action<HealContext> OnHealed;

    public bool IsDead => _isDead;

    public int CurrentHp => _playerState != null ? _playerState.CurrentHp : 0;
    public int MaxHp => _playerState != null ? _playerState.GetEffectiveMaxHp() : 0;
    public float CurrentToughness => _playerState != null ? _playerState.CurrentToughness : 0f;
    public float BaseToughness => _playerState != null ? _playerState.GetEffectiveToughness() : 0f;

    [Inject]
    public void Construct(PlayerStateService playerState, DeathSequenceService deathSequence)
    {
        _playerState = playerState;
        _deathSequence = deathSequence;
    }

    private void Reset()
    {
        playerController = GetComponent<PlayerController>();
        playerAttack = GetComponent<PlayerAttack>();
    }

    private void Awake()
    {
        if (playerController == null)
            playerController = GetComponent<PlayerController>();

        if (playerAttack == null)
            playerAttack = GetComponent<PlayerAttack>();

        if (visualRoot == null)
            visualRoot = transform;

        _renderers = visualRoot.GetComponentsInChildren<SpriteRenderer>(true);
    }

    private void Update()
    {
        if (!_isDead && _playerState != null)
            _playerState.TickRegen(Time.deltaTime);
    }

    public void Heal(HealContext ctx)
    {
        if (_isDead || _playerState == null) return;

        int before = _playerState.CurrentHp;

        if (ctx.fullHeal)
            _playerState.SetHp(_playerState.GetEffectiveMaxHp());
        else
            _playerState.ChangeHp(Mathf.Max(0, ctx.amount));

        int actual = _playerState.CurrentHp - before;
        if (actual > 0)
        {
            OnHealed?.Invoke(ctx);
            PlayerDamageEventBus.PublishHeal(new PlayerHealedArgs
            {
                amount = actual,
                position = transform.position,
                source = ctx.source
            });
        }
    }

    public void TakeDamage(HitContext ctx)
    {
        if (_playerState == null)
        {
            Debug.LogError("PlayerHealth: PlayerStateService 未注入。");
            return;
        }

        if (_isDead || _isInvincible)
            return;

        float defense = _playerState.GetEffectiveStat(StatType.Defense);
        int finalDamage = Mathf.Max(1, Mathf.RoundToInt(ctx.damage - defense));
        _playerState.ChangeHp(-finalDamage);

        // 发布玩家受伤事件（伤害数字等系统监听）
        PlayerDamageEventBus.PublishDamage(new PlayerDamagedArgs
        {
            finalDamage = finalDamage,
            position = transform.position
        });

        float toughness = _playerState.CurrentToughness;
        PlayerHitReaction reaction;

        if (ctx.impact <= toughness)
            reaction = PlayerHitReaction.Light;
        else if (ctx.impact <= toughness * 1.5f)
            reaction = PlayerHitReaction.Heavy;
        else
            reaction = PlayerHitReaction.Launch;

        Debug.Log($"Player TakeDamage: damage={ctx.damage}, finalDamage={finalDamage}, impact={ctx.impact}, toughness={toughness}, reaction={reaction}, HP={_playerState.CurrentHp}");

        // 无论是否致死，都先执行受击反应（击退、硬直等）
        ApplyHitReaction(reaction, ctx.hitDirection);

        // 死亡判定放在最后，致死一击的击退和UI更新都已完成
        if (_playerState.CurrentHp <= 0)
            Die();
    }

    private void ApplyHitReaction(PlayerHitReaction reaction, Vector2 hitDirection)
    {
        // hitDirection 是攻击者→受击者方向，击退同向
        float dirSign = Mathf.Sign(hitDirection.x);

        if (Mathf.Approximately(hitDirection.x, 0f))
            dirSign = playerController != null && playerController.IsFacingRight ? -1f : 1f;

        float knockbackDirX = dirSign;

        StopHurtRoutines();

        switch (reaction)
        {
            case PlayerHitReaction.Light:
                HandleLightHit(knockbackDirX);
                break;
            case PlayerHitReaction.Heavy:
                HandleHeavyHit(knockbackDirX);
                break;
            case PlayerHitReaction.Launch:
                HandleLaunchHit(knockbackDirX);
                break;
        }
    }

    private void HandleLightHit(float knockbackDirX)
    {
        if (playerController != null)
        {
            playerController.ApplyLightKnockback(knockbackDirX * lightKnockbackX);

            // 短时间大幅减速
            if (_lightSlowRoutine != null)
                StopCoroutine(_lightSlowRoutine);
            _lightSlowRoutine = StartCoroutine(LightSlowRoutine());
        }

        StartInvincible(lightInvincibleDuration);
        OnLightHit?.Invoke();
    }

    private void HandleHeavyHit(float knockbackDirX)
    {
        HitStopManager.Instance?.Play(heavyHitStopDuration);

        if (playerAttack != null)
        {
            playerAttack.ForceInterruptAttack();
            playerAttack.SetAttackLocked(true);
        }

        if (playerController != null)
        {
            playerController.SetMoveLocked(true);
            playerController.ApplyKnockback(new Vector2(
                knockbackDirX * heavyKnockbackForce.x,
                heavyKnockbackForce.y));
        }

        _hurtRoutine = StartCoroutine(HurtLockRoutine(heavyLockDuration));
        StartInvincible(heavyInvincibleDuration);
        OnHeavyHit?.Invoke();
    }

    private void HandleLaunchHit(float knockbackDirX)
    {
        HitStopManager.Instance?.Play(launchHitStopDuration);

        if (playerAttack != null)
        {
            playerAttack.ForceInterruptAttack();
            playerAttack.SetAttackLocked(true);
        }

        if (playerController != null)
        {
            playerController.SetMoveLocked(true);
            playerController.ApplyKnockback(new Vector2(
                knockbackDirX * launchKnockbackForce.x,
                launchKnockbackForce.y));
        }

        _hurtRoutine = StartCoroutine(HurtLockRoutine(launchLockDuration));
        StartInvincible(launchInvincibleDuration);
        OnLaunchHit?.Invoke();
    }

    private IEnumerator HurtLockRoutine(float duration)
    {
        // 阶段1：自由飞行，保持完整击退速度
        float freeTime = Mathf.Min(knockbackFreeTime, duration);
        yield return new WaitForSeconds(freeTime);

        // 阶段2：落地后线性阻尼减速
        float remaining = duration - freeTime;
        float elapsed = 0f;

        while (elapsed < remaining)
        {
            elapsed += Time.deltaTime;

            if (playerController != null && playerController.IsGroundedNow())
            {
                Vector2 vel = playerController.GetVelocity();
                float dampedX = Mathf.MoveTowards(vel.x, 0f, knockbackGroundDamping * Time.deltaTime);
                playerController.SetVelocity(new Vector2(dampedX, vel.y));
            }

            yield return null;
        }

        if (!_isDead)
        {
            if (playerController != null)
                playerController.SetMoveLocked(false);
            if (playerAttack != null)
                playerAttack.SetAttackLocked(false);
        }

        _hurtRoutine = null;
    }

    private void StartInvincible(float duration)
    {
        if (_invincibleRoutine != null)
            StopCoroutine(_invincibleRoutine);

        _invincibleRoutine = StartCoroutine(InvincibleRoutine(duration));
    }

    private IEnumerator InvincibleRoutine(float duration)
    {
        _isInvincible = true;
        float timer = 0f;

        while (timer < duration)
        {
            timer += 0.1f;

            foreach (var sr in _renderers)
            {
                if (sr != null)
                    sr.enabled = !sr.enabled;
            }

            yield return new WaitForSeconds(0.1f);
        }

        RestoreRenderersVisible();
        _isInvincible = false;
        _invincibleRoutine = null;
    }

    private void StopHurtRoutines()
    {
        if (_hurtRoutine != null)
        {
            StopCoroutine(_hurtRoutine);
            _hurtRoutine = null;

            // 被新受击打断时，先解锁旧的锁定状态（新的会立即重新锁定）
            if (playerController != null)
                playerController.SetMoveLocked(false);
            if (playerAttack != null)
                playerAttack.SetAttackLocked(false);
        }

        if (_lightSlowRoutine != null)
        {
            StopCoroutine(_lightSlowRoutine);
            _lightSlowRoutine = null;
            if (playerController != null)
                playerController.SetMoveSpeedMultiplier(1f);
        }
    }

    private IEnumerator LightSlowRoutine()
    {
        playerController.SetMoveSpeedMultiplier(lightSpeedMultiplier);
        yield return new WaitForSeconds(lightSlowDuration);
        playerController.SetMoveSpeedMultiplier(1f);
        _lightSlowRoutine = null;
    }

    private void Die()
    {
        _isDead = true;
        StopHurtRoutines();

        if (_invincibleRoutine != null)
        {
            StopCoroutine(_invincibleRoutine);
            _invincibleRoutine = null;
        }

        RestoreRenderersVisible();

        if (playerAttack != null)
        {
            playerAttack.ForceInterruptAttack();
            playerAttack.SetAttackLocked(true);
        }

        if (playerController != null)
        {
            playerController.SetMoveLocked(true);
            playerController.ClearJumpState();
        }

        Debug.Log("Player Dead");

        StartCoroutine(DeathDampingRoutine());

        OnDied?.Invoke();

        // 交由 DeathSequenceService 驱动后续流程（读档、重载场景等）
        _deathSequence?.BeginDeathSequence();
    }

    /// <summary>
    /// 死亡后的速度阻尼：先自由飞行一小段时间，再落地后线性减速到零。
    /// 机制与击飞受击一致（knockbackFreeTime + knockbackGroundDamping）。
    /// </summary>
    private IEnumerator DeathDampingRoutine()
    {
        // 自由飞行阶段
        yield return new WaitForSeconds(knockbackFreeTime);

        // 落地阻尼阶段
        while (playerController != null)
        {
            if (playerController.IsGroundedNow())
            {
                Vector2 vel = playerController.GetVelocity();
                float dampedX = Mathf.MoveTowards(vel.x, 0f, knockbackGroundDamping * Time.deltaTime);
                playerController.SetVelocity(new Vector2(dampedX, vel.y));

                if (Mathf.Abs(dampedX) < 0.01f)
                    break;
            }

            yield return null;
        }
    }

    private void RestoreRenderersVisible()
    {
        if (_renderers == null)
            return;

        foreach (var sr in _renderers)
        {
            if (sr != null)
                sr.enabled = true;
        }
    }
}
