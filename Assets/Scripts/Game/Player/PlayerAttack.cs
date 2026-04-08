using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using VContainer;

/// <summary>攻击音效事件参数。</summary>
public struct AttackSFXEventArgs
{
    /// <summary>攻击模式：0=地面，1=空中。</summary>
    public int attackMode;
    /// <summary>当前连段索引（从0开始）。</summary>
    public int comboIndex;
    /// <summary>攻击类型（Slash/Thrust/Blunt）。</summary>
    public HitType hitType;
}

/// <summary>
/// 玩家攻击控制器。
/// 负责监听攻击输入、处理地面/空中攻击缓冲、连段推进和命中判定。
/// 伤害计算：PlayerStateService 基础属性 × 招式百分比。
/// </summary>
public class PlayerAttack : MonoBehaviour
{
    private enum AttackMode
    {
        Ground,
        Air
    }

    [Header("Attack")]
    [SerializeField] private Transform attackPoint;
    [SerializeField] private AttackStepData[] comboSteps;
    [SerializeField] private AirAttackStepData[] airComboSteps;
    [SerializeField] private LayerMask enemyLayer;

    [Header("Timing")]
    [SerializeField] private float attackBufferTime = 0.12f;

    [Header("Air Attack Movement")]
    [SerializeField] private float airAttackVelocityLockMultiplier = 0.05f;
    [SerializeField] private float airAttackVelocityRestoreMultiplier = 0.8f;

    [Header("Facing")]
    [SerializeField] private PlayerController playerController;

    [Header("Hit Position")]
    [SerializeField] private float hitPositionRandomOffset = 0.1f;

    [Header("Debug")]
    [SerializeField] private float debugAttackFlashTime = 0.1f;
    [SerializeField] private SpriteRenderer attackDebugSprite;
    [SerializeField] private bool drawAllComboStepGizmos = true;
    [SerializeField] private int gizmoPreviewStepIndex;
    [SerializeField] private Color debugHitColor = new(0.3f, 1f, 0.4f, 0.45f);
    [SerializeField] private Color debugMissColor = new(1f, 0.9f, 0.2f, 0.35f);

    /// <summary>攻击音效触发时广播，由同对象的PlayerAudioController监听。</summary>
    public event Action<AttackSFXEventArgs> OnAttackSFXTriggered;

    public event Action OnAttackStarted;
    public event Action OnAttackEnded;

    /// <summary>
    /// 外部强制中断当前攻击（受击打断用）。
    /// 停止攻击协程，重置状态，解锁移动限制。
    /// </summary>
    public void ForceInterruptAttack()
    {
        if (!_isAttacking) return;

        StopAllCoroutines();

        // 空中攻击序列中需要恢复物理状态
        if (_airAttackSequenceActive)
        {
            if (playerController != null)
            {
                playerController.SetVelocity(_cachedAirAttackVelocity * airAttackVelocityRestoreMultiplier);
                playerController.SetGravityScale(_cachedAirAttackGravityScale);
            }
            _airAttackSequenceActive = false;
            _currentAirComboIndex = 0;
            _cachedAirAttackGravityScale = 0f;
        }

        UnlockAttackRestrictions();
        _isAttacking = false;
        _queueNextAttack = false;
        _currentComboIndex = 0;
        _groundComboActive = false;
        _currentAttackMode = AttackMode.Ground;
        _attackBufferCounter = 0f;

        OnAttackEnded?.Invoke();
    }

    /// <summary>
    /// 锁定/解锁攻击输入（受击硬直期间禁止发起新攻击）。
    /// </summary>
    public void SetAttackLocked(bool locked)
    {
        _attackLocked = locked;
        if (locked)
            _attackBufferCounter = 0f;
    }

    public bool IsAttacking => _isAttacking;
    public int CurrentAttackModeInt => (int)_currentAttackMode;
    public int CurrentGroundComboIndex => _currentComboIndex;
    public int CurrentAirComboIndex => _currentAirComboIndex;

    /// <summary>
    /// 地面攻击序列正在进行中（从第一段开始到整个连段结束）。
    /// 为 true 期间禁止触发空中攻击，防止走出平台边缘时攻击模式混乱。
    /// </summary>
    private bool _groundComboActive;

