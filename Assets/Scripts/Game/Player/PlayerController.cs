using UnityEngine;
using UnityEngine.InputSystem;
using VContainer;

/// <summary>
/// 玩家移动控制器。
/// 负责读取输入、移动、跳跃、二段跳、翻面，以及受击时的短暂移动锁定。
/// </summary>
public class PlayerController : MonoBehaviour
{
    [Header("Move")]
    [SerializeField] private float moveSpeed = 7f;
    [SerializeField] private float groundAcceleration = 60f;
    [SerializeField] private float groundDeceleration = 80f;
    [SerializeField] private float airAcceleration = 40f;
    [SerializeField] private float airDeceleration = 30f;

    [Header("Jump")]
    [SerializeField] private float jumpForce = 20f;
    [SerializeField] private float coyoteTime = 0.12f;
    [SerializeField] private float jumpBufferTime = 0.12f;
    [SerializeField] private float jumpCutMultiplier = 0.5f;

    [Header("Ground Check")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float groundCheckRadius = 0.15f;
    [SerializeField] private LayerMask groundLayer;

    [Header("Visual")]
    [SerializeField] private Transform visualRoot;

    private Rigidbody2D _rb;
    private Collider2D _collider;
    private PlayerInputActions _inputActions;
    private PlayerStateService _playerState;

    private float _moveInput;
    private float _moveInputY;
    private float _coyoteCounter;
    private float _jumpBufferCounter;

    private bool _isFacingRight = true;
    private bool _jumpHeld;
    private bool _jumpCutApplied;
    private bool _moveLocked;
    private bool _facingLocked;
    private bool _jumpExecutionLocked;

    // 记录“这一轮离地之后，是否已经使用过二段跳”。
    private bool _hasUsedDoubleJump;

    // 起跳后到确认离地之间的保护标志，防止地面检测延迟导致连跳。
    private bool _isJumping;

    public bool IsFacingRight => _isFacingRight;

    public event System.Action OnJumped;

    private float _moveSpeedMultiplier = 1f;

    /// <summary>
    /// 给外部系统临时修改移动速度倍率。
    /// 例如攻击时减速、蓄力时减速等。
    /// </summary>
    public void SetMoveSpeedMultiplier(float value) => _moveSpeedMultiplier = value;

    [Inject]
    public void Construct(PlayerStateService playerState)
    {
        _playerState = playerState;
    }

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _collider = GetComponent<Collider2D>();
        _inputActions = new PlayerInputActions();

        // 调试用：如果想直接测试二段跳，可以临时解开下面这行。
        // _playerState.UnlockDoubleJump();
    }

    private void OnEnable()
    {
        _inputActions.Enable();

        // performed：动作真正触发时调用。
        // canceled：对应按键松开时调用。
        _inputActions.Player.Jump.performed += OnJumpPerformed;
        _inputActions.Player.Jump.canceled += OnJumpCanceled;
    }

    private void OnDisable()
    {
        _inputActions.Player.Jump.performed -= OnJumpPerformed;
        _inputActions.Player.Jump.canceled -= OnJumpCanceled;
        _inputActions.Disable();
    }

    private void Update()
    {
        if (_moveLocked)
        {
            _moveInput = 0f;
            _moveInputY = 0f;
        }
        else
        {
            Vector2 move = _inputActions.Player.Move.ReadValue<Vector2>();
            _moveInput = move.x;
            _moveInputY = move.y;
        }

        // Update 更适合处理输入、计时器、状态判断。
        HandleTimers();
        HandleFlip();
        HandleJump();
        HandleJumpCut();
    }

    private void FixedUpdate()
    {
        // FixedUpdate 更适合处理 Rigidbody2D 速度。
        HandleMove();
    }

    private void OnJumpPerformed(InputAction.CallbackContext context)
    {
        _jumpHeld = true;
        _jumpBufferCounter = jumpBufferTime;
    }

    private void OnJumpCanceled(InputAction.CallbackContext context)
    {
        _jumpHeld = false;
    }

    private void HandleMove()
    {
        // 目标速度 = 输入方向 * 最大速度 * 当前倍率。
        float targetSpeed = _moveInput * moveSpeed * _moveSpeedMultiplier;
        float currentSpeed = _rb.linearVelocity.x;

        bool isGrounded = IsGrounded();

        float accelRate;

        if (Mathf.Abs(_moveInput) > 0.01f)
        {
            accelRate = isGrounded ? groundAcceleration : airAcceleration;
        }
        else
        {
            accelRate = isGrounded ? groundDeceleration : airDeceleration;
        }

        // MoveTowards 会以固定速率逼近目标值，做出“有加速度”的感觉。
        float newSpeed = Mathf.MoveTowards(
            currentSpeed,
            targetSpeed,
            accelRate * Time.fixedDeltaTime
        );

        _rb.linearVelocity = new Vector2(newSpeed, _rb.linearVelocity.y);
    }

