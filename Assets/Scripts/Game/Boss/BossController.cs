using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Boss 行为控制器。
/// 结构与 EnemyController 保持一致：移动决策 + 反应状态 + 技能协程。
/// </summary>
public class BossController : MonoBehaviour, IStaggerable, IBossInitializable
{
    private enum ReactionState
    {
        Normal,
        Stagger,
        HeavyStagger,
        PoiseBreak
    }

    private enum ActionState
    {
        Idle,
        Chase,
        MeleeAttack,
        DashAttack,
        Recover,
        Dead
    }

    [Header("Identity")]
    [Tooltip("全局唯一 Boss ID，用于击破记录")]
    [SerializeField] private string bossId;

    [Header("Refs")]
    [SerializeField] private Rigidbody2D rb;
    [SerializeField] private Transform visualRoot;
    [SerializeField] private Transform player;
    [SerializeField] private EnemyHealth combatHealth;
    [SerializeField] private EnemyKnockback knockback;

    [Header("Move")]
    [SerializeField] private float moveSpeed = 2.5f;
    [SerializeField] private float stopDistance = 1.8f;

    [Header("Detect")]
    [SerializeField] private float detectRange = 10f;

    [Header("Melee Attack")]
    [SerializeField] private int meleeDamage = 1;
    [SerializeField] private float meleeImpact = 1.5f;
    [SerializeField] private float meleeRange = 2.2f;
    [SerializeField] private float meleeRadius = 1.2f;
    [SerializeField] private float meleeWindup = 0.35f;
    [SerializeField] private float meleeRecover = 0.4f;
    [SerializeField] private float meleeToughnessBonus = 10f;
    [SerializeField] private float meleeForwardOffset = 1.6f;
    [SerializeField] private float meleeHeightOffset = 0.5f;

    [Header("Dash Attack")]
    [SerializeField] private int dashDamage = 1;
    [SerializeField] private float dashImpact = 2f;
    [SerializeField] private float dashMinRange = 3f;
    [SerializeField] private float dashSpeed = 10f;
    [SerializeField] private float dashDuration = 0.35f;
    [SerializeField] private float dashWindup = 0.45f;
    [SerializeField] private float dashRecover = 0.6f;
    [SerializeField] private float dashCooldown = 3.5f;
    [SerializeField] private float dashToughnessBonus = 16f;
    [SerializeField] private float dashHitCooldown = 0.3f;

    [Header("Reaction")]
    [SerializeField] private float staggerDuration = 0.16f;
    [SerializeField] private float heavyStaggerDuration = 0.3f;
    [SerializeField] private float poiseBreakDuration = 0.6f;

    [Header("Hit Stop")]
    [SerializeField] private float staggerHitStopDuration = 0.06f;
    [SerializeField] private float heavyStaggerHitStopDuration = 0.09f;
    [SerializeField] private float poiseBreakHitStopDuration = 0.14f;

    [Header("Safety")]
    [SerializeField] private bool autoDisableEnemyController = true;

    private ActionState _actionState = ActionState.Idle;
    private ReactionState _reactionState = ReactionState.Normal;
    private bool _isFacingRight = true;
    private bool _isBusy;
    private bool _isDashing;
    private bool _isDead;
    private float _lastDashTime = -999f;
    private float _lastDashHitTime = -999f;
    private float _reactionTimer;
    private bool _poiseBreakEndedThisFrame;
    private Coroutine _currentActionRoutine;
    private bool _hasAggro;

    private void Reset()
    {
        rb = GetComponent<Rigidbody2D>();
        combatHealth = GetComponent<EnemyHealth>();
        knockback = GetComponent<EnemyKnockback>();
    }

    private void Awake()
    {
        if (rb == null)
            rb = GetComponent<Rigidbody2D>();

        if (visualRoot == null)
            visualRoot = transform;

        if (combatHealth == null)
            combatHealth = GetComponent<EnemyHealth>();

        if (knockback == null)
            knockback = GetComponent<EnemyKnockback>();

        if (autoDisableEnemyController)
        {
            var conflict = GetComponent<EnemyController>();
            if (conflict != null && conflict.enabled)
            {
                conflict.enabled = false;
                Debug.LogWarning($"[BossController] Disabled EnemyController on '{name}' to avoid movement conflicts.");
            }
        }
    }

    private void OnEnable()
    {
        _isDead = false;

        if (combatHealth != null)
            combatHealth.OnDead += HandleDead;

        TryResolvePlayer();
    }

    private void OnDisable()
    {
        if (combatHealth != null)
            combatHealth.OnDead -= HandleDead;
    }

    public string BossId => bossId;
    public event Action OnAggroActivated;
    public event Action OnAggroLost;

    public void SetPlayer(Transform target)
    {
        player = target;
    }

