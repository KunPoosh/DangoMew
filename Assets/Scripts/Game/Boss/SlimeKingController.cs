using System;
using System.Collections;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>
/// 史莱姆王 Boss AI 控制器。
/// 基于跳跃的移动方式，拥有追击跳跃、砸地冲击波、投掷史莱姆、粘液连射四种行为。
/// 实现 IStaggerable 受击反应，IBossInitializable 生成点初始化。
/// </summary>
public class SlimeKingController : MonoBehaviour, IStaggerable, IBossInitializable
{
    private enum AIState { Idle, Jumping, Falling }
    private enum ActionState { None, SlamAttack, ThrowSlime, SpitBarrage }
    private enum ReactionState { Normal, Stagger, HeavyStagger, PoiseBreak }

    // ───────── Inspector ─────────

    [Header("Identity")]
    [Tooltip("全局唯一 Boss ID，用于击破记录")]
    [SerializeField] private string bossId = "slime_king";

    [Header("Refs")]
    [SerializeField] private Rigidbody2D rb;
    [SerializeField] private Transform visualRoot;
    [SerializeField] private EnemyKnockback enemyKnockback;
    [SerializeField] private EnemyHealth enemyHealth;
    [SerializeField] private Animator animator;
    [Tooltip("投射物生成点（史莱姆和粘液弹从此处发射）")]
    [SerializeField] private Transform throwPoint;
    [Tooltip("接触伤害组件（DamageTrigger 对象上的 EnemyContactDamage）")]
    [SerializeField] private EnemyContactDamage contactDamage;

    [Header("Contact Damage")]
    [Tooltip("默认接触伤害")]
    [SerializeField] private int contactBaseDamage = 1;
    [Tooltip("默认接触冲击")]
    [SerializeField] private float contactBaseImpact = 1f;

