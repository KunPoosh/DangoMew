using UnityEngine;

/// <summary>
/// 普通敌人的控制器。
/// 当前负责巡逻、追击，以及受击后的硬直/重击状态切换。
/// </summary>
public class EnemyController : MonoBehaviour, IStaggerable, ISpawnable
{
    private enum ReactionState
    {
        Normal,
        Stagger,
        HeavyStagger,
        PoiseBreak
    }

    [Header("Refs")]
    [SerializeField] private Rigidbody2D rb;
    [SerializeField] private Transform visualRoot;
    [SerializeField] private Transform leftPoint;
    [SerializeField] private Transform rightPoint;
    [SerializeField] private Transform player;
    [SerializeField] private EnemyKnockback enemyKnockback;
    [SerializeField] private EnemyHealth enemyHealth;

    [Header("Move")]
    [SerializeField] private float moveSpeed = 2f;
    [SerializeField] private float chaseSpeed = 2.8f;

    [Header("Detect")]
    [SerializeField] private float detectRange = 4f;
    [SerializeField] private float stopDistance = 0.8f;
    [SerializeField] private float patrolArriveThreshold = 0.05f;

    [Header("Reaction")]
    [SerializeField] private float staggerDuration = 0.18f;
    [SerializeField] private float heavyStaggerDuration = 0.35f;
    [SerializeField] private float poiseBreakDuration = 0.55f;

    [Header("Hit Stop")]
    [SerializeField] private float staggerHitStopDuration = 0.06f;
    [SerializeField] private float heavyStaggerHitStopDuration = 0.09f;
    [SerializeField] private float poiseBreakHitStopDuration = 0.14f;

    private bool _movingToRight = true;
    private float _reactionTimer;
    private ReactionState _reactionState = ReactionState.Normal;
    private bool _poiseBreakEndedThisFrame;
    private bool _isDead;

    private Vector2 _patrolOrigin;
    private float _patrolRadius;
    private bool _useOriginPatrol;

    private void Reset()
    {
        rb = GetComponent<Rigidbody2D>();
        enemyKnockback = GetComponent<EnemyKnockback>();
        enemyHealth = GetComponent<EnemyHealth>();
    }

    private void Awake()
    {
        if (rb == null)
            rb = GetComponent<Rigidbody2D>();

        if (visualRoot == null)
            visualRoot = transform;

        if (enemyKnockback == null)
            enemyKnockback = GetComponent<EnemyKnockback>();

        if (enemyHealth == null)
            enemyHealth = GetComponent<EnemyHealth>();
    }

    private void OnEnable()
    {
        _isDead = false;

        if (enemyHealth != null)
            enemyHealth.OnDead += HandleDead;
    }

    private void OnDisable()
    {
        if (enemyHealth != null)
            enemyHealth.OnDead -= HandleDead;
    }

    private void Update()
    {
        if (_isDead)
            return;

        _poiseBreakEndedThisFrame = false;
        UpdateReactionState();
    }

    private void FixedUpdate()
    {
        if (_isDead)
            return;

        if (enemyKnockback != null && enemyKnockback.IsInKnockback)
        {
            return;
        }

        if (IsInReaction())
        {
            SetHorizontalVelocity(0f);
            return;
        }

        if (player == null)
        {
            Patrol();
            return;
        }

        float distanceToPlayer = Vector2.Distance(transform.position, player.position);

        if (distanceToPlayer <= detectRange)
        {
            ChasePlayer();
        }
        else
        {
            Patrol();
        }
    }

    private void UpdateReactionState()
    {
        if (_reactionState == ReactionState.Normal)
            return;

        _reactionTimer -= Time.deltaTime;
        if (_reactionTimer <= 0f)
        {
            if (_reactionState == ReactionState.PoiseBreak)
            {
                _poiseBreakEndedThisFrame = true;
            }

            _reactionTimer = 0f;
            _reactionState = ReactionState.Normal;
        }
    }

    private bool IsInReaction()
    {
        return _reactionState != ReactionState.Normal;
    }

