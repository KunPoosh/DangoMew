using System.Collections;
using UnityEngine;

/// <summary>
/// Boss 行为控制器。
/// 当前包含追击、近战攻击、冲刺攻击，以及受击后的硬直/重击/击破状态。
/// </summary>
public class BossController : MonoBehaviour, IStaggerable
{
    private enum BossState
    {
        Idle,
        Chase,
        MeleeAttack,
        DashAttack,
        Recover,
        Stagger,
        HeavyStagger,
        PoiseBreak,
        Dead
    }

    [Header("Refs")]
    [SerializeField] private Rigidbody2D rb;
    [SerializeField] private Transform visualRoot;
    [SerializeField] private Transform player;
    [SerializeField] private BossHealth bossHealth;
    [SerializeField] private BossKnockback bossKnockback;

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
    [SerializeField] private Transform meleePoint;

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

    [Header("Contact Damage")]
    [SerializeField] private float dashHitCooldown = 0.3f;

    [Header("Reaction")]
    [SerializeField] private float staggerDuration = 0.16f;
    [SerializeField] private float heavyStaggerDuration = 0.3f;
    [SerializeField] private float poiseBreakDuration = 0.6f;

    [Header("Hit Stop")]
    [SerializeField] private float staggerHitStopDuration = 0.06f;
    [SerializeField] private float heavyStaggerHitStopDuration = 0.09f;
    [SerializeField] private float poiseBreakHitStopDuration = 0.14f;

    [SerializeField] private float meleeForwardOffset = 1.6f;
    [SerializeField] private float meleeHeightOffset = 0.5f;

    private BossState _state = BossState.Idle;
    private bool _isFacingRight = true;
    private bool _isBusy;
    private bool _isDashing;
    private float _lastDashTime = -999f;
    private float _lastDashHitTime = -999f;
    private float _reactionTimer;
    private bool _poiseBreakEndedThisFrame;
    private Coroutine _currentActionRoutine;

    private void Reset()
    {
        rb = GetComponent<Rigidbody2D>();
        bossHealth = GetComponent<BossHealth>();
        bossKnockback = GetComponent<BossKnockback>();
    }

    private void Awake()
    {
        if (rb == null)
            rb = GetComponent<Rigidbody2D>();

        if (visualRoot == null)
            visualRoot = transform;

        if (bossHealth == null)
            bossHealth = GetComponent<BossHealth>();

        if (bossKnockback == null)
            bossKnockback = GetComponent<BossKnockback>();
    }

    private void OnEnable()
    {
        if (bossHealth != null)
        {
            bossHealth.OnDead += HandleDead;
        }
    }

    private void OnDisable()
    {
        if (bossHealth != null)
        {
            bossHealth.OnDead -= HandleDead;
        }
    }

    private void Start()
    {
        if (player == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
                player = playerObj.transform;
        }
    }

    private void Update()
    {
        _poiseBreakEndedThisFrame = false;
        UpdateReactionState();
    }

    private void FixedUpdate()
    {
        if (_state == BossState.Dead)
            return;

        if (bossKnockback != null && bossKnockback.IsInKnockback)
            return;

        if (IsInReaction())
        {
            SetHorizontalVelocity(0f);
            return;
        }

        if (_isBusy)
            return;

        if (player == null)
        {
            SetHorizontalVelocity(0f);
            _state = BossState.Idle;
            return;
        }

        float distance = Vector2.Distance(transform.position, player.position);

        if (distance > detectRange)
        {
            SetHorizontalVelocity(0f);
            _state = BossState.Idle;
            return;
        }

        DecideAction(distance);
    }

    private void UpdateReactionState()
    {
        if (!IsInReaction())
            return;

        _reactionTimer -= Time.deltaTime;
        if (_reactionTimer <= 0f)
        {
            if (_state == BossState.PoiseBreak)
            {
                _poiseBreakEndedThisFrame = true;
            }

            _reactionTimer = 0f;
            _state = BossState.Idle;
        }
    }

    private bool IsInReaction()
    {
        return _state == BossState.Stagger
            || _state == BossState.HeavyStagger
            || _state == BossState.PoiseBreak;
    }

    private void DecideAction(float distance)
    {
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

        _state = BossState.Chase;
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

        bool faceRight = deltaX > 0f;
        SetFacing(faceRight);

        float dir = faceRight ? 1f : -1f;
        SetHorizontalVelocity(dir * moveSpeed);
    }

