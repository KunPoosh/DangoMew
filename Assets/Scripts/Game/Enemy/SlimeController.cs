using System;
using UnityEngine;

/// <summary>
/// 史莱姆 AI 控制器。
/// 行为模式：待机/随机跳跃巡逻 ←→ 仇恨追击跳跃。
/// 实现 IStaggerable 受击反应、ISpawnable 刷怪器初始化。
/// 驱动 Animator 参数切换 idle/jump/fall/hit/knockout 动画。
/// </summary>
public class SlimeController : MonoBehaviour, IStaggerable, ISpawnable, ISafeZoneReactive
{
    private enum AIState
    {
        Idle,
        Jumping,
        Falling
    }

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
    [SerializeField] private EnemyKnockback enemyKnockback;
    [SerializeField] private EnemyHealth enemyHealth;
    [SerializeField] private Animator animator;

    [Header("Jump")]
    [Tooltip("基础起跳水平速度")]
    [SerializeField] private float jumpSpeedX = 3f;
    [Tooltip("基础起跳垂直速度")]
    [SerializeField] private float jumpSpeedY = 6f;
    [Tooltip("起跳速度随机偏移范围")]
    [SerializeField] private float jumpRandomOffset = 0.5f;
    [Tooltip("跳跃期间持续施加的水平推力（用于越过矮墙）")]
    [SerializeField] private float airHorizontalForce = 8f;

    [Header("Idle Timing")]
    [Tooltip("巡逻状态下两次跳跃之间的最小等待时间")]
    [SerializeField] private float idleMinTime = 1.0f;
    [Tooltip("巡逻状态下两次跳跃之间的最大等待时间")]
    [SerializeField] private float idleMaxTime = 3.0f;
    [Tooltip("仇恨状态下两次跳跃之间的最小等待时间")]
    [SerializeField] private float aggroIdleMinTime = 0.3f;
    [Tooltip("仇恨状态下两次跳跃之间的最大等待时间")]
    [SerializeField] private float aggroIdleMaxTime = 0.8f;

    [Header("Patrol")]
    [Tooltip("巡逻范围半径：超出此距离跳跃 100% 朝向出生点")]
    [SerializeField] private float patrolReturnRadius = 5f;
    [Tooltip("巡逻范围内：离出生点越远朝向出生点的概率越高（起始为 0，到达此半径时 100%）")]
    [SerializeField] private float patrolSoftRadius = 3f;

    [Header("Aggro Detect")]
    [Tooltip("近距离球形索敌半径（全方向）")]
    [SerializeField] private float nearDetectRadius = 3f;
    [Tooltip("朝向方向矩形索敌前方距离")]
    [SerializeField] private float forwardDetectRange = 7f;
    [Tooltip("朝向方向矩形索敌纵向半高")]
    [SerializeField] private float detectHalfHeight = 2f;
    [Tooltip("失去视野后保持仇恨的时间（秒）")]
    [SerializeField] private float aggroMemoryDuration = 3f;
    [Tooltip("超出此距离强制清空仇恨（应大于 patrolReturnRadius）")]
    [SerializeField] private float aggroLeashRadius = 10f;

    [Header("Reaction")]
    [SerializeField] private float staggerDuration = 0.18f;
    [SerializeField] private float heavyStaggerDuration = 0.35f;
    [SerializeField] private float poiseBreakDuration = 0.55f;

    [Header("Hit Stop")]
    [SerializeField] private float staggerHitStopDuration = 0.06f;
    [SerializeField] private float heavyStaggerHitStopDuration = 0.09f;
    [SerializeField] private float poiseBreakHitStopDuration = 0.14f;