    private PlayerStateService _playerState;
    private PlayerInputActions _inputActions;
    private bool _isAttacking;
    private bool _queueNextAttack;
    private bool _airAttackSequenceActive;
    private bool _hasUsedAirAttackThisAirborne;
    private int _currentComboIndex;
    private int _currentAirComboIndex;
    private float _debugAttackUntil;
    private float _attackBufferCounter;
    private AttackMode _currentAttackMode = AttackMode.Ground;
    private Vector2 _cachedAirAttackVelocity;
    private float _cachedAirAttackGravityScale;
    private bool _attackLocked;
    private static readonly HashSet<IDamageable> _hitCache = new();

    [Inject]
    public void Construct(PlayerStateService playerState)
    {
        _playerState = playerState;
    }

    private void Awake()
    {
        _inputActions = new PlayerInputActions();
    }

    private void OnEnable()
    {
        _inputActions.Enable();
        _inputActions.Player.Attack.performed += OnAttackPerformed;
    }

    private void OnDisable()
    {
        _inputActions.Player.Attack.performed -= OnAttackPerformed;
        _inputActions.Disable();
    }

    private void OnAttackPerformed(InputAction.CallbackContext context)
    {
        _attackBufferCounter = attackBufferTime;
    }

    private void Update()
    {
        UpdateAirAttackAvailability();

        if (_attackBufferCounter > 0f)
        {
            _attackBufferCounter -= Time.deltaTime;
        }

        if (_isAttacking)
            return;

        if (_attackLocked)
            return;

        if (_attackBufferCounter <= 0f)
            return;

        // 鼠标在 UI 的 Raycast Target 上时不消费攻击缓冲
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

        if (ShouldStartAirAttack())
        {
            _attackBufferCounter = 0f;
            StartCoroutine(AirAttackRoutine(_currentAirComboIndex));
            return;
        }

        if (!ShouldStartGroundAttack())
            return;

        _attackBufferCounter = 0f;
        StartCoroutine(GroundAttackRoutine(_currentComboIndex));
    }

    private void UpdateAirAttackAvailability()
    {
        if (playerController == null)
            return;

        if (_airAttackSequenceActive || _isAttacking)
            return;

        if (!playerController.IsGroundedNow())
            return;

        _hasUsedAirAttackThisAirborne = false;
        _airAttackSequenceActive = false;
        _currentAirComboIndex = 0;
        _cachedAirAttackVelocity = Vector2.zero;
    }

    private bool ShouldStartGroundAttack()
    {
        if (playerController != null && !playerController.IsGroundedNow())
            return false;

        return HasValidGroundCombo();
    }

    private bool ShouldStartAirAttack()
    {
        if (playerController == null)
            return false;

        if (playerController.IsGroundedNow())
            return false;

        // 地面连段进行中，禁止切换到空中攻击
        if (_groundComboActive)
            return false;

        if (_hasUsedAirAttackThisAirborne && !_airAttackSequenceActive)
            return false;

        return HasValidAirCombo();
    }

    private IEnumerator GroundAttackRoutine(int comboIndex)
    {
        AttackStepData step = GetGroundStep(comboIndex);
        if (step == null)
        {
            ResetGroundComboState();
            yield break;
        }

        _isAttacking = true;
        _groundComboActive = true;
        _currentAttackMode = AttackMode.Ground;
        _queueNextAttack = false;
        OnAttackStarted?.Invoke();

        if (playerController != null)
        {
            playerController.SetMoveSpeedMultiplier(step.moveMultiplier);
            playerController.SetFacingLocked(true);
            playerController.SetJumpExecutionLocked(true);
        }

        float elapsed = 0f;
        float totalDuration = Mathf.Max(step.TotalDuration, 0.01f);
        float hitTime = Mathf.Clamp(step.startup, 0f, totalDuration);
        float sfxTime = step.sfxTriggerTime >= 0f ? Mathf.Clamp(step.sfxTriggerTime, 0f, totalDuration) : -1f;
        float windowOpenTime = Mathf.Clamp(step.comboWindowOpenTime, 0f, totalDuration);
        float windowCloseTime = Mathf.Clamp(step.comboWindowCloseTime, windowOpenTime, totalDuration);
        bool hitTriggered = false;
        bool sfxTriggered = sfxTime < 0f; // -1表示不触发，直接标记为已完成
        bool lungeTriggered = false;

        while (elapsed < totalDuration)
        {
            if (!sfxTriggered && elapsed >= sfxTime)
            {
                OnAttackSFXTriggered?.Invoke(new AttackSFXEventArgs
                {
                    attackMode = (int)AttackMode.Ground,
                    comboIndex = comboIndex,
                    hitType = step.hitType
                });
                sfxTriggered = true;
            }

            if (!lungeTriggered && step.lungeSpeed > 0f && elapsed >= step.lungeTime)
            {
                ApplyGroundLunge(step.lungeSpeed);
                lungeTriggered = true;
            }

            if (!hitTriggered && elapsed >= hitTime)
            {
                DoGroundAttackHit(step);
                hitTriggered = true;
            }

            if (!_queueNextAttack &&
                comboIndex < comboSteps.Length - 1 &&
                elapsed >= windowOpenTime &&
                elapsed <= windowCloseTime &&
                _attackBufferCounter > 0f)
            {
                _queueNextAttack = true;
                _attackBufferCounter = 0f;
            }

            elapsed += Time.deltaTime;
            yield return null;
        }

        if (!hitTriggered)
        {
            DoGroundAttackHit(step);
        }

        UnlockAttackRestrictions();

        _isAttacking = false;

        if (_queueNextAttack && comboIndex < comboSteps.Length - 1)
        {
            _currentComboIndex = comboIndex + 1;
            StartCoroutine(GroundAttackRoutine(_currentComboIndex));
            yield break;
        }

        OnAttackEnded?.Invoke();
        ResetGroundComboState();
    }