    private void Update()
    {
        _poiseBreakEndedThisFrame = false;
        UpdateReactionState();
    }

    private void FixedUpdate()
    {
        if (_isDead || _actionState == ActionState.Dead)
            return;

        if (knockback != null && knockback.IsInKnockback)
            return;

        if (IsInReaction())
        {
            SetHorizontalVelocity(0f);
            return;
        }

        if (_isBusy)
            return;

        if (player == null)
            TryResolvePlayer();

        if (player == null)
        {
            SetHorizontalVelocity(0f);
            _actionState = ActionState.Idle;
            return;
        }

        float distance = Vector2.Distance(transform.position, player.position);

        if (distance > detectRange)
        {
            SetHorizontalVelocity(0f);
            _actionState = ActionState.Idle;
            return;
        }

        DecideAction(distance);
    }

    private void TryResolvePlayer()
    {
        if (player != null)
            return;

        var playerController = FindFirstObjectByType<PlayerController>();
        if (playerController != null)
            player = playerController.transform;
    }

    private void UpdateReactionState()
    {
        if (!IsInReaction())
            return;

        _reactionTimer -= Time.deltaTime;
        if (_reactionTimer > 0f)
            return;

        if (_reactionState == ReactionState.PoiseBreak)
            _poiseBreakEndedThisFrame = true;

        _reactionTimer = 0f;
        _reactionState = ReactionState.Normal;
        _actionState = ActionState.Idle;
    }

    private bool IsInReaction()
    {
        return _reactionState != ReactionState.Normal;
    }

    private void DecideAction(float distance)
    {
        if (!_hasAggro)
        {
            _hasAggro = true;
            OnAggroActivated?.Invoke();
        }

        FaceToPlayerImmediate();

        bool canDash = Time.time >= _lastDashTime + dashCooldown;
        if (canDash && distance >= dashMinRange && distance <= detectRange)
        {
            StartActionRoutine(DashAttackRoutine());
            return;
        }

        if (distance <= meleeRange)
        {
            StartActionRoutine(MeleeAttackRoutine());
            return;
        }

        _actionState = ActionState.Chase;
        ChasePlayer();
    }

    private void StartActionRoutine(IEnumerator routine)
    {
        if (_currentActionRoutine != null)
            return;

        _currentActionRoutine = StartCoroutine(routine);
    }

    private void ChasePlayer()
    {
        float deltaX = player.position.x - transform.position.x;

        if (Mathf.Abs(deltaX) <= stopDistance)
        {
            SetHorizontalVelocity(0f);
            FaceToPlayerImmediate();
            return;
        }

        float dir = Mathf.Sign(deltaX);
        SetFacing(dir > 0f);
        SetHorizontalVelocity(dir * moveSpeed);
    }

    private IEnumerator MeleeAttackRoutine()
    {
        _isBusy = true;
        _actionState = ActionState.MeleeAttack;
        SetHorizontalVelocity(0f);
        SetActionToughnessBonus(meleeToughnessBonus);

        FaceToPlayerImmediate();
        yield return new WaitForSeconds(meleeWindup);

        DoMeleeHit();
        yield return new WaitForSeconds(meleeRecover);

        SetActionToughnessBonus(0f);
        _actionState = ActionState.Recover;
        _isBusy = false;
        _currentActionRoutine = null;
    }

    private void DoMeleeHit()
    {
        Vector2 center = GetMeleeCenter();
        Collider2D[] hits = Physics2D.OverlapCircleAll(center, meleeRadius);

        foreach (var hit in hits)
        {
            if (!hit.TryGetComponent<IDamageable>(out var damageable))
                continue;

            if (!hit.GetComponentInParent<PlayerController>())
                continue;

            Vector2 hitDirection = _isFacingRight ? Vector2.right : Vector2.left;
            Vector2 contactPos = hit.ClosestPoint(center);

            HitContext ctx = new HitContext
            {
                damage = meleeDamage,
                poiseDamage = 0f,
                impact = meleeImpact,
                hitDirection = hitDirection,
                hitPosition = contactPos,
                hitType = HitType.Blunt,
                reaction = HitReaction.None
            };

            damageable.TakeDamage(ctx);
        }
    }

    private IEnumerator DashAttackRoutine()
    {
        _isBusy = true;
        _actionState = ActionState.DashAttack;
        SetHorizontalVelocity(0f);
        SetActionToughnessBonus(dashToughnessBonus);

        FaceToPlayerImmediate();
        yield return new WaitForSeconds(dashWindup);

        _lastDashTime = Time.time;
        _isDashing = true;

        float dir = _isFacingRight ? 1f : -1f;
        rb.linearVelocity = new Vector2(dir * dashSpeed, rb.linearVelocity.y);
        yield return new WaitForSeconds(dashDuration);

        _isDashing = false;
        SetHorizontalVelocity(0f);
        yield return new WaitForSeconds(dashRecover);

        SetActionToughnessBonus(0f);
        _actionState = ActionState.Recover;
        _isBusy = false;
        _currentActionRoutine = null;
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (_isDashing)
            TryDashDamage(collision.collider);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (_isDashing)
            TryDashDamage(other);
    }

