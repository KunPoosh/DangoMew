using UnityEngine;

/// <summary>
/// 根据 PlayerController / PlayerAttack 的状态驱动 Animator 参数，
/// 由 Animator Controller 的转换条件决定播放哪个动画。
/// </summary>
public class PlayerAnimator : MonoBehaviour
{
    [SerializeField] private Animator animator;

    private PlayerController _controller;
    private PlayerAttack _attack;

    private static readonly int HashSpeed = Animator.StringToHash("speed");
    private static readonly int HashVelocityY = Animator.StringToHash("velocityY");
    private static readonly int HashIsGrounded = Animator.StringToHash("isGrounded");
    private static readonly int HashJumpTrigger = Animator.StringToHash("jumpTrigger");
    private static readonly int HashAttackTrigger = Animator.StringToHash("attackTrigger");
    private static readonly int HashIsAttacking = Animator.StringToHash("isAttacking");
    private static readonly int HashAttackMode = Animator.StringToHash("attackMode");
    private static readonly int HashGroundComboStep = Animator.StringToHash("groundComboStep");
    private static readonly int HashAirComboStep = Animator.StringToHash("airComboStep");

    private void Awake()
    {
        _controller = GetComponent<PlayerController>();
        _attack = GetComponent<PlayerAttack>();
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
    }

    private void HandleJumped()
    {
        if (animator != null)
            animator.SetTrigger(HashJumpTrigger);
    }

    private void HandleAttackStarted()
    {
        if (animator == null || _attack == null) return;

        // 冻结 isGrounded 之前，先强制刷新到当前真实值，
        // 避免脚本执行顺序导致 isGrounded 停留在上一帧的旧值。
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

    private void Update()
    {
        if (animator == null || _controller == null) return;

        // 攻击进行中时冻结所有运动参数（speed / velocityY / isGrounded），
        // 防止被锁定的微小速度值触发 Animator 的非攻击状态转换，
        // 导致攻击动画被混合打断或变形。
        bool isAttacking = _attack != null && _attack.IsAttacking;
        if (!isAttacking)
        {
            Vector2 vel = _controller.GetVelocity();
            animator.SetFloat(HashSpeed, Mathf.Abs(vel.x));
            animator.SetFloat(HashVelocityY, vel.y);
            animator.SetBool(HashIsGrounded, _controller.IsGroundedNow());
        }
    }
}