    private IEnumerator AirAttackRoutine(int comboIndex)
    {
        AirAttackStepData step = GetAirStep(comboIndex);
        if (step == null)
        {
                EndAirAttackSequence();
            yield break;
        }

        bool isFirstAirStep = !_airAttackSequenceActive;
        if (isFirstAirStep)
        {
            _airAttackSequenceActive = true;
            _hasUsedAirAttackThisAirborne = true;
            _cachedAirAttackVelocity = playerController != null ? playerController.GetVelocity() : Vector2.zero;
            _cachedAirAttackGravityScale = playerController != null ? playerController.GetGravityScale() : 0f;
        }

        _isAttacking = true;
        _currentAttackMode = AttackMode.Air;
        _queueNextAttack = false;
        OnAttackStarted?.Invoke();

        if (playerController != null)
        {
            playerController.SetMoveSpeedMultiplier(0f);
            playerController.SetFacingLocked(true);
            playerController.SetJumpExecutionLocked(true);
            playerController.SetGravityScale(0f);
            ApplyAirAttackLockedVelocity();
        }

        float elapsed = 0f;
        float totalDuration = Mathf.Max(step.TotalDuration, 0.01f);
        float hitTime = Mathf.Clamp(step.startup, 0f, totalDuration);
        float sfxTime = step.sfxTriggerTime >= 0f ? Mathf.Clamp(step.sfxTriggerTime, 0f, totalDuration) : -1f;
        float windowOpenTime = Mathf.Clamp(step.comboWindowOpenTime, 0f, totalDuration);
        float windowCloseTime = Mathf.Clamp(step.comboWindowCloseTime, windowOpenTime, totalDuration);
        bool hitTriggered = false;
        bool sfxTriggered = sfxTime < 0f;
        bool lungeTriggered = false;

        while (elapsed < totalDuration)
        {
            if (!sfxTriggered && elapsed >= sfxTime)
            {
                OnAttackSFXTriggered?.Invoke(new AttackSFXEventArgs
                {
                    attackMode = (int)AttackMode.Air,
                    comboIndex = comboIndex,
                    hitType = step.hitType
                });
                sfxTriggered = true;
            }

            if (!lungeTriggered && step.lungeSpeed > 0f && elapsed >= step.lungeTime)
            {
                ApplyAirLunge(step.lungeSpeed);
                lungeTriggered = true;
            }

            if (!hitTriggered && elapsed >= hitTime)
            {
                DoAirAttackHit(step);
                hitTriggered = true;
            }

            if (playerController != null && !lungeTriggered)
            {
                ApplyAirAttackLockedVelocity();
            }

            if (!_queueNextAttack &&
                comboIndex < airComboSteps.Length - 1 &&
                elapsed >= windowOpenTime &&
                elapsed <= windowCloseTime &&
                _attackBufferCounter > 0f)
            {
                _queueNextAttack = true;
                _attackBufferCounter = 0f;
            }

            elapsed += Time.deltaTime;
            yield return null;
        }

        if (!hitTriggered)
        {
            DoAirAttackHit(step);
        }

        UnlockAttackRestrictions();
        _isAttacking = false;

        if (_queueNextAttack && comboIndex < airComboSteps.Length - 1)
        {
            _currentAirComboIndex = comboIndex + 1;
            StartCoroutine(AirAttackRoutine(_currentAirComboIndex));
            yield break;
        }

        OnAttackEnded?.Invoke();
        EndAirAttackSequence();
    }

    private void ApplyAirAttackLockedVelocity()
    {
        if (playerController == null)
            return;

        playerController.SetVelocity(_cachedAirAttackVelocity * airAttackVelocityLockMultiplier);
    }

    private void RestoreAirAttackVelocity()
    {
        if (playerController == null)
            return;

        playerController.SetVelocity(_cachedAirAttackVelocity * airAttackVelocityRestoreMultiplier);
        playerController.SetGravityScale(_cachedAirAttackGravityScale);
    }

    private void EndAirAttackSequence()
    {
        UnlockAttackRestrictions();
        RestoreAirAttackVelocity();
        _airAttackSequenceActive = false;
        _currentAirComboIndex = 0;
        _currentAttackMode = AttackMode.Ground;
        _cachedAirAttackGravityScale = 0f;
    }

    private void ApplyGroundLunge(float speed)
    {
        if (playerController == null) return;

        float dir = GetFacingDirection();
        Vector2 vel = playerController.GetVelocity();
        playerController.SetVelocity(new Vector2(speed * dir, vel.y));
    }

    private void ApplyAirLunge(float speed)
    {
        if (playerController == null) return;

        float dir = GetFacingDirection();
        Vector2 vel = playerController.GetVelocity();
        playerController.SetVelocity(new Vector2(speed * dir, vel.y));
    }

    private void DoGroundAttackHit(AttackStepData step)
    {
        Vector2 center = GetGroundAttackCenter(step);

        _debugAttackUntil = Time.time + debugAttackFlashTime;

        Vector2 hitDirection = playerController != null && playerController.IsFacingRight
            ? Vector2.right
            : Vector2.left;

        int finalDamage = ComputeDamage(step.attackPercent);
        float finalPoise = ComputePoiseDamage(step.poiseDamagePercent);
        float finalImpact = ComputeImpact(step.impactPercent);

        Collider2D[] hits = Physics2D.OverlapBoxAll(center, step.attackSize, 0f, enemyLayer);
        bool hasHitTarget = hits.Length > 0;

        ShowAttackDebug(step.attackSize, center, hasHitTarget);

        _hitCache.Clear();
        foreach (var hit in hits)
        {
            IDamageable damageable = hit.GetComponentInParent<IDamageable>();
            if (damageable != null && _hitCache.Add(damageable))
            {
                Vector2 hitPos = CalculateHitPoint(center, step.attackSize, hit);

                HitContext ctx = new HitContext
                {
                    damage = finalDamage,
                    poiseDamage = finalPoise,
                    impact = finalImpact,
                    hitDirection = hitDirection,
                    hitPosition = hitPos,
                    hitType = step.hitType,
                    reaction = HitReaction.None
                };

                damageable.TakeDamage(ctx);
            }
        }
    }

    private void DoAirAttackHit(AirAttackStepData step)
    {
        Vector2 center = GetAirAttackCenter(step);

        _debugAttackUntil = Time.time + debugAttackFlashTime;

        Vector2 hitDirection = playerController != null && playerController.IsFacingRight
            ? Vector2.right
            : Vector2.left;

        int finalDamage = ComputeDamage(step.attackPercent);
        float finalPoise = ComputePoiseDamage(step.poiseDamagePercent);
        float finalImpact = ComputeImpact(step.impactPercent);

        Collider2D[] hits = Physics2D.OverlapBoxAll(center, step.attackSize, 0f, enemyLayer);
        bool hasHitTarget = hits.Length > 0;

        ShowAttackDebug(step.attackSize, center, hasHitTarget);

        _hitCache.Clear();
        foreach (var hit in hits)
        {
            IDamageable damageable = hit.GetComponentInParent<IDamageable>();
            if (damageable != null && _hitCache.Add(damageable))
            {
                Vector2 hitPos = CalculateHitPoint(center, step.attackSize, hit);

                HitContext ctx = new HitContext
                {
                    damage = finalDamage,
                    poiseDamage = finalPoise,
                    impact = finalImpact,
                    hitDirection = hitDirection,
                    hitPosition = hitPos,
                    hitType = step.hitType,
                    reaction = HitReaction.None
                };

                damageable.TakeDamage(ctx);
            }
        }
    }

    private int ComputeDamage(float percent)
    {
        float baseVal = _playerState != null ? _playerState.GetEffectiveStat(StatType.Attack) : 0f;
        return Mathf.Max(1, Mathf.RoundToInt(baseVal * percent));
    }

    private float ComputePoiseDamage(float percent)
    {
        float baseVal = _playerState != null ? _playerState.GetEffectiveStat(StatType.PoiseDamage) : 0f;
        return baseVal * percent;
    }

    private float ComputeImpact(float percent)
    {
        float baseVal = _playerState != null ? _playerState.GetEffectiveStat(StatType.Impact) : 0f;
        return baseVal * percent;
    }

    private void ShowAttackDebug(Vector2 attackSize, Vector2 center, bool hasHitTarget)
    {
        if (attackDebugSprite == null)
            return;

        attackDebugSprite.transform.position = new Vector3(center.x, center.y, attackDebugSprite.transform.position.z);
        attackDebugSprite.transform.localScale = GetDebugSpriteScale(attackSize);
        attackDebugSprite.color = hasHitTarget ? debugHitColor : debugMissColor;
        attackDebugSprite.enabled = true;

        CancelInvoke(nameof(HideAttackDebugSprite));
        Invoke(nameof(HideAttackDebugSprite), debugAttackFlashTime);
    }

    private Vector2 GetGroundAttackCenter(AttackStepData step)
    {
        float direction = GetFacingDirection();
        float y = attackPoint != null ? attackPoint.position.y : transform.position.y;

        return new Vector2(
            transform.position.x + step.forwardOffset * direction,
            y
        );
    }

    private Vector2 GetAirAttackCenter(AirAttackStepData step)
    {
        float direction = GetFacingDirection();
        float y = attackPoint != null ? attackPoint.position.y : transform.position.y;

        return new Vector2(
            transform.position.x + step.forwardOffset * direction,
            y + step.heightOffset
        );
    }

    private float GetFacingDirection()
    {
        if (playerController != null && !playerController.IsFacingRight)
            return -1f;

        return 1f;
    }

    private AttackStepData GetGroundStep(int comboIndex)
    {
        if (!HasValidGroundCombo())
            return null;

        if (comboIndex < 0 || comboIndex >= comboSteps.Length)
            return null;

        return comboSteps[comboIndex];
    }

    private AirAttackStepData GetAirStep(int comboIndex)
    {
        if (!HasValidAirCombo())
            return null;

        if (comboIndex < 0 || comboIndex >= airComboSteps.Length)
            return null;

        return airComboSteps[comboIndex];
    }

    private bool HasValidGroundCombo()
    {
        return comboSteps != null && comboSteps.Length > 0;
    }

    private bool HasValidAirCombo()
    {
        return airComboSteps != null && airComboSteps.Length > 0;
    }

    private void ResetGroundComboState()
    {
        _queueNextAttack = false;
        _currentComboIndex = 0;
        _currentAttackMode = AttackMode.Ground;
        _groundComboActive = false;
    }

    private void UnlockAttackRestrictions()
    {
        if (playerController == null)
            return;

        playerController.SetMoveSpeedMultiplier(1f);
        playerController.SetFacingLocked(false);
        playerController.SetJumpExecutionLocked(false);
    }

    private void HideAttackDebugSprite()
    {
        if (attackDebugSprite != null)
        {
            attackDebugSprite.enabled = false;
        }
    }

    private Vector3 GetDebugSpriteScale(Vector2 targetSize)
    {
        if (attackDebugSprite == null || attackDebugSprite.sprite == null)
            return new Vector3(targetSize.x, targetSize.y, 1f);

        Vector2 spriteSize = attackDebugSprite.sprite.bounds.size;
        float scaleX = spriteSize.x > 0f ? targetSize.x / spriteSize.x : targetSize.x;
        float scaleY = spriteSize.y > 0f ? targetSize.y / spriteSize.y : targetSize.y;

        return new Vector3(scaleX, scaleY, 1f);
    }

    private void OnDrawGizmos()
    {
        if (attackPoint == null)
            return;

        if (drawAllComboStepGizmos)
        {
            DrawAllGroundGizmos();
            DrawAllAirGizmos();
            return;
        }

        DrawSinglePreviewGizmo();
    }

    private void DrawAllGroundGizmos()
    {
        if (!HasValidGroundCombo())
            return;

        for (int i = 0; i < comboSteps.Length; i++)
        {
            AttackStepData step = comboSteps[i];
            if (step == null)
                continue;

            Gizmos.color = GetComboStepColor(i);
            Gizmos.DrawWireCube(GetGroundGizmoCenter(step), step.attackSize);
        }
    }