    [Header("Ground Check")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float groundCheckRadius = 0.1f;
    [SerializeField] private LayerMask groundLayer;

    [Header("Idle SFX Timing")]
    [Tooltip("待机音效最小间隔")]
    [SerializeField] private float idleSFXMinInterval = 2f;
    [Tooltip("待机音效最大间隔")]
    [SerializeField] private float idleSFXMaxInterval = 5f;

    // ── Audio Events ──
    public event Action OnIdleSFX;
    public event Action OnJumpSFX;
    public event Action OnLandSFX;
    public event Action OnHitSFX;
    public event Action OnHeavyHitSFX;
    public event Action OnPoiseBreakSFX;
    public event Action OnDeathSFX;

    // Runtime state
    private Transform _player;
    private Vector2 _spawnOrigin;
    private bool _isDead;

    // Idle SFX
    private float _idleSFXTimer;
    private float _nextIdleSFXTime;

    // AI
    private AIState _aiState = AIState.Idle;
    private float _idleTimer;
    private float _nextIdleTime;
    private bool _isFacingRight = true;
    private float _jumpDirX; // 当前跳跃的水平方向（持续施力用）

    // Aggro
    private bool _hasAggro;
    private float _aggroLostTimer;

    // Reaction
    private ReactionState _reactionState = ReactionState.Normal;
    private float _reactionTimer;
    private bool _poiseBreakEndedThisFrame;

    // Ground
    private bool _isGrounded;
    private bool _wasGrounded;

    // Animator hashes
    private static readonly int AnimIsGrounded = Animator.StringToHash("isGrounded");
    private static readonly int AnimVelocityY = Animator.StringToHash("velocityY");
    private static readonly int AnimHit = Animator.StringToHash("hit");
    private static readonly int AnimKnockout = Animator.StringToHash("isKnockout");
    private static readonly int AnimIsDead = Animator.StringToHash("isDead");

    /// <summary>
    /// 跳跃强度系数，由 SlimeVariant 设置。
    /// </summary>
    public float JumpStrengthMultiplier { get; set; } = 1f;

    // ───────── ISafeZoneReactive ─────────
    public bool IsInSafeZone { get; set; }
    public Vector2 SpawnOrigin => _spawnOrigin;

    private void Reset()
    {
        rb = GetComponent<Rigidbody2D>();
        enemyKnockback = GetComponent<EnemyKnockback>();
        enemyHealth = GetComponent<EnemyHealth>();
        animator = GetComponentInChildren<Animator>();
    }

    private void Awake()
    {
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        if (visualRoot == null) visualRoot = transform;
        if (enemyKnockback == null) enemyKnockback = GetComponent<EnemyKnockback>();
        if (enemyHealth == null) enemyHealth = GetComponent<EnemyHealth>();
        if (animator == null) animator = GetComponentInChildren<Animator>();

        _spawnOrigin = transform.position;
        ScheduleNextIdle(false);
        ScheduleNextIdleSFX();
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

    // ───────── ISpawnable ─────────
    public void OnSpawned(Transform player, Vector2 spawnPosition)
    {
        _player = player;
        _spawnOrigin = spawnPosition;
    }

    public void SetPlayer(Transform target) => _player = target;

    // ───────── Update ─────────
    private void Update()
    {
        if (_isDead) return;

        _poiseBreakEndedThisFrame = false;
        UpdateReactionState();
        UpdateGrounded();
        UpdateAggro();

        if (!IsInReaction() && !(enemyKnockback != null && enemyKnockback.IsInKnockback))
        {
            UpdateAI();
        }

        UpdateAnimator();
    }

    private void FixedUpdate()
    {
        if (_isDead) return;

        if (enemyKnockback != null && enemyKnockback.IsInKnockback) return;
        if (IsInReaction()) return;

        // 跳跃期间持续施加水平推力（帮助越过矮墙）
        if (_aiState == AIState.Jumping || _aiState == AIState.Falling)
        {
            if (!_isGrounded && Mathf.Abs(_jumpDirX) > 0.01f)
            {
                float targetVx = _jumpDirX * airHorizontalForce;
                float currentVx = rb.linearVelocity.x;
                // 只在速度不足时施加，不超过目标速度
                if (Mathf.Abs(currentVx) < Mathf.Abs(targetVx))
                {
                    rb.linearVelocity = new Vector2(
                        Mathf.MoveTowards(currentVx, targetVx, airHorizontalForce * Time.fixedDeltaTime),
                        rb.linearVelocity.y
                    );
                }
            }
        }
    }

    // ───────── Ground ─────────
    private void UpdateGrounded()
    {
        _wasGrounded = _isGrounded;
        _isGrounded = groundCheck != null &&
                      Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer);

        // 刚落地
        if (_isGrounded && !_wasGrounded)
        {
            OnLanded();
        }
    }

    private void OnLanded()
    {
        if (_aiState == AIState.Jumping || _aiState == AIState.Falling)
        {
            _aiState = AIState.Idle;
            _jumpDirX = 0f;
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            ScheduleNextIdle(_hasAggro);
            OnLandSFX?.Invoke();
        }
    }

    // ───────── AI ─────────
    private void UpdateAI()
    {
        switch (_aiState)
        {
            case AIState.Idle:
                // 必须在地面上才能执行跳跃，空中时（如被Boss抛射）等待落地
                if (!_isGrounded) break;

                _idleTimer += Time.deltaTime;
                if (_idleTimer >= _nextIdleTime)
                {
                    ExecuteJump();
                    break;
                }
                // 待机音效随机触发
                _idleSFXTimer += Time.deltaTime;
                if (_idleSFXTimer >= _nextIdleSFXTime)
                {
                    OnIdleSFX?.Invoke();
                    ScheduleNextIdleSFX();
                }
                break;

            case AIState.Jumping:
                if (rb.linearVelocity.y < 0f)
                    _aiState = AIState.Falling;
                break;

            case AIState.Falling:
                // 等待落地，由 OnLanded 处理
                break;
        }
    }

    private void ExecuteJump()
    {
        float dirX = ChooseJumpDirection();
        _jumpDirX = dirX;

        float strength = JumpStrengthMultiplier;
        float vx = dirX * (jumpSpeedX + UnityEngine.Random.Range(-jumpRandomOffset, jumpRandomOffset)) * strength;
        float vy = (jumpSpeedY + UnityEngine.Random.Range(-jumpRandomOffset, jumpRandomOffset)) * strength;

        rb.linearVelocity = new Vector2(vx, vy);
        _aiState = AIState.Jumping;
        OnJumpSFX?.Invoke();

        if (Mathf.Abs(dirX) > 0.01f)
            UpdateFacing(dirX);
    }

    private float ChooseJumpDirection()
    {
        // 安全区内：100% 朝出生点撤退
        if (IsInSafeZone)
        {
            float dxToSpawn = _spawnOrigin.x - transform.position.x;
            return Mathf.Abs(dxToSpawn) > 0.1f ? Mathf.Sign(dxToSpawn) : (_isFacingRight ? 1f : -1f);
        }

        if (_hasAggro && _player != null)
        {
            // 仇恨状态：朝玩家跳
            float dx = _player.position.x - transform.position.x;
            return Mathf.Abs(dx) > 0.1f ? Mathf.Sign(dx) : (_isFacingRight ? 1f : -1f);
        }

        // 巡逻状态：根据离出生点距离决定方向偏好
        float distFromOrigin = transform.position.x - _spawnOrigin.x;
        float absDistance = Mathf.Abs(distFromOrigin);

        // 超出硬限制：100% 朝回
        if (absDistance >= patrolReturnRadius)
            return distFromOrigin > 0f ? -1f : 1f;

        // 软范围内：概率随距离线性增大
        float returnProbability = 0f;
        if (patrolSoftRadius > 0f)
            returnProbability = Mathf.Clamp01(absDistance / patrolSoftRadius);

        if (UnityEngine.Random.value < returnProbability)
            return distFromOrigin > 0f ? -1f : 1f;

        // 随机方向
        return UnityEngine.Random.value < 0.5f ? -1f : 1f;
    }

    private void ScheduleNextIdle(bool aggro)
    {
        _idleTimer = 0f;
        _nextIdleTime = aggro
            ? UnityEngine.Random.Range(aggroIdleMinTime, aggroIdleMaxTime)
            : UnityEngine.Random.Range(idleMinTime, idleMaxTime);
    }

    // ───────── Aggro ─────────
    private void UpdateAggro()
    {
        if (_player == null) return;

        // 安全区内：强制脱战，不获取仇恨
        if (IsInSafeZone)
        {
            if (_hasAggro) LoseAggro();
            return;
        }

        bool canSee = CheckPlayerVisible();
        float distFromSpawn = Vector2.Distance(transform.position, _spawnOrigin);

        // 超出拴绳距离，强制脱战
        if (distFromSpawn > aggroLeashRadius)
        {
            if (_hasAggro) LoseAggro();
            return;
        }

        if (canSee)
        {
            if (!_hasAggro) GainAggro();
            _aggroLostTimer = aggroMemoryDuration;
        }
        else if (_hasAggro)
        {
            _aggroLostTimer -= Time.deltaTime;
            if (_aggroLostTimer <= 0f)
                LoseAggro();
        }
    }

    private bool CheckPlayerVisible()
    {
        if (_player == null) return false;

        Vector2 toPlayer = (Vector2)_player.position - (Vector2)transform.position;

        // 近距离球形检测
        if (toPlayer.magnitude <= nearDetectRadius)
            return true;

        // 朝向方向矩形检测
        float facingDir = _isFacingRight ? 1f : -1f;

        // 玩家必须在朝向方向的前方
        if (toPlayer.x * facingDir <= 0f)
            return false;

        // 水平距离在前方范围内
        if (Mathf.Abs(toPlayer.x) > forwardDetectRange)
            return false;

        // 纵向距离在半高内
        if (Mathf.Abs(toPlayer.y) > detectHalfHeight)
            return false;

        return true;
    }

    private void GainAggro()
    {
        _hasAggro = true;
        _aggroLostTimer = aggroMemoryDuration;

        // 进入仇恨时如果正在待机，缩短等待时间
        if (_aiState == AIState.Idle)
            ScheduleNextIdle(true);
    }

    private void LoseAggro()
    {
        _hasAggro = false;
        _aggroLostTimer = 0f;

        if (_aiState == AIState.Idle)
            ScheduleNextIdle(false);
    }

    // ───────── Facing ─────────
    private void UpdateFacing(float dirX)
    {
        if (Mathf.Approximately(dirX, 0f) || visualRoot == null) return;

        _isFacingRight = dirX > 0f;
        Vector3 scale = visualRoot.localScale;
        scale.x = Mathf.Abs(scale.x) * (_isFacingRight ? 1f : -1f);
        visualRoot.localScale = scale;
    }

    // ───────── Animator ─────────
    private void UpdateAnimator()
    {
        if (animator == null) return;

        animator.SetBool(AnimIsGrounded, _isGrounded);
        animator.SetFloat(AnimVelocityY, rb.linearVelocity.y);
        animator.SetBool(AnimKnockout, _reactionState == ReactionState.PoiseBreak);
    }

    // ───────── Reaction (IStaggerable) ─────────
    private void UpdateReactionState()
    {
        if (_reactionState == ReactionState.Normal) return;

        _reactionTimer -= Time.deltaTime;
        if (_reactionTimer <= 0f)
        {
            // 空中不恢复，延长到落地
            if (!_isGrounded)
                return;

            if (_reactionState == ReactionState.PoiseBreak)
                _poiseBreakEndedThisFrame = true;

            _reactionTimer = 0f;
            _reactionState = ReactionState.Normal;
        }
    }

    private bool IsInReaction() => _reactionState != ReactionState.Normal;

    public bool IsInPoiseBreak() => _reactionState == ReactionState.PoiseBreak;

    public bool ConsumePoiseBreakEnded()
    {
        if (!_poiseBreakEndedThisFrame) return false;
        _poiseBreakEndedThisFrame = false;
        return true;
    }

    public void OnStagger(Vector2 hitDirection)
    {
        if (_reactionState == ReactionState.HeavyStagger || _reactionState == ReactionState.PoiseBreak)
            return;

        _reactionState = ReactionState.Stagger;
        _reactionTimer = Mathf.Max(_reactionTimer, staggerDuration);
        enemyKnockback?.PlayKnockback(hitDirection);
        HitStopManager.Instance?.Play(staggerHitStopDuration);
        OnHitSFX?.Invoke();

        if (animator != null) animator.SetTrigger(AnimHit);
    }

    public void OnHeavyStagger(Vector2 hitDirection)
    {
        if (_reactionState == ReactionState.PoiseBreak) return;

        _reactionState = ReactionState.HeavyStagger;
        _reactionTimer = heavyStaggerDuration;
        enemyKnockback?.PlayHeavyKnockback(hitDirection);
        HitStopManager.Instance?.Play(heavyStaggerHitStopDuration);
        OnHeavyHitSFX?.Invoke();

        if (animator != null) animator.SetTrigger(AnimHit);
    }

    public void OnPoiseBreak(Vector2 hitDirection)
    {
        _reactionState = ReactionState.PoiseBreak;
        _reactionTimer = poiseBreakDuration;
        enemyKnockback?.PlayPoiseBreakKnockback(hitDirection);
        HitStopManager.Instance?.Play(poiseBreakHitStopDuration);
        OnPoiseBreakSFX?.Invoke();

        // knockout 由 UpdateAnimator 中的 isKnockout bool 驱动
    }

    // ───────── Death ─────────
    private void HandleDead()
    {
        _isDead = true;
        _reactionTimer = 0f;
        _reactionState = ReactionState.Normal;
        _poiseBreakEndedThisFrame = false;
        _hasAggro = false;
        OnDeathSFX?.Invoke();

        if (rb != null) rb.linearVelocity = Vector2.zero;

        if (animator != null)
            animator.SetBool(AnimIsDead, true);
    }

    // ───────── Idle SFX ─────────
    private void ScheduleNextIdleSFX()
    {
        _idleSFXTimer = 0f;
        _nextIdleSFXTime = UnityEngine.Random.Range(idleSFXMinInterval, idleSFXMaxInterval);
    }

    // ───────── Gizmos ─────────
    private void OnDrawGizmosSelected()
    {
        Vector3 pos = transform.position;

        // 巡逻软范围
        Gizmos.color = new Color(0.2f, 0.8f, 0.2f, 0.3f);
        Vector3 origin = Application.isPlaying ? (Vector3)(Vector2)_spawnOrigin : pos;
        Gizmos.DrawWireSphere(origin, patrolSoftRadius);

        // 巡逻硬限制
        Gizmos.color = new Color(0.9f, 0.9f, 0.1f, 0.4f);
        Gizmos.DrawWireSphere(origin, patrolReturnRadius);

        // 仇恨拴绳
        Gizmos.color = new Color(1f, 0.2f, 0.2f, 0.3f);
        Gizmos.DrawWireSphere(origin, aggroLeashRadius);

        // 近距离球形索敌
        Gizmos.color = new Color(0.3f, 0.5f, 1f, 0.4f);
        Gizmos.DrawWireSphere(pos, nearDetectRadius);

        // 朝向方向矩形索敌
        Gizmos.color = new Color(0.3f, 0.5f, 1f, 0.25f);
        float facingDir = _isFacingRight ? 1f : -1f;
        Vector3 rectCenter = pos + new Vector3(facingDir * forwardDetectRange * 0.5f, 0f, 0f);
        Vector3 rectSize = new Vector3(forwardDetectRange, detectHalfHeight * 2f, 0f);
        Gizmos.DrawWireCube(rectCenter, rectSize);
    }
}