    private void TryDashDamage(Collider2D other)
    {
        if (Time.time < _lastDashHitTime + dashHitCooldown)
            return;

        if (!other.GetComponentInParent<PlayerController>())
            return;

        IDamageable damageable = other.GetComponentInParent<IDamageable>();
        if (damageable == null)
            return;

        Vector2 hitDirection = _isFacingRight ? Vector2.right : Vector2.left;
        Vector2 contactPos = other.ClosestPoint(transform.position);

        HitContext ctx = new HitContext
        {
            damage = dashDamage,
            poiseDamage = 0f,
            impact = dashImpact,
            hitDirection = hitDirection,
            hitPosition = contactPos,
            hitType = HitType.Blunt,
            reaction = HitReaction.None
        };

        damageable.TakeDamage(ctx);
        _lastDashHitTime = Time.time;
    }

    private Vector2 GetMeleeCenter()
    {
        float dir = _isFacingRight ? 1f : -1f;
        return new Vector2(
            transform.position.x + meleeForwardOffset * dir,
            transform.position.y + meleeHeightOffset
        );
    }

    private void SetHorizontalVelocity(float x)
    {
        if (rb == null)
            return;

        rb.linearVelocity = new Vector2(x, rb.linearVelocity.y);
    }

    private void StopCurrentAction()
    {
        if (_currentActionRoutine != null)
        {
            StopCoroutine(_currentActionRoutine);
            _currentActionRoutine = null;
        }

        SetActionToughnessBonus(0f);
        _isBusy = false;
        _isDashing = false;
        SetHorizontalVelocity(0f);
    }

    private void HandleDead()
    {
        StopCurrentAction();
        _isDead = true;
        _actionState = ActionState.Dead;
        _reactionState = ReactionState.Normal;
        _reactionTimer = 0f;
        _poiseBreakEndedThisFrame = false;

        if (rb != null)
            rb.linearVelocity = Vector2.zero;
    }

    private void FaceToPlayerImmediate()
    {
        if (player == null)
            return;

        float deltaX = player.position.x - transform.position.x;
        if (Mathf.Abs(deltaX) <= 0.01f)
            return;

        SetFacing(deltaX > 0f);
    }

    private void SetFacing(bool faceRight)
    {
        _isFacingRight = faceRight;
        if (visualRoot == null)
            return;

        Vector3 scale = visualRoot.localScale;
        scale.x = Mathf.Abs(scale.x) * (_isFacingRight ? 1f : -1f);
        visualRoot.localScale = scale;
    }

    private void SetActionToughnessBonus(float value)
    {
        if (combatHealth != null)
            combatHealth.SetActionToughnessBonus(value);
    }

    public void OnStagger(Vector2 hitDirection)
    {
        if (_reactionState == ReactionState.HeavyStagger || _reactionState == ReactionState.PoiseBreak)
            return;

        StopCurrentAction();
        _reactionState = ReactionState.Stagger;
        _reactionTimer = Mathf.Max(_reactionTimer, staggerDuration);
        knockback?.PlayKnockback(hitDirection);
        HitStopManager.Instance?.Play(staggerHitStopDuration);
    }

    public void OnHeavyStagger(Vector2 hitDirection)
    {
        if (_reactionState == ReactionState.PoiseBreak)
            return;

        StopCurrentAction();
        _reactionState = ReactionState.HeavyStagger;
        _reactionTimer = heavyStaggerDuration;
        knockback?.PlayHeavyKnockback(hitDirection);
        HitStopManager.Instance?.Play(heavyStaggerHitStopDuration);
    }

    public void OnPoiseBreak(Vector2 hitDirection)
    {
        StopCurrentAction();
        _reactionState = ReactionState.PoiseBreak;
        _reactionTimer = poiseBreakDuration;
        knockback?.PlayPoiseBreakKnockback(hitDirection);
        HitStopManager.Instance?.Play(poiseBreakHitStopDuration);
    }

    public bool IsInPoiseBreak()
    {
        return _reactionState == ReactionState.PoiseBreak;
    }

    public bool ConsumePoiseBreakEnded()
    {
        if (!_poiseBreakEndedThisFrame)
            return false;

        _poiseBreakEndedThisFrame = false;
        return true;
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectRange);

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, dashMinRange);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(GetMeleeCenter(), meleeRadius);
    }
}