    private void DrawAllAirGizmos()
    {
        if (!HasValidAirCombo())
            return;

        for (int i = 0; i < airComboSteps.Length; i++)
        {
            AirAttackStepData step = airComboSteps[i];
            if (step == null)
                continue;

            Gizmos.color = GetAirComboStepColor(i);
            Gizmos.DrawWireCube(GetAirGizmoCenter(step), step.attackSize);
        }
    }

    private void DrawSinglePreviewGizmo()
    {
        if (_currentAttackMode == AttackMode.Air && HasValidAirCombo())
        {
            AirAttackStepData airStep = GetAirPreviewStep();
            if (airStep == null)
                return;

            Gizmos.color = Application.isPlaying && Time.time < _debugAttackUntil
                ? Color.yellow
                : GetAirComboStepColor(gizmoPreviewStepIndex);

            Gizmos.DrawWireCube(GetAirGizmoCenter(airStep), airStep.attackSize);
            return;
        }

        AttackStepData groundStep = GetGroundPreviewStep();
        if (groundStep == null)
            return;

        Gizmos.color = Application.isPlaying && Time.time < _debugAttackUntil
            ? Color.yellow
            : GetComboStepColor(gizmoPreviewStepIndex);

        Gizmos.DrawWireCube(GetGroundGizmoCenter(groundStep), groundStep.attackSize);
    }

    private AttackStepData GetGroundPreviewStep()
    {
        if (!HasValidGroundCombo())
            return null;

        int index = Application.isPlaying
            ? Mathf.Clamp(_currentComboIndex, 0, comboSteps.Length - 1)
            : Mathf.Clamp(gizmoPreviewStepIndex, 0, comboSteps.Length - 1);

        return comboSteps[index];
    }

    private AirAttackStepData GetAirPreviewStep()
    {
        if (!HasValidAirCombo())
            return null;

        int index = Application.isPlaying
            ? Mathf.Clamp(_currentAirComboIndex, 0, airComboSteps.Length - 1)
            : Mathf.Clamp(gizmoPreviewStepIndex, 0, airComboSteps.Length - 1);

        return airComboSteps[index];
    }

    private Vector2 GetGroundGizmoCenter(AttackStepData step)
    {
        return GetGroundAttackCenter(step);
    }

    private Vector2 GetAirGizmoCenter(AirAttackStepData step)
    {
        return GetAirAttackCenter(step);
    }

    private Color GetComboStepColor(int index)
    {
        return index switch
        {
            0 => new Color(1f, 0.35f, 0.35f, 1f),
            1 => new Color(0.35f, 0.85f, 1f, 1f),
            2 => new Color(0.55f, 1f, 0.4f, 1f),
            _ => Color.white
        };
    }

    private Color GetAirComboStepColor(int index)
    {
        return index switch
        {
            0 => new Color(1f, 0.6f, 0.2f, 1f),
            1 => new Color(1f, 0.85f, 0.2f, 1f),
            2 => new Color(0.9f, 0.4f, 1f, 1f),
            _ => new Color(1f, 0.7f, 0.4f, 1f)
        };
    }

    /// <summary>
    /// 计算攻击矩形与敌人碰撞体的交集中心，并附加随机偏移。
    /// </summary>
    private Vector2 CalculateHitPoint(Vector2 attackCenter, Vector2 attackSize, Collider2D enemyCol)
    {
        Bounds atkBounds = new Bounds(attackCenter, attackSize);
        Bounds enemyBounds = enemyCol.bounds;

        float minX = Mathf.Max(atkBounds.min.x, enemyBounds.min.x);
        float maxX = Mathf.Min(atkBounds.max.x, enemyBounds.max.x);
        float minY = Mathf.Max(atkBounds.min.y, enemyBounds.min.y);
        float maxY = Mathf.Min(atkBounds.max.y, enemyBounds.max.y);

        Vector2 center = new Vector2((minX + maxX) * 0.5f, (minY + maxY) * 0.5f);

        // 随机偏移避免每次命中同一点
        center.x += UnityEngine.Random.Range(-hitPositionRandomOffset, hitPositionRandomOffset);
        center.y += UnityEngine.Random.Range(-hitPositionRandomOffset, hitPositionRandomOffset);

        return center;
    }
}