    [Header("Ground Check")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private Vector2 groundCheckSize = new Vector2(1.5f, 0.15f);
    [SerializeField] private LayerMask groundLayer;

    [Header("Platform Drop-Through — 平台穿透")]
    [Tooltip("Platform 层（单向平台所在层），用于动态切换 GroundCheck 和物理碰撞")]
    [SerializeField] private LayerMask platformLayer;
    [Tooltip("玩家脚底相对其 Transform 的 Y 偏移（锚点在中心时设为负半身高）")]
    [SerializeField] private float playerFootOffset = -0.5f;
    [Tooltip("玩家脚底低于 Boss 脚底超过此值时开始穿透")]
    [SerializeField] private float dropThreshold = 1.5f;
    [Tooltip("玩家脚底与 Boss 脚底高度差小于此值时恢复碰撞（迟滞防抖）")]
    [SerializeField] private float restoreThreshold = 1.0f;

    [Header("Aggro")]
    [Tooltip("玩家进入此范围后永久锁定仇恨直到死亡")]
    [SerializeField] private float aggroRange = 15f;

    [Header("Chase Jump")]
    [Tooltip("追击跳跃水平速度")]
    [SerializeField] private float jumpSpeedX = 4f;
    [Tooltip("追击跳跃垂直速度")]
    [SerializeField] private float jumpSpeedY = 8f;
    [Tooltip("跳跃速度随机偏移")]
    [SerializeField] private float jumpRandomOffset = 0.5f;
    [Tooltip("两次跳跃之间最短等待")]
    [SerializeField] private float idleMinTime = 0.8f;
    [Tooltip("两次跳跃之间最长等待")]
    [SerializeField] private float idleMaxTime = 1.5f;

    [Header("Slam Attack — 砸地")]
    [Tooltip("砸地期间额外韧性加成")]
    [SerializeField] private float slamToughnessBonus = 30f;
    [Tooltip("砸地起跳垂直速度")]
    [SerializeField] private float slamJumpSpeedY = 16f;
    [Tooltip("砸地起跳水平速度（朝玩家方向微调）")]
    [SerializeField] private float slamJumpSpeedX = 1f;
    [SerializeField] private int slamDamage = 2;
    [SerializeField] private float slamImpact = 3f;
    [Tooltip("砸地判定矩形大小")]
    [SerializeField] private Vector2 slamHitboxSize = new Vector2(6f, 2f);
    [Tooltip("砸地判定矩形中心偏移（相对自身）")]
    [SerializeField] private Vector2 slamHitboxOffset = new Vector2(0f, 0f);
    [SerializeField] private float slamCooldown = 6f;
    [Tooltip("砸地落地后的硬直恢复时间")]
    [SerializeField] private float slamRecovery = 0.8f;
    [Tooltip("砸地下落阶段的重力倍率（越大下落越快）")]
    [SerializeField] private float slamFallGravityScale = 5f;
    [Tooltip("冲击波射弹预制体")]
    [SerializeField] private GameObject shockwavePrefab;
    [Tooltip("冲击波生成点距离中心的水平偏移")]
    [SerializeField] private float shockwaveSpawnOffsetX = 1.5f;
    [Tooltip("冲击波飞行速度")]
    [SerializeField] private float shockwaveSpeed = 10f;
    [Tooltip("冲击波伤害")]
    [SerializeField] private int shockwaveDamage = 1;
    [Tooltip("冲击波冲击力")]
    [SerializeField] private float shockwaveImpact = 2f;

    [Header("Throw Slime — 投掷史莱姆")]
    [Tooltip("投掷史莱姆期间额外韧性加成")]
    [SerializeField] private float throwToughnessBonus = 20f;
    [SerializeField] private GameObject slimePrefab;
    [Tooltip("单次投掷的史莱姆数量")]
    [SerializeField] private int throwSlimeCount = 3;
    [Tooltip("投掷初速度大小（用于抛物线解算）")]
    [SerializeField] private float throwSpeed = 12f;
    [Tooltip("每颗史莱姆的角度随机偏移（度）")]
    [SerializeField] private float throwAngleSpread = 8f;
    [Tooltip("每颗史莱姆的速度随机偏移")]
    [SerializeField] private float throwSpeedSpread = 1.5f;
    [Tooltip("史莱姆的 Rigidbody2D.gravityScale（用于精确弹道解算）")]
    [SerializeField] private float throwGravityScale = 2f;
    [SerializeField] private float throwCooldown = 8f;
    [Tooltip("多轮投掷时每轮之间的间隔（秒）")]
    [SerializeField] private float throwWaveInterval = 1f;
    [Tooltip("投掷轮数（每轮触发一次 throw 动画）")]
    [SerializeField] private int throwWaveCount = 1;

    [Header("Spit Barrage — 粘液连射")]
    [Tooltip("粘液连射期间额外韧性加成")]
    [SerializeField] private float spitToughnessBonus = 20f;
    [Tooltip("粘液射弹预制体")]
    [SerializeField] private GameObject slimeBallPrefab;
    [Tooltip("单次齐射的射弹数量")]
    [SerializeField] private int spitCount = 5;
    [Tooltip("粘液弹飞行速度")]
    [SerializeField] private float spitSpeed = 8f;
    [Tooltip("粘液弹重力系数")]
    [SerializeField] private float spitGravityScale = 1f;
    [Tooltip("粘液弹伤害")]
    [SerializeField] private int spitDamage = 1;
    [Tooltip("粘液弹冲击力")]
    [SerializeField] private float spitImpact = 1.5f;
    [Tooltip("每颗粘液弹的角度随机偏移（度）")]
    [SerializeField] private float spitAngleSpread = 6f;
    [Tooltip("每颗粘液弹的速度随机偏移")]
    [SerializeField] private float spitSpeedSpread = 1f;
    [SerializeField] private float spitCooldown = 5f;
    [Tooltip("多轮连射时每轮之间的间隔（秒）")]
    [SerializeField] private float spitWaveInterval = 1f;
    [Tooltip("连射轮数（每轮触发一次 throw 动画）")]
    [SerializeField] private int spitWaveCount = 3;

    [Header("Attack Weights — 行为权重")]
    [SerializeField] private int chaseJumpWeight = 40;
    [SerializeField] private int slamWeight = 20;
    [SerializeField] private int throwSlimeWeight = 20;
    [SerializeField] private int spitWeight = 20;

    [Header("Death Rattle — 亡语散射")]
    [Tooltip("死亡时散射的史莱姆数量")]
    [SerializeField] private int deathSlimeCount = 5;
    [Tooltip("散射基础速度")]
    [SerializeField] private float deathThrowSpeed = 10f;
    [Tooltip("散射速度随机偏移")]
    [SerializeField] private float deathThrowSpeedSpread = 2f;

    [Header("Screen Shake — 屏幕震动")]
    [SerializeField] private float jumpShakeIntensity = 0.1f;
    [SerializeField] private float jumpShakeDuration = 0.15f;
    [SerializeField] private float landShakeIntensity = 0.2f;
    [SerializeField] private float landShakeDuration = 0.2f;
    [SerializeField] private float slamLandShakeIntensity = 0.5f;
    [SerializeField] private float slamLandShakeDuration = 0.35f;
    [SerializeField] private float deathShakeIntensity = 0.4f;
    [SerializeField] private float deathShakeDuration = 0.4f;

    [Header("Idle SFX")]
    [Tooltip("待机随机音效最短间隔")]
    [SerializeField] private float idleSFXMinInterval = 3f;
    [Tooltip("待机随机音效最长间隔")]
    [SerializeField] private float idleSFXMaxInterval = 6f;

    [Header("Reaction")]
    [SerializeField] private float staggerDuration = 0.2f;
    [SerializeField] private float heavyStaggerDuration = 0.4f;
    [SerializeField] private float poiseBreakDuration = 0.7f;

    [Header("Hit Stop")]
    [SerializeField] private float staggerHitStopDuration = 0.06f;
    [SerializeField] private float heavyStaggerHitStopDuration = 0.09f;
    [SerializeField] private float poiseBreakHitStopDuration = 0.14f;

    // ───────── Animator Hashes ─────────

    private static readonly int AnimIsGrounded = Animator.StringToHash("isGrounded");
    private static readonly int AnimVelocityY  = Animator.StringToHash("velocityY");
    private static readonly int AnimHit        = Animator.StringToHash("hit");
    private static readonly int AnimKnockout   = Animator.StringToHash("isKnockout");
    private static readonly int AnimIsDead     = Animator.StringToHash("isDead");
    private static readonly int AnimThrow      = Animator.StringToHash("throw");
    private static readonly int AnimIsSlamming = Animator.StringToHash("isSlamming");

    // ───────── Audio Events ─────────

    public event Action OnIdleSFX;
    public event Action OnJumpSFX;
    public event Action OnLandSFX;
    public event Action OnSlamStartSFX;
    public event Action OnSlamLandSFX;
    public event Action OnThrowSlimeSFX;
    public event Action OnSpitBarrageSFX;
    public event Action OnDeathSFX;

    // ───────── Runtime State ─────────

    private Transform _player;
    private bool _isDead;
    private bool _hasAggro;
    private bool _isBusy;
    private bool _isFacingRight = true;

    // AI
    private AIState _aiState = AIState.Idle;
    private ActionState _actionState = ActionState.None;
    private float _idleTimer;
    private float _nextIdleTime;

    // Ground
    private bool _isGrounded;
    private bool _wasGrounded;

    // Reaction
    private ReactionState _reactionState = ReactionState.Normal;
    private float _reactionTimer;
    private bool _poiseBreakEndedThisFrame;

    // Cooldowns
    private float _lastSlamTime = -999f;
    private float _lastThrowTime = -999f;
    private float _lastSpitTime = -999f;

    // Attack
    private Coroutine _attackRoutine;
    private bool _pendingSpawn;

    // Idle SFX
    private float _idleSFXTimer;
    private float _nextIdleSFXTime;

    // Slam gravity
    private float _defaultGravityScale;

    // Platform drop-through
    private bool _shouldDropThrough;
    private int _bossLayerIndex;
    private int _platformLayerIndex;

    // ───────── Lifecycle ─────────

    private void Awake()
    {
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        if (visualRoot == null) visualRoot = transform;
        if (enemyKnockback == null) enemyKnockback = GetComponent<EnemyKnockback>();
        if (enemyHealth == null) enemyHealth = GetComponent<EnemyHealth>();
        if (animator == null) animator = GetComponentInChildren<Animator>();

        _defaultGravityScale = rb != null ? rb.gravityScale : 1f;
        ApplyContactDamage(contactBaseDamage, contactBaseImpact);
        ScheduleNextIdle();
        ScheduleNextIdleSFX();

        // 缓存 Layer 索引，供 Physics2D.IgnoreLayerCollision 使用
        _bossLayerIndex = gameObject.layer;
        _platformLayerIndex = LayerMaskToIndex(platformLayer);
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

        // 恢复 Boss↔Platform 层碰撞，防止残留状态
        if (_shouldDropThrough && _platformLayerIndex >= 0)
            Physics2D.IgnoreLayerCollision(_bossLayerIndex, _platformLayerIndex, false);
        _shouldDropThrough = false;
    }

    // ───────── IBossInitializable ─────────

    public string BossId => bossId;
    public event Action OnAggroActivated;
    public event Action OnAggroLost;

    public void SetPlayer(Transform target) => _player = target;

    // ───────── Update ─────────

    private void Update()
    {
        if (_isDead) return;

        _poiseBreakEndedThisFrame = false;
        UpdateReactionState();
        UpdateGrounded();
        UpdatePlatformDropThrough();
        UpdateAnimator();

        if (!_hasAggro)
        {
            CheckAggro();
            return;
        }

        if (IsInReaction() || (enemyKnockback != null && enemyKnockback.IsInKnockback))
            return;

        if (!_isBusy)
            UpdateAI();
    }

    // ───────── Ground ─────────

    private void UpdateGrounded()
    {
        _wasGrounded = _isGrounded;

        // 穿透时只检测 Ground 层；正常时检测 Ground + Platform
        LayerMask effectiveMask = _shouldDropThrough ? groundLayer : (groundLayer | platformLayer);
        _isGrounded = groundCheck != null &&
                      Physics2D.OverlapBox(groundCheck.position, groundCheckSize, 0f, effectiveMask);

        if (_isGrounded && !_wasGrounded)
            OnLanded();
    }

    private void OnLanded()
    {
        // 砸地攻击落地
        if (_actionState == ActionState.SlamAttack)
        {
            rb.gravityScale = _defaultGravityScale;
            ApplyContactDamage(contactBaseDamage, contactBaseImpact);
            ExecuteSlamLanding();
            _attackRoutine = StartCoroutine(SlamRecoveryRoutine());
            return;
        }

        // 普通落地
        if (_aiState == AIState.Jumping || _aiState == AIState.Falling)
        {
            _aiState = AIState.Idle;
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            ScheduleNextIdle();
            OnLandSFX?.Invoke();
            ScreenShakeManager.Instance?.Shake(landShakeIntensity, landShakeDuration);
        }
    }

    // ───────── AI ─────────

    private void UpdateAI()
    {
        switch (_aiState)
        {
            case AIState.Idle:
                _idleTimer += Time.deltaTime;
                if (_idleTimer >= _nextIdleTime)
                    DecideAndExecuteAction();

                // 待机随机音效
                _idleSFXTimer += Time.deltaTime;
                if (_idleSFXTimer >= _nextIdleSFXTime)
                {
                    OnIdleSFX?.Invoke();
                    ScheduleNextIdleSFX();
                }
                break;

            case AIState.Jumping:
                if (rb.linearVelocity.y < 0f)
                {
                    _aiState = AIState.Falling;
                    // 砸地攻击下落阶段加速重力
                    if (_actionState == ActionState.SlamAttack)
                        rb.gravityScale = slamFallGravityScale;
                }
                break;

            case AIState.Falling:
                // 等待 OnLanded 处理
                break;
        }
    }

    private void DecideAndExecuteAction()
    {
        if (_player == null)
        {
            TryResolvePlayer();
            if (_player == null) return;
        }

        bool canSlam  = Time.time >= _lastSlamTime + slamCooldown;
        bool canThrow = Time.time >= _lastThrowTime + throwCooldown && slimePrefab != null;
        bool canSpit  = Time.time >= _lastSpitTime + spitCooldown && slimeBallPrefab != null;

        // 按权重随机选择行为
        int totalWeight = chaseJumpWeight;
        if (canSlam)  totalWeight += slamWeight;
        if (canThrow) totalWeight += throwSlimeWeight;
        if (canSpit)  totalWeight += spitWeight;

        int roll = Random.Range(0, totalWeight);

        roll -= chaseJumpWeight;
        if (roll < 0) { ExecuteChaseJump(); return; }

        if (canSlam)
        {
            roll -= slamWeight;
            if (roll < 0) { ExecuteSlamAttack(); return; }
        }

        if (canThrow)
        {
            roll -= throwSlimeWeight;
            if (roll < 0) { ExecuteThrowSlime(); return; }
        }

        if (canSpit)
        {
            roll -= spitWeight;
            if (roll < 0) { ExecuteSpitBarrage(); return; }
        }

        // 兜底
        ExecuteChaseJump();
    }

    // ───────── Chase Jump ─────────

    private void ExecuteChaseJump()
    {
        FacePlayer();
        float dirX = _isFacingRight ? 1f : -1f;
        float vx = dirX * (jumpSpeedX + Random.Range(-jumpRandomOffset, jumpRandomOffset));
        float vy = jumpSpeedY + Random.Range(-jumpRandomOffset, jumpRandomOffset);

        rb.linearVelocity = new Vector2(vx, vy);
        _aiState = AIState.Jumping;
        OnJumpSFX?.Invoke();
        ScreenShakeManager.Instance?.Shake(jumpShakeIntensity, jumpShakeDuration);
    }

    // ───────── Slam Attack ─────────

    private void ExecuteSlamAttack()
    {
        FacePlayer();
        _actionState = ActionState.SlamAttack;
        _lastSlamTime = Time.time;
        SetActionToughnessBonus(slamToughnessBonus);

        float dirX = _isFacingRight ? 1f : -1f;
        rb.linearVelocity = new Vector2(dirX * slamJumpSpeedX, slamJumpSpeedY);
        _aiState = AIState.Jumping;
        ApplyContactDamage(slamDamage, slamImpact);
        OnSlamStartSFX?.Invoke();

        if (animator != null)
            animator.SetBool(AnimIsSlamming, true);
    }

    private void ExecuteSlamLanding()
    {
        // 范围伤害判定
        Vector2 center = (Vector2)transform.position + slamHitboxOffset;
        var hits = Physics2D.OverlapBoxAll(center, slamHitboxSize, 0f);

        foreach (var hit in hits)
        {
            var pc = hit.GetComponentInParent<PlayerController>();
            if (pc == null) continue;

            var damageable = hit.GetComponentInParent<IDamageable>();
            if (damageable == null) continue;

            Vector2 hitDir = ((Vector2)hit.transform.position - (Vector2)transform.position).normalized;
            HitContext ctx = new HitContext
            {
                damage     = slamDamage,
                poiseDamage = 0f,
                impact     = slamImpact,
                hitDirection = hitDir,
                hitPosition  = hit.ClosestPoint(transform.position),
                hitType    = HitType.Blunt,
                reaction   = HitReaction.None
            };
            damageable.TakeDamage(ctx);
        }

        // 生成左右冲击波
        SpawnShockwaves();
        OnSlamLandSFX?.Invoke();
        ScreenShakeManager.Instance?.Shake(slamLandShakeIntensity, slamLandShakeDuration);

        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        // isSlamming 保持 true，由 SlamRecoveryRoutine 结束时关闭，
        // 确保 Animator 有时间走砸地落地转换分支。
    }

    private void SpawnShockwaves()
    {
        if (shockwavePrefab == null) return;

        float groundY = groundCheck != null ? groundCheck.position.y : transform.position.y;

        // 右侧冲击波
        Vector2 rightPos = new Vector2(transform.position.x + shockwaveSpawnOffsetX, groundY);
        var rightObj = Instantiate(shockwavePrefab, rightPos, Quaternion.identity);
        var rightProj = rightObj.GetComponent<Projectile>();
        if (rightProj != null)
        {
            rightProj.Setup(overrideSpeed: shockwaveSpeed, overrideDamage: shockwaveDamage, overrideImpact: shockwaveImpact);
            rightProj.Launch(Vector2.right);
        }

        // 左侧冲击波
        Vector2 leftPos = new Vector2(transform.position.x - shockwaveSpawnOffsetX, groundY);
        var leftObj = Instantiate(shockwavePrefab, leftPos, Quaternion.identity);
        var leftProj = leftObj.GetComponent<Projectile>();
        if (leftProj != null)
        {
            leftProj.Setup(overrideSpeed: shockwaveSpeed, overrideDamage: shockwaveDamage, overrideImpact: shockwaveImpact);
            leftProj.Launch(Vector2.left);
        }
    }

    private IEnumerator SlamRecoveryRoutine()
    {
        _isBusy = true;
        _aiState = AIState.Idle;
        yield return new WaitForSeconds(slamRecovery);

        if (animator != null)
            animator.SetBool(AnimIsSlamming, false);

        SetActionToughnessBonus(0f);
        _actionState = ActionState.None;
        _isBusy = false;
        _attackRoutine = null;
        ScheduleNextIdle();
    }

    // ───────── Throw / Spit (共享动画，多轮触发) ─────────

    private void ExecuteThrowSlime()
    {
        _lastThrowTime = Time.time;
        _attackRoutine = StartCoroutine(
            MultiWaveAttackRoutine(ActionState.ThrowSlime, throwWaveCount, throwWaveInterval));
    }

    private void ExecuteSpitBarrage()
    {
        _lastSpitTime = Time.time;
        _attackRoutine = StartCoroutine(
            MultiWaveAttackRoutine(ActionState.SpitBarrage, spitWaveCount, spitWaveInterval));
    }

    /// <summary>
    /// 多轮攻击协程：每轮播一次 throw 动画 → 动画事件触发生成 → 等间隔 → 下一轮。
    /// </summary>
    private IEnumerator MultiWaveAttackRoutine(ActionState action, int waves, float interval)
    {
        _isBusy = true;
        _actionState = action;
        _pendingSpawn = false;

        float bonus = action == ActionState.ThrowSlime ? throwToughnessBonus : spitToughnessBonus;
        SetActionToughnessBonus(bonus);

        for (int i = 0; i < waves; i++)
        {
            FacePlayer();
            if (animator != null) animator.SetTrigger(AnimThrow);

            // 等待动画事件触发
            _pendingSpawn = true;

            // 等待本轮间隔
            yield return new WaitForSeconds(interval);
        }

        SetActionToughnessBonus(0f);
        _actionState = ActionState.None;
        _isBusy = false;
        _attackRoutine = null;
        ScheduleNextIdle();
    }

    /// <summary>
    /// 动画事件回调（Throw 动画中只需一个事件）。
    /// 根据当前 ActionState 一次性生成一轮散弹。
    /// </summary>
    public void OnThrowAnimEvent()
    {
        if (!_pendingSpawn) return;
        _pendingSpawn = false;

        switch (_actionState)
        {
            case ActionState.ThrowSlime:
                SpawnSlimeVolley();
                break;
            case ActionState.SpitBarrage:
                SpawnSpitVolley();
                break;
        }
    }

    // ── 投掷史莱姆 ──

    private void SpawnSlimeVolley()
    {
        if (slimePrefab == null || _player == null) return;
        OnThrowSlimeSFX?.Invoke();

        Vector2 spawnPos = throwPoint != null ? (Vector2)throwPoint.position : (Vector2)transform.position;
        Vector2 targetPos = _player.position;

        // 使用史莱姆的实际重力（gravityScale × 全局重力）来解算
        float g = Mathf.Abs(Physics2D.gravity.y) * throwGravityScale;
        float baseTheta = SolveHighArcAngle(spawnPos, targetPos, throwSpeed, g);

        for (int i = 0; i < throwSlimeCount; i++)
        {
            float angleOffset = Random.Range(-throwAngleSpread, throwAngleSpread) * Mathf.Deg2Rad;
            float speedOffset = Random.Range(-throwSpeedSpread, throwSpeedSpread);
            float theta = baseTheta + angleOffset;
            float finalSpeed = throwSpeed + speedOffset;
            float signX = (targetPos.x >= spawnPos.x) ? 1f : -1f;

            Vector2 velocity = new Vector2(
                signX * finalSpeed * Mathf.Cos(theta),
                finalSpeed * Mathf.Sin(theta)
            );

            var slime = Instantiate(slimePrefab, spawnPos, Quaternion.identity);

            var spawnable = slime.GetComponent<ISpawnable>();
            spawnable?.OnSpawned(_player, (Vector2)transform.position);

            var slimeRb = slime.GetComponent<Rigidbody2D>();
            if (slimeRb != null) slimeRb.linearVelocity = velocity;
        }
    }

    // ── 粘液连射 ──

    private void SpawnSpitVolley()
    {
        if (slimeBallPrefab == null || _player == null) return;
        OnSpitBarrageSFX?.Invoke();

        Vector2 spawnPos = throwPoint != null ? (Vector2)throwPoint.position : (Vector2)transform.position;
        Vector2 targetPos = _player.position;

        // 弹道解算使用 Boss 端配置的速度和重力
        float g = Mathf.Abs(Physics2D.gravity.y) * spitGravityScale;
        float baseTheta = SolveHighArcAngle(spawnPos, targetPos, spitSpeed, g);

        for (int i = 0; i < spitCount; i++)
        {
            float angleOffset = Random.Range(-spitAngleSpread, spitAngleSpread) * Mathf.Deg2Rad;
            float speedOffset = Random.Range(-spitSpeedSpread, spitSpeedSpread);
            float theta = baseTheta + angleOffset;
            float finalSpeed = spitSpeed + speedOffset;
            float signX = (targetPos.x >= spawnPos.x) ? 1f : -1f;

            Vector2 velocity = new Vector2(
                signX * finalSpeed * Mathf.Cos(theta),
                finalSpeed * Mathf.Sin(theta)
            );

            var obj = Instantiate(slimeBallPrefab, spawnPos, Quaternion.identity);
            var proj = obj.GetComponent<Projectile>();
            if (proj != null)
            {
                proj.Setup(overrideGravityScale: spitGravityScale, overrideDamage: spitDamage, overrideImpact: spitImpact);
                proj.LaunchWithVelocity(velocity);
            }
        }
    }

    // ── 高弧线抛物线解算 ──

    /// <summary>
    /// 根据初速度大小和重力，计算到达目标位置所需的高弧线发射仰角（弧度）。
    /// 射程不足时返回 60° 仰角。
    /// </summary>
    private static float SolveHighArcAngle(Vector2 origin, Vector2 target, float v, float g)
    {
        float dx = Mathf.Abs(target.x - origin.x);
        float dy = target.y - origin.y;

        if (g < 0.01f || dx < 0.1f)
            return 60f * Mathf.Deg2Rad;

        float v2 = v * v;
        float disc = v2 * v2 - g * (g * dx * dx + 2f * dy * v2);

        if (disc < 0f)
            return 60f * Mathf.Deg2Rad;

        // 高弧线解（用加号）
        float tanTheta = (v2 + Mathf.Sqrt(disc)) / (g * dx);
        return Mathf.Atan(tanTheta);
    }

    // ───────── Platform Drop-Through ─────────

    private void UpdatePlatformDropThrough()
    {
        if (_platformLayerIndex < 0 || _player == null) return;

        // 高度差判断（用脚底比较）
        float bossFoot = groundCheck != null ? groundCheck.position.y : transform.position.y;
        float playerFoot = _player.position.y + playerFootOffset;
        float heightDiff = bossFoot - playerFoot; // 正值 = 玩家在下方

        // 砸地期间强制穿透平台（防止头顶平台触发 GroundCheck 导致提前落地）
        bool slamActive = _actionState == ActionState.SlamAttack;

        // 迟滞切换
        if (!_shouldDropThrough && (heightDiff > dropThreshold || slamActive))
        {
            _shouldDropThrough = true;
            Physics2D.IgnoreLayerCollision(_bossLayerIndex, _platformLayerIndex, true);
        }
        else if (_shouldDropThrough && heightDiff < restoreThreshold && !slamActive)
        {
            _shouldDropThrough = false;
            Physics2D.IgnoreLayerCollision(_bossLayerIndex, _platformLayerIndex, false);
        }
    }

    /// <summary>
    /// 从 LayerMask 提取单层索引。多层或空返回 -1。
    /// </summary>
    private static int LayerMaskToIndex(LayerMask mask)
    {
        int value = mask.value;
        if (value == 0) return -1;
        for (int i = 0; i < 32; i++)
        {
            if ((value & (1 << i)) != 0) return i;
        }
        return -1;
    }

    // ───────── Aggro ─────────

    private void CheckAggro()
    {
        if (_player == null)
        {
            TryResolvePlayer();
            if (_player == null) return;
        }

        if (Vector2.Distance(transform.position, _player.position) <= aggroRange)
        {
            _hasAggro = true;
            OnAggroActivated?.Invoke();
        }
    }

    private void TryResolvePlayer()
    {
        if (_player != null) return;
        var pc = FindFirstObjectByType<PlayerController>();
        if (pc != null) _player = pc.transform;
    }

    // ───────── Reaction (IStaggerable) ─────────

    private void UpdateReactionState()
    {
        if (_reactionState == ReactionState.Normal) return;

        _reactionTimer -= Time.deltaTime;
        if (_reactionTimer <= 0f)
        {
            // 空中不恢复，延长到落地
            if (!_isGrounded) return;

            if (_reactionState == ReactionState.PoiseBreak)
                _poiseBreakEndedThisFrame = true;

            _reactionTimer = 0f;
            _reactionState = ReactionState.Normal;
            _aiState = AIState.Idle;
            // 不重置 idle 计时器：从被中断处继续倒计时，
            // 避免计时器反复重置导致永远无法出手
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

        StopCurrentAction();
        _reactionState = ReactionState.Stagger;
        _reactionTimer = Mathf.Max(_reactionTimer, staggerDuration);
        enemyKnockback?.PlayKnockback(hitDirection);
        HitStopManager.Instance?.Play(staggerHitStopDuration);

        if (animator != null) animator.SetTrigger(AnimHit);
    }

    public void OnHeavyStagger(Vector2 hitDirection)
    {
        if (_reactionState == ReactionState.PoiseBreak) return;

        StopCurrentAction();
        _reactionState = ReactionState.HeavyStagger;
        _reactionTimer = heavyStaggerDuration;
        enemyKnockback?.PlayHeavyKnockback(hitDirection);
        HitStopManager.Instance?.Play(heavyStaggerHitStopDuration);

        if (animator != null) animator.SetTrigger(AnimHit);
    }

    public void OnPoiseBreak(Vector2 hitDirection)
    {
        StopCurrentAction();
        _reactionState = ReactionState.PoiseBreak;
        _reactionTimer = poiseBreakDuration;
        enemyKnockback?.PlayPoiseBreakKnockback(hitDirection);
        HitStopManager.Instance?.Play(poiseBreakHitStopDuration);
    }

    // ───────── Action Control ─────────

    private void StopCurrentAction()
    {
        if (_attackRoutine != null)
        {
            StopCoroutine(_attackRoutine);
            _attackRoutine = null;
        }

        _isBusy = false;
        _actionState = ActionState.None;
        _pendingSpawn = false;
        SetActionToughnessBonus(0f);

        if (animator != null)
            animator.SetBool(AnimIsSlamming, false);

        rb.gravityScale = _defaultGravityScale;
        ApplyContactDamage(contactBaseDamage, contactBaseImpact);
        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
    }

    // ───────── Death ─────────

    private void HandleDead()
    {
        StopCurrentAction();
        _isDead = true;
        OnDeathSFX?.Invoke();
        ScreenShakeManager.Instance?.Shake(deathShakeIntensity, deathShakeDuration);
        _reactionTimer = 0f;
        _reactionState = ReactionState.Normal;
        _poiseBreakEndedThisFrame = false;

        if (rb != null) rb.linearVelocity = Vector2.zero;
        if (animator != null) animator.SetBool(AnimIsDead, true);

        SpawnDeathSlimeVolley();
    }

    /// <summary>
    /// 亡语：死亡瞬间向上方 ±60° 扇形散射史莱姆。
    /// 无指向性，不解算玩家位置。
    /// </summary>
    private void SpawnDeathSlimeVolley()
    {
        if (slimePrefab == null || deathSlimeCount <= 0) return;

        Vector2 spawnPos = throwPoint != null ? (Vector2)throwPoint.position : (Vector2)transform.position;

        for (int i = 0; i < deathSlimeCount; i++)
        {
            // 在 30°~150°（正上方 ±60°）范围内均匀分布
            float t = deathSlimeCount > 1 ? (float)i / (deathSlimeCount - 1) : 0.5f;
            float angleDeg = Mathf.Lerp(30f, 150f, t);
            float angleRad = angleDeg * Mathf.Deg2Rad;

            float speed = deathThrowSpeed + Random.Range(-deathThrowSpeedSpread, deathThrowSpeedSpread);
            Vector2 velocity = new Vector2(Mathf.Cos(angleRad), Mathf.Sin(angleRad)) * speed;

            var slime = Instantiate(slimePrefab, spawnPos, Quaternion.identity);

            var spawnable = slime.GetComponent<ISpawnable>();
            spawnable?.OnSpawned(_player, (Vector2)transform.position);

            var slimeRb = slime.GetComponent<Rigidbody2D>();
            if (slimeRb != null) slimeRb.linearVelocity = velocity;
        }
    }

    // ───────── Facing ─────────

    private void FacePlayer()
    {
        if (_player == null) return;
        float dirX = _player.position.x - transform.position.x;
        if (Mathf.Abs(dirX) > 0.01f)
            UpdateFacing(Mathf.Sign(dirX));
    }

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

    // ───────── Utility ─────────

    private void ScheduleNextIdle()
    {
        _idleTimer = 0f;
        _nextIdleTime = Random.Range(idleMinTime, idleMaxTime);
    }

    private void ScheduleNextIdleSFX()
    {
        _idleSFXTimer = 0f;
        _nextIdleSFXTime = Random.Range(idleSFXMinInterval, idleSFXMaxInterval);
    }

    // ───────── Toughness ─────────

    private void SetActionToughnessBonus(float value)
    {
        if (enemyHealth != null)
            enemyHealth.SetActionToughnessBonus(value);
    }

    // ───────── Contact Damage ─────────

    private void ApplyContactDamage(int dmg, float imp)
    {
        if (contactDamage == null) return;
        contactDamage.SetDamage(dmg);
        contactDamage.SetImpact(imp);
    }

    // ───────── Gizmos ─────────

    private void OnDrawGizmosSelected()
    {
        // 仇恨范围
        Gizmos.color = new Color(1f, 0.3f, 0.3f, 0.3f);
        Gizmos.DrawWireSphere(transform.position, aggroRange);

        // 砸地判定矩形
        Gizmos.color = new Color(1f, 0.5f, 0f, 0.4f);
        Gizmos.DrawWireCube((Vector2)transform.position + slamHitboxOffset, slamHitboxSize);

        // 冲击波生成点
        if (groundCheck != null)
        {
            float groundY = groundCheck.position.y;
            Gizmos.color = new Color(0f, 0.8f, 1f, 0.5f);
            Gizmos.DrawWireSphere(new Vector3(transform.position.x + shockwaveSpawnOffsetX, groundY, 0f), 0.2f);
            Gizmos.DrawWireSphere(new Vector3(transform.position.x - shockwaveSpawnOffsetX, groundY, 0f), 0.2f);
        }

        // GroundCheck 矩形范围
        if (groundCheck != null)
        {
            Gizmos.color = new Color(0f, 1f, 0f, 0.5f);
            Gizmos.DrawWireCube(groundCheck.position, groundCheckSize);
        }
    }
}
