using UnityEngine;

/// <summary>
/// 根据 PlayerController / PlayerAttack / PlayerHealth 的状态驱动 Animator 参数。
/// 受击使用 Play() 强制入场（绕开转换优先级），
/// 后续流转（如 LaunchHit_Air → LaunchHit_Ground）由 Animator 内的转换条件驱动。
/// </summary>
public class PlayerAnimator : MonoBehaviour
{
    [SerializeField] private Animator animator;

    [Header("Hit Animation State Names (用于 Play() 强制入场)")]
    [SerializeField] private string lightHitStateName = "LightHit";
    [SerializeField] private string heavyHitStateName = "HeavyHit";
    [SerializeField] private string launchHitStateName = "LaunchHit";

    private PlayerController _controller;
    private PlayerAttack _attack;
    private PlayerHealth _health;

    private bool _isInHurtState;
    private float _hurtGroundCheckDelay;

    /// <summary>受击入场后延迟多久才开始更新 isGrounded，给物理弹离地面的时间。</summary>
    private const float HurtGroundCheckDelay = 0.1f;

    private static readonly int HashSpeed = Animator.StringToHash("speed");
    private static readonly int HashVelocityY = Animator.StringToHash("velocityY");
    private static readonly int HashIsGrounded = Animator.StringToHash("isGrounded");
    private static readonly int HashJumpTrigger = Animator.StringToHash("jumpTrigger");
    private static readonly int HashAttackTrigger = Animator.StringToHash("attackTrigger");
    private static readonly int HashIsAttacking = Animator.StringToHash("isAttacking");
    private static readonly int HashAttackMode = Animator.StringToHash("attackMode");
    private static readonly int HashGroundComboStep = Animator.StringToHash("groundComboStep");
    private static readonly int HashAirComboStep = Animator.StringToHash("airComboStep");
    private static readonly int HashIsHurt = Animator.StringToHash("isHurt");
    private static readonly int HashHurtType = Animator.StringToHash("hurtType");
    private static readonly int HashIsDead = Animator.StringToHash("isDead");
    private static readonly int HashHealTrigger = Animator.StringToHash("healTrigger");

    private void Awake()
    {
        _controller = GetComponent<PlayerController>();
        _attack = GetComponent<PlayerAttack>();
        _health = GetComponent<PlayerHealth>();
    }

    private void OnEnable()
    {
        if (_controller != null)
            _controller.OnJumped += HandleJumped;
        if (_attack != null)
        {
            _attack.OnAttackStarted += HandleAttackStarted;
            _attack.OnAttackEnded += HandleAttackEnded;
        }
        if (_health != null)
        {
            _health.OnLightHit += HandleLightHit;
            _health.OnHeavyHit += HandleHeavyHit;
            _health.OnLaunchHit += HandleLaunchHit;
            _health.OnDied += HandleDied;
            _health.OnHealed += HandleHealed;
        }
    }

    private void OnDisable()
    {
        if (_controller != null)
            _controller.OnJumped -= HandleJumped;
        if (_attack != null)
        {
            _attack.OnAttackStarted -= HandleAttackStarted;
            _attack.OnAttackEnded -= HandleAttackEnded;
        }
        if (_health != null)
        {
            _health.OnLightHit -= HandleLightHit;
            _health.OnHeavyHit -= HandleHeavyHit;
            _health.OnLaunchHit -= HandleLaunchHit;
            _health.OnDied -= HandleDied;
            _health.OnHealed -= HandleHealed;
        }
    }

    private void HandleJumped()
    {
        if (animator != null)
            animator.SetTrigger(HashJumpTrigger);
    }

    private void HandleAttackStarted()
    {
        if (animator == null || _attack == null) return;

        if (_controller != null)
            animator.SetBool(HashIsGrounded, _controller.IsGroundedNow());

        animator.SetInteger(HashAttackMode, _attack.CurrentAttackModeInt);
        animator.SetInteger(HashGroundComboStep, _attack.CurrentGroundComboIndex);
        animator.SetInteger(HashAirComboStep, _attack.CurrentAirComboIndex);
        animator.SetBool(HashIsAttacking, true);
        animator.SetTrigger(HashAttackTrigger);
    }

    private void HandleAttackEnded()
    {
        if (animator == null) return;

        animator.SetBool(HashIsAttacking, false);
    }

    // ── 受击：Play() 强制入场 + 设置参数供 Animator 内部流转 ──

    private void HandleLightHit()
    {
        if (animator == null) return;

        // Light 不设 isHurt，播完自然回到正常状态树
        animator.Play(lightHitStateName, 0, 0f);
    }

    private void HandleHeavyHit()
    {
        if (animator == null) return;

        _isInHurtState = true;
        _hurtGroundCheckDelay = HurtGroundCheckDelay;
        animator.SetBool(HashIsHurt, true);
        animator.SetBool(HashIsGrounded, false);
        animator.SetInteger(HashHurtType, 1);
        animator.Play(heavyHitStateName, 0, 0f);
    }

    private void HandleLaunchHit()
    {
        if (animator == null) return;

        _isInHurtState = true;
        _hurtGroundCheckDelay = HurtGroundCheckDelay;
        animator.SetBool(HashIsHurt, true);
        animator.SetBool(HashIsGrounded, false);
        animator.SetInteger(HashHurtType, 2);
        animator.Play(launchHitStateName, 0, 0f);
    }

    private void HandleDied()
    {
        if (animator == null) return;

        _isInHurtState = false;
        animator.SetBool(HashIsHurt, false);
        animator.SetBool(HashIsDead, true);
    }

    private void HandleHealed(HealContext ctx)
    {
        if (animator == null) return;
        animator.SetTrigger(HashHealTrigger);
    }

    private void Update()
    {
        if (animator == null || _controller == null) return;

        // 死亡后只继续更新 isGrounded，供 AnyState → Death 转换使用
        if (_health != null && _health.IsDead)
        {
            animator.SetBool(HashIsGrounded, _controller.IsGroundedNow());
            return;
        }

        bool isAttacking = _attack != null && _attack.IsAttacking;

        if (_isInHurtState)
        {
            // 入场后短暂延迟，等物理把玩家弹离地面再开始更新 isGrounded，
            // 否则 LaunchHit → LaunchHit_Ground 会在起飞前就触发。
            if (_hurtGroundCheckDelay > 0f)
            {
                _hurtGroundCheckDelay -= Time.deltaTime;
            }
            else
            {
                animator.SetBool(HashIsGrounded, _controller.IsGroundedNow());
            }

            // 延迟过后，落地且水平速度接近零 → 解除受击状态
            if (_hurtGroundCheckDelay <= 0f
                && _controller.IsGroundedNow()
                && Mathf.Abs(_controller.GetVelocity().x) < 0.1f)
            {
                _isInHurtState = false;
                animator.SetBool(HashIsHurt, false);
                animator.SetInteger(HashHurtType, 0);
            }
        }
        else if (!isAttacking)
        {
            // 正常状态：更新全部运动参数
            Vector2 vel = _controller.GetVelocity();
            animator.SetFloat(HashSpeed, Mathf.Abs(vel.x));
            animator.SetFloat(HashVelocityY, vel.y);
            animator.SetBool(HashIsGrounded, _controller.IsGroundedNow());
        }
    }
}