    public bool IsInPoiseBreak()
    {
        return _reactionState == ReactionState.PoiseBreak;
    }

    private void Patrol()
    {
        float leftX, rightX;

        if (_useOriginPatrol)
        {
            leftX = _patrolOrigin.x - _patrolRadius;
            rightX = _patrolOrigin.x + _patrolRadius;
        }
        else if (leftPoint != null && rightPoint != null)
        {
            leftX = leftPoint.position.x;
            rightX = rightPoint.position.x;
        }
        else
        {
            SetHorizontalVelocity(0f);
            return;
        }

        float targetX = _movingToRight ? rightX : leftX;
        float deltaX = targetX - transform.position.x;

        if (Mathf.Abs(deltaX) <= patrolArriveThreshold)
        {
            _movingToRight = !_movingToRight;
            targetX = _movingToRight ? rightX : leftX;
            deltaX = targetX - transform.position.x;
        }

        float dir = Mathf.Sign(deltaX);

        SetHorizontalVelocity(dir * moveSpeed);
        UpdateFacing(dir);
    }

    private void ChasePlayer()
    {
        float deltaX = player.position.x - transform.position.x;

        if (Mathf.Abs(deltaX) <= stopDistance)
        {
            SetHorizontalVelocity(0f);
            return;
        }

        float dir = Mathf.Sign(deltaX);

        SetHorizontalVelocity(dir * chaseSpeed);
        UpdateFacing(dir);
    }

    private void SetHorizontalVelocity(float x)
    {
        rb.linearVelocity = new Vector2(x, rb.linearVelocity.y);
    }

    private void UpdateFacing(float dir)
    {
        if (Mathf.Approximately(dir, 0f) || visualRoot == null)
            return;

        Vector3 scale = visualRoot.localScale;
        scale.x = Mathf.Abs(scale.x) * (dir > 0f ? 1f : -1f);
        visualRoot.localScale = scale;
    }

    public void SetPlayer(Transform target)
    {
        player = target;
    }

    public void InitializePatrol(Vector2 origin, float radius)
    {
        _patrolOrigin = origin;
        _patrolRadius = radius;
        _useOriginPatrol = true;
    }

    public void OnSpawned(Transform playerTarget, Vector2 spawnPosition)
    {
        SetPlayer(playerTarget);
        InitializePatrol(spawnPosition, 3f);
    }

    public void OnStagger(Vector2 hitDirection)
    {
        if (_reactionState == ReactionState.HeavyStagger || _reactionState == ReactionState.PoiseBreak)
            return;

        _reactionState = ReactionState.Stagger;
        _reactionTimer = Mathf.Max(_reactionTimer, staggerDuration);
        enemyKnockback?.PlayKnockback(hitDirection);
        HitStopManager.Instance?.Play(staggerHitStopDuration);
    }

    public void OnHeavyStagger(Vector2 hitDirection)
    {
        if (_reactionState == ReactionState.PoiseBreak)
            return;

        _reactionState = ReactionState.HeavyStagger;
        _reactionTimer = heavyStaggerDuration;
        enemyKnockback?.PlayHeavyKnockback(hitDirection);
        HitStopManager.Instance?.Play(heavyStaggerHitStopDuration);
    }

    public void OnPoiseBreak(Vector2 hitDirection)
    {
        _reactionState = ReactionState.PoiseBreak;
        _reactionTimer = poiseBreakDuration;
        enemyKnockback?.PlayPoiseBreakKnockback(hitDirection);
        HitStopManager.Instance?.Play(poiseBreakHitStopDuration);
    }

    public bool ConsumePoiseBreakEnded()
    {
        if (!_poiseBreakEndedThisFrame)
            return false;

        _poiseBreakEndedThisFrame = false;
        return true;
    }

    private void HandleDead()
    {
        _isDead = true;
        _reactionTimer = 0f;
        _reactionState = ReactionState.Normal;
        _poiseBreakEndedThisFrame = false;

        if (rb != null)
            rb.linearVelocity = Vector2.zero;
    }
}
