using UnityEngine;

public class EnemyContactDamage : MonoBehaviour
{
    [Header("Damage")]
    [SerializeField] private int damage = 1;
    [SerializeField] private float attackCooldown = 1f;

    private float _lastAttackTime = -999f;

    private void OnCollisionStay2D(Collision2D collision)
    {
        TryDamage(collision.collider);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        TryDamage(other);
    }

    private void TryDamage(Collider2D other)
    {
        if (Time.time < _lastAttackTime + attackCooldown)
            return;

        if (!other.TryGetComponent<IDamageable>(out var damageable))
            return;

        Vector2 hitDirection = (other.transform.position - transform.position).normalized;
        damageable.TakeDamage(damage, hitDirection);

        _lastAttackTime = Time.time;
    }
}