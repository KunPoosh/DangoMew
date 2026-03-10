using UnityEngine;

/// <summary>
/// Boss 的持续接触伤害。
/// 向父节点查找 IDamageable，以适配玩家碰撞体挂在子物体上的情况。
/// </summary>
public class BossContactDamage : MonoBehaviour
{
    [Header("Damage")]
    [SerializeField] private int damage = 1;
    [SerializeField] private float impact = 1.5f;
    [SerializeField] private float attackCooldown = 0.5f;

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

        IDamageable damageable = other.GetComponentInParent<IDamageable>();
        if (damageable == null)
            return;

        Vector2 hitDirection = (other.transform.position - transform.position).normalized;
        damageable.TakeDamage(damage, 0f, impact, hitDirection);

        _lastAttackTime = Time.time;
    }
}
