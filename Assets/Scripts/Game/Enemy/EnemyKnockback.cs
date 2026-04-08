using System.Collections;
using UnityEngine;

/// <summary>
/// 敌人的受击位移组件。
/// 只负责执行普通击退和重击退，不负责硬直状态判定。
/// </summary>
public class EnemyKnockback : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private Rigidbody2D rb;

    [Header("Light Knockback")]
    [SerializeField] private float knockbackX = 4f;
    [SerializeField] private float knockbackY = 1.5f;
    [SerializeField] private float knockbackDuration = 0.12f;

    [Header("Heavy Knockback")]
    [SerializeField] private float heavyKnockbackX = 6f;
    [SerializeField] private float heavyKnockbackY = 2.2f;
    [SerializeField] private float heavyKnockbackDuration = 0.2f;

    [Header("Poise Break Knockback")]
    [SerializeField] private float poiseBreakKnockbackX = 7f;
    [SerializeField] private float poiseBreakKnockbackY = 2.5f;
    [SerializeField] private float poiseBreakKnockbackDuration = 0.28f;

    [Header("Air Extend")]
    [Tooltip("勾选后击退计时结束时若仍在空中，延长到落地才结束")]
    [SerializeField] private bool extendUntilGrounded;
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float groundCheckRadius = 0.1f;
    [SerializeField] private LayerMask groundLayer;

    private Coroutine _knockbackRoutine;
    private bool _isInKnockback;

    public bool IsInKnockback => _isInKnockback;

    private void Reset()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    private void Awake()
    {
        if (rb == null)
        {
            rb = GetComponent<Rigidbody2D>();
        }
    }

    public void PlayKnockback(Vector2 hitDirection)
    {
        StartKnockback(hitDirection, knockbackX, knockbackY, knockbackDuration);
    }

    public void PlayHeavyKnockback(Vector2 hitDirection)
    {
        StartKnockback(hitDirection, heavyKnockbackX, heavyKnockbackY, heavyKnockbackDuration);
    }

    public void PlayPoiseBreakKnockback(Vector2 hitDirection)
    {
        StartKnockback(
            hitDirection,
            poiseBreakKnockbackX,
            poiseBreakKnockbackY,
            poiseBreakKnockbackDuration
        );
    }

    private void StartKnockback(Vector2 hitDirection, float forceX, float forceY, float duration)
    {
        if (rb == null)
            return;

        if (_knockbackRoutine != null)
        {
            StopCoroutine(_knockbackRoutine);
        }

        _knockbackRoutine = StartCoroutine(KnockbackRoutine(hitDirection, forceX, forceY, duration));
    }

    private IEnumerator KnockbackRoutine(Vector2 hitDirection, float forceX, float forceY, float duration)
    {
        _isInKnockback = true;

        float dirX = Mathf.Approximately(hitDirection.x, 0f) ? 0f : Mathf.Sign(hitDirection.x);
        rb.linearVelocity = new Vector2(dirX * forceX, forceY);

        yield return new WaitForSeconds(duration);

        // 空中延长：等待落地后再结束击退
        if (extendUntilGrounded && groundCheck != null)
        {
            while (!Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer))
                yield return null;
        }

        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);

        _isInKnockback = false;
        _knockbackRoutine = null;
    }
}
