using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerAttack : MonoBehaviour
{
    [Header("Attack")]
    [SerializeField] private Transform attackPoint;
    [SerializeField] private float attackRadius = 2.5f;
    [SerializeField] private int attackDamage = 1;
    [SerializeField] private LayerMask enemyLayer;

    [Header("Timing")]
    [SerializeField] private float attackStartup = 0.06f;
    [SerializeField] private float attackRecovery = 0.14f;
    [SerializeField] private float attackMoveMultiplier = 0.35f;

    [Header("Facing")]
    [SerializeField] private PlayerController playerController;
    [SerializeField] private float forwardOffset = 1.6f;

    [Header("Debug")]
    [SerializeField] private float debugAttackFlashTime = 0.1f;
    [SerializeField] private SpriteRenderer attackDebugSprite;

    private PlayerInputActions _inputActions;
    private bool _isAttacking;
    private float _debugAttackUntil;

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
        if (_isAttacking)
            return;

        StartCoroutine(AttackRoutine());
    }

    private IEnumerator AttackRoutine()
    {
        _isAttacking = true;

        if (playerController != null)
        {
            playerController.SetMoveSpeedMultiplier(attackMoveMultiplier);
        }

        // 前摇
        if (attackStartup > 0f)
            yield return new WaitForSeconds(attackStartup);

        // 生效帧：真正做一次攻击判定
        DoAttackHit();

        // 后摇
        if (attackRecovery > 0f)
            yield return new WaitForSeconds(attackRecovery);

        if (playerController != null)
        {
            playerController.SetMoveSpeedMultiplier(1f);
        }

        _isAttacking = false;
    }

    private void DoAttackHit()
    {
        Vector2 center = GetAttackCenter();

        _debugAttackUntil = Time.time + debugAttackFlashTime;

        if (attackDebugSprite != null)
        {
            attackDebugSprite.enabled = true;
            CancelInvoke(nameof(HideAttackDebugSprite));
            Invoke(nameof(HideAttackDebugSprite), debugAttackFlashTime);
        }

        Vector2 hitDirection = playerController != null && playerController.IsFacingRight
    ? Vector2.right
    : Vector2.left;

        Collider2D[] hits = Physics2D.OverlapCircleAll(center, attackRadius, enemyLayer);

        foreach (var hit in hits)
        {
            IDamageable damageable = hit.GetComponent<IDamageable>();
            if (damageable != null)
            {
                damageable.TakeDamage(attackDamage, hitDirection);
            }
        }
    }

    private Vector2 GetAttackCenter()
    {
        if (attackPoint == null)
            return transform.position;

        float direction = 1f;

        if (playerController != null && !playerController.IsFacingRight)
        {
            direction = -1f;
        }

        return new Vector2(
            transform.position.x + forwardOffset * direction,
            attackPoint.position.y
        );
    }

    private void HideAttackDebugSprite()
    {
        if (attackDebugSprite != null)
        {
            attackDebugSprite.enabled = false;
        }
    }

    private void OnDrawGizmos()
    {
        if (attackPoint == null) return;

        Vector2 center = attackPoint.position;

        if (Application.isPlaying && playerController != null)
        {
            float direction = playerController.IsFacingRight ? 1f : -1f;
            center = new Vector2(
                transform.position.x + forwardOffset * direction,
                attackPoint.position.y
            );

            Gizmos.color = Time.time < _debugAttackUntil ? Color.yellow : Color.red;
        }
        else
        {
            Gizmos.color = Color.red;
        }

        Gizmos.DrawWireSphere(center, attackRadius);
    }
}