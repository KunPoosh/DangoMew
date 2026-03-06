using System.Collections;
using UnityEngine;

public class EnemyKnockback : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private Rigidbody2D rb;

    [Header("Knockback")]
    [SerializeField] private float knockbackX = 4f;
    [SerializeField] private float knockbackY = 1.5f;
    [SerializeField] private float knockbackDuration = 0.12f;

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
        if (rb == null)
            return;

        if (_knockbackRoutine != null)
        {
            StopCoroutine(_knockbackRoutine);
        }

        _knockbackRoutine = StartCoroutine(KnockbackRoutine(hitDirection));
    }

    private IEnumerator KnockbackRoutine(Vector2 hitDirection)
    {
        _isInKnockback = true;

        float dirX = Mathf.Approximately(hitDirection.x, 0f) ? 0f : Mathf.Sign(hitDirection.x);

        // 写入真实击退速度
        rb.linearVelocity = new Vector2(dirX * knockbackX, knockbackY);

        yield return new WaitForSeconds(knockbackDuration);

        // 结束时只清水平速度，保留当前竖直速度更自然
        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);

        _isInKnockback = false;
        _knockbackRoutine = null;
    }
}