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

        Vector2 vel = _controller.GetVelocity();

        animator.SetFloat(HashSpeed, Mathf.Abs(vel.x));
        animator.SetFloat(HashVelocityY, vel.y);
        animator.SetBool(HashIsGrounded, _controller.IsGroundedNow());
    }
}
