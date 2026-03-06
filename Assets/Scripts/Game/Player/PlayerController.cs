using UnityEngine;
using UnityEngine.InputSystem;
using VContainer;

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
    private PlayerInputActions _inputActions;
    private PlayerStateService _playerState;

    private float _moveInput;
    private float _coyoteCounter;
    private float _jumpBufferCounter;

    private bool _isFacingRight = true;
    private bool _jumpHeld;
    private bool _jumpCutApplied;
    private bool _moveLocked;

    // 新增：本次离地后是否已经使用过二段跳
    private bool _hasUsedDoubleJump;

    public bool IsFacingRight => _isFacingRight;

    private float _moveSpeedMultiplier = 1f;
    public void SetMoveSpeedMultiplier(float value) => _moveSpeedMultiplier = value;

    [Inject]
    public void Construct(PlayerStateService playerState)
    {
        _playerState = playerState;
    }

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _inputActions = new PlayerInputActions();
        //_playerState.UnlockDoubleJump();//开启二段跳
    }

    private void OnEnable()
    {
        _inputActions.Enable();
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
        }
        else
        {
            Vector2 move = _inputActions.Player.Move.ReadValue<Vector2>();
            _moveInput = move.x;
        }

        HandleTimers();
        HandleFlip();
        HandleJump();
        HandleJumpCut();
    }

    private void FixedUpdate()
    {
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

        float newSpeed = Mathf.MoveTowards(
            currentSpeed,
            targetSpeed,
            accelRate * Time.fixedDeltaTime
        );

        _rb.linearVelocity = new Vector2(newSpeed, _rb.linearVelocity.y);
    }

    private void HandleTimers()
    {
        if (IsGrounded())
        {
            _coyoteCounter = coyoteTime;
            _jumpCutApplied = false;

            // 一旦落地，重置二段跳使用状态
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
        if (_moveLocked) return;
        if (_jumpBufferCounter <= 0f) return;

        // 1. 地面跳 / 土狼跳：保持你原本逻辑
        if (_coyoteCounter > 0f)
        {
            PerformJump();

            _jumpBufferCounter = 0f;
            _coyoteCounter = 0f;
            return;
        }

        // 2. 二段跳：必须已解锁、未用过、当前不在地面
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
    }

    private void HandleJumpCut()
    {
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

    private bool IsGrounded()
    {
        return Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer);
    }

    private void OnDrawGizmosSelected()
    {
        if (groundCheck == null) return;

        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
    }

    public void SetMoveLocked(bool locked)
    {
        _moveLocked = locked;
    }

    public void ApplyKnockback(Vector2 force)
    {
        _rb.linearVelocity = force;
    }
}