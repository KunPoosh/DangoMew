using System.Collections;
using UnityEngine;

/// <summary>
/// Boss 的受击位移组件。
/// 只负责执行普通击退、重击退和击破击退。
/// </summary>
public class BossKnockback : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private Rigidbody2D rb;

    [Header("Light Knockback")]
    [SerializeField] private float knockbackX = 2.5f;
    [SerializeField] private float knockbackY = 1.2f;
    [SerializeField] private float knockbackDuration = 0.1f;

    [Header("Heavy Knockback")]
    [SerializeField] private float heavyKnockbackX = 4f;
    [SerializeField] private float heavyKnockbackY = 1.8f;
    [SerializeField] private float heavyKnockbackDuration = 0.18f;

    [Header("Poise Break Knockback")]
    [SerializeField] private float poiseBreakKnockbackX = 5f;
    [SerializeField] private float poiseBreakKnockbackY = 2.1f;
    [SerializeField] private float poiseBreakKnockbackDuration = 0.24f;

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

        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);

        _isInKnockback = false;
        _knockbackRoutine = null;
    }
}