    private IEnumerator MeleeAttackRoutine()
    {
        _isBusy = true;
        _state = BossState.MeleeAttack;
        SetHorizontalVelocity(0f);
        bossHealth?.SetActionToughnessBonus(meleeToughnessBonus);

        FaceToPlayerImmediate();

        yield return new WaitForSeconds(meleeWindup);

        DoMeleeHit();

        yield return new WaitForSeconds(meleeRecover);

        bossHealth?.SetActionToughnessBonus(0f);
        _state = BossState.Recover;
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

            if (player == null || hit.transform != player)
                continue;

            Vector2 hitDirection = _isFacingRight ? Vector2.right : Vector2.left;
            damageable.TakeDamage(meleeDamage, 0f, meleeImpact, hitDirection);
        }
    }

    private IEnumerator DashAttackRoutine()
    {
        _isBusy = true;
        _state = BossState.DashAttack;
        SetHorizontalVelocity(0f);
        bossHealth?.SetActionToughnessBonus(dashToughnessBonus);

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

        bossHealth?.SetActionToughnessBonus(0f);
        _state = BossState.Recover;
        _isBusy = false;
        _currentActionRoutine = null;
    }

    private void HandleDead()
    {
        StopCurrentAction();

        _state = BossState.Dead;
        _isBusy = false;
        _isDashing = false;

        SetHorizontalVelocity(0f);

        Collider2D[] colliders = GetComponents<Collider2D>();
        foreach (var col in colliders)
        {
            col.enabled = false;
        }

        rb.simulated = false;
        gameObject.SetActive(false);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (!_isDashing)
            return;

        TryDashDamage(collision.collider);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!_isDashing)
            return;

        TryDashDamage(other);
    }

    private void TryDashDamage(Collider2D other)
    {
        if (Time.time < _lastDashHitTime + dashHitCooldown)
            return;

        if (player == null || other.transform != player)
            return;

        if (!other.TryGetComponent<IDamageable>(out var damageable))
            return;

        Vector2 hitDirection = _isFacingRight ? Vector2.right : Vector2.left;
        damageable.TakeDamage(dashDamage, 0f, dashImpact, hitDirection);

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
        rb.linearVelocity = new Vector2(x, rb.linearVelocity.y);
    }

    private void StopCurrentAction()
    {
        if (_currentActionRoutine != null)
        {
            StopCoroutine(_currentActionRoutine);
            _currentActionRoutine = null;
        }

        bossHealth?.SetActionToughnessBonus(0f);
        _isBusy = false;
        _isDashing = false;
        SetHorizontalVelocity(0f);
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectRange);

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, dashMinRange);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(GetMeleeCenterForGizmos(), meleeRadius);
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

    private Vector2 GetMeleeCenterForGizmos()
    {
        float dir = _isFacingRight ? 1f : -1f;

        return new Vector2(
            transform.position.x + meleeForwardOffset * dir,
            transform.position.y + meleeHeightOffset
        );
    }

    public void OnStagger(Vector2 hitDirection)
    {
        if (_state == BossState.HeavyStagger || _state == BossState.PoiseBreak)
            return;

        StopCurrentAction();

        _state = BossState.Stagger;
        _reactionTimer = Mathf.Max(_reactionTimer, staggerDuration);
        bossKnockback?.PlayKnockback(hitDirection);
        HitStopManager.Instance?.Play(staggerHitStopDuration);
    }

    public void OnHeavyStagger(Vector2 hitDirection)
    {
        if (_state == BossState.PoiseBreak)
            return;

        StopCurrentAction();

        _state = BossState.HeavyStagger;
        _reactionTimer = heavyStaggerDuration;
        bossKnockback?.PlayHeavyKnockback(hitDirection);
        HitStopManager.Instance?.Play(heavyStaggerHitStopDuration);
    }

    public void OnPoiseBreak(Vector2 hitDirection)
    {
        StopCurrentAction();

        _state = BossState.PoiseBreak;
        _reactionTimer = poiseBreakDuration;
        bossKnockback?.PlayPoiseBreakKnockback(hitDirection);
        HitStopManager.Instance?.Play(poiseBreakHitStopDuration);
    }

    public bool IsInPoiseBreak()
    {
        return _state == BossState.PoiseBreak;
    }

    public bool ConsumePoiseBreakEnded()
    {
        if (!_poiseBreakEndedThisFrame)
            return false;

        _poiseBreakEndedThisFrame = false;
        return true;
    }
}
