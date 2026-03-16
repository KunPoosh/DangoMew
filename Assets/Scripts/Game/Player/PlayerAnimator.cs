using UnityEngine;

/// <summary>
/// 根据 PlayerController 的运动状态驱动 Animator 参数，
/// 由 Animator Controller 的转换条件决定播放哪个动画。
/// </summary>
public class PlayerAnimator : MonoBehaviour
{
    [SerializeField] private Animator animator;

    private PlayerController _controller;

    private static readonly int HashSpeed = Animator.StringToHash("speed");
    private static readonly int HashVelocityY = Animator.StringToHash("velocityY");
    private static readonly int HashIsGrounded = Animator.StringToHash("isGrounded");
    private static readonly int HashJumpTrigger = Animator.StringToHash("jumpTrigger");

    private void Awake()
    {
        _controller = GetComponent<PlayerController>();
    }

    private void OnEnable()
    {
        if (_controller != null)
            _controller.OnJumped += HandleJumped;
    }

    private void OnDisable()
    {
        if (_controller != null)
            _controller.OnJumped -= HandleJumped;
    }

    private void HandleJumped()
    {
        if (animator != null)
            animator.SetTrigger(HashJumpTrigger);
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