    private void HandleTimers()
    {
        bool rawGrounded = IsGrounded();

        // 起跳保护：PerformJump 后物理位置可能还没更新，
        // IsGrounded 仍为 true，需要等确认离地后才解除保护。
        if (_isJumping)
        {
            if (!rawGrounded)
                _isJumping = false;
        }

        bool grounded = rawGrounded && !_isJumping;

        if (grounded)
        {
            _coyoteCounter = coyoteTime;
            _jumpCutApplied = false;
            _hasUsedDoubleJump = false;
        }
        else
        {
            _coyoteCounter -= Time.deltaTime;
        }

        _jumpBufferCounter -= Time.deltaTime;
    }

    private void HandleJump()
    {
        if (_moveLocked)
            return;

        if (_jumpExecutionLocked)
            return;

        if (_jumpBufferCounter <= 0f)
            return;

        if (_moveInputY < -0.5f && TryDropThroughPlatform())
        {
            _jumpBufferCounter = 0f;
            return;
        }

        // 1. 地面跳 / 狼跳（Coyote Time）。
        // 玩家离地后短时间内仍可起跳，让操作更宽容。
        if (_coyoteCounter > 0f)
        {
            PerformJump();

            _jumpBufferCounter = 0f;
            _coyoteCounter = 0f;
            return;
        }

        // 2. 二段跳：已解锁、尚未使用、且当前不在地面。
        if (CanDoubleJump())
        {
            PerformJump();

            _jumpBufferCounter = 0f;
            _hasUsedDoubleJump = true;
            return;
        }
    }

    private bool CanDoubleJump()
    {
        if (_playerState == null) return false;
        if (!_playerState.HasDoubleJump) return false;
        if (_hasUsedDoubleJump) return false;
        if (IsGrounded()) return false;

        return true;
    }

    private void PerformJump()
    {
        _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, jumpForce);
        _jumpCutApplied = false;
        _isJumping = true;
        OnJumped?.Invoke();
    }

    private void HandleJumpCut()
    {
        // Jump Cut：
        // 玩家提前松开跳跃键，并且角色仍在上升时，立刻削减向上速度。
        // 这样就能实现“短按短跳，长按高跳”。
        if (!_jumpHeld && !_jumpCutApplied && _rb.linearVelocity.y > 0f)
        {
            _rb.linearVelocity = new Vector2(
                _rb.linearVelocity.x,
                _rb.linearVelocity.y * jumpCutMultiplier
            );

            _jumpCutApplied = true;
        }
    }

    private void HandleFlip()
    {
        if (_facingLocked)
            return;

        if (_moveInput > 0f && !_isFacingRight)
        {
            Flip(true);
        }
        else if (_moveInput < 0f && _isFacingRight)
        {
            Flip(false);
        }
    }

    private void Flip(bool faceRight)
    {
        _isFacingRight = faceRight;

        Transform target = visualRoot != null ? visualRoot : transform;

        Vector3 scale = target.localScale;
        scale.x = Mathf.Abs(scale.x) * (_isFacingRight ? 1f : -1f);
        target.localScale = scale;
    }

    private bool TryDropThroughPlatform()
    {
        var hits = Physics2D.OverlapCircleAll(groundCheck.position, groundCheckRadius, groundLayer);
        foreach (var hit in hits)
        {
            var platform = hit.GetComponent<OneWayPlatform>();
            if (platform != null)
            {
                platform.DropThrough(_collider);
                return true;
            }
        }
        return false;
    }

    private bool IsGrounded()
    {
        // OverlapCircle 会检查一个圆形范围内是否碰到了指定 Layer。
        return Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer);
    }

    private void OnDrawGizmosSelected()
    {
        if (groundCheck == null)
            return;

        // 在 Scene 视图里画出地面检测范围，方便调参。
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
    }

    public void SetMoveLocked(bool locked)
    {
        _moveLocked = locked;
    }

    public void SetFacingLocked(bool locked)
    {
        _facingLocked = locked;
    }

    public void SetJumpExecutionLocked(bool locked)
    {
        _jumpExecutionLocked = locked;
    }

    public bool IsGroundedNow()
    {
        return IsGrounded() && !_isJumping;
    }

    public Vector2 GetVelocity()
    {
        return _rb != null ? _rb.linearVelocity : Vector2.zero;
    }

    public void SetVelocity(Vector2 velocity)
    {
        if (_rb == null)
            return;

        _rb.linearVelocity = velocity;
    }

    public float GetGravityScale()
    {
        return _rb != null ? _rb.gravityScale : 0f;
    }

    public void SetGravityScale(float value)
    {
        if (_rb == null)
            return;

        _rb.gravityScale = value;
    }

    public void ApplyKnockback(Vector2 force)
    {
        // 直接覆盖速度，得到明确、稳定的击退反馈。
        _rb.linearVelocity = force;
    }
}
