using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 摄像头视角焦点。
/// 跟随玩家，但根据移动方向自动前置偏移，并支持手动拖动视野。
/// ProxyVCam 的 Follow 目标应设为本对象，而非直接跟随 Player。
///
/// 链路: Player → CameraFocus(偏移) → ProxyVCam(Confiner钳制) → CameraProxy → MainCamera
/// </summary>
public class CameraFocus : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] private Transform player;
    [SerializeField] private PlayerController playerController;

    [Header("Move Lead (Auto)")]
    [Tooltip("移动方向前置的最大水平偏移距离")]
    [SerializeField] private float leadOffsetX = 2.0f;
    [Tooltip("前置偏移的过渡速度")]
    [SerializeField] private float leadSmooth = 5.0f;
    [Tooltip("水平速度低于此值时视为静止，前置偏移回归中心")]
    [SerializeField] private float moveDeadzone = 0.3f;

    [Header("Look (Manual)")]
    [Tooltip("手动拖动的最大偏移距离")]
    [SerializeField] private float lookOffsetMax = 3.0f;
    [Tooltip("持续按住多久后开始拖动视野（秒）")]
    [SerializeField] private float lookHoldThreshold = 1.0f;
    [Tooltip("手动拖动偏移的过渡速度")]
    [SerializeField] private float lookSmooth = 4.0f;
    [Tooltip("松开后回归的过渡速度")]
    [SerializeField] private float lookReturnSmooth = 6.0f;

    private PlayerInputActions _inputActions;

    // Move lead
    private float _currentLeadX;
    private float _targetLeadX;

    // Look
    private Vector2 _lookInput;
    private float _lookHoldTimer;
    private Vector2 _currentLookOffset;
    private bool _isLooking;

    private void Awake()
    {
        _inputActions = new PlayerInputActions();
    }

    private void OnEnable()
    {
        _inputActions.Enable();
    }

    private void OnDisable()
    {
        _inputActions.Disable();
    }

    private void LateUpdate()
    {
        if (player == null) return;

        UpdateMoveLead();
        UpdateLookOffset();

        Vector3 basePos = player.position;
        Vector3 finalOffset = new Vector3(_currentLeadX + _currentLookOffset.x, _currentLookOffset.y, 0f);
        transform.position = basePos + finalOffset;
    }

    /// <summary>
    /// 根据玩家水平移动输入自动计算移动方向前置偏移。
    /// 有输入时向输入方向前置，无输入时回归中心。
    /// 使用输入而非速度，避免攻击/击退等系统清空速度导致摄像头抖动。
    /// </summary>
    private void UpdateMoveLead()
    {
        if (playerController == null) return;

        float input = playerController.MoveInputX;

        if (Mathf.Abs(input) > moveDeadzone)
        {
            // 有移动输入：前置到输入方向
            _targetLeadX = Mathf.Sign(input) * leadOffsetX;
        }
        else
        {
            // 无输入：回归中心
            _targetLeadX = 0f;
        }

        _currentLeadX = Mathf.MoveTowards(
            _currentLeadX,
            _targetLeadX,
            leadSmooth * Time.deltaTime
        );
    }

    /// <summary>
    /// 手动视野拖动：读取 Look 输入，持续按住超过阈值后产生偏移。
    /// </summary>
    private void UpdateLookOffset()
    {
        _lookInput = _inputActions.Player.Look.ReadValue<Vector2>();
        bool hasInput = _lookInput.sqrMagnitude > 0.1f;

        if (hasInput)
        {
            _lookHoldTimer += Time.deltaTime;

            if (_lookHoldTimer >= lookHoldThreshold)
            {
                _isLooking = true;
                Vector2 targetOffset = _lookInput.normalized * lookOffsetMax;
                _currentLookOffset = Vector2.MoveTowards(
                    _currentLookOffset,
                    targetOffset,
                    lookSmooth * Time.deltaTime
                );
            }
        }
        else
        {
            _lookHoldTimer = 0f;

            if (_isLooking || _currentLookOffset.sqrMagnitude > 0.001f)
            {
                _currentLookOffset = Vector2.MoveTowards(
                    _currentLookOffset,
                    Vector2.zero,
                    lookReturnSmooth * Time.deltaTime
                );

                if (_currentLookOffset.sqrMagnitude <= 0.001f)
                {
                    _currentLookOffset = Vector2.zero;
                    _isLooking = false;
                }
            }
        }
    }
}
