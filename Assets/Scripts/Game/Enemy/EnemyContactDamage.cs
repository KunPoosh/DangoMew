using UnityEngine;

/// <summary>
/// 敌人接触伤害。
/// 玩家持续碰到敌人时，按冷却间隔反复造成伤害。
/// </summary>
public class EnemyContactDamage : MonoBehaviour
{
    [Header("Damage")]
    [SerializeField] private int damage = 1;
    [SerializeField] private float impact = 1f;
    [SerializeField] private float attackCooldown = 1f;

    private float _lastAttackTime = -999f;

    /// <summary>
    /// 运行时覆盖伤害值（用于变体敌人初始化）。
    /// </summary>
    public void SetDamage(int value) => damage = Mathf.Max(1, value);

    /// <summary>
    /// 运行时覆盖冲击值（用于变体敌人初始化）。
    /// </summary>
    public void SetImpact(float value) => impact = Mathf.Max(0f, value);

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
        Vector2 contactPos = other.ClosestPoint(transform.position);

        HitContext ctx = new HitContext
        {
            damage = damage,
            poiseDamage = 0f,
            impact = impact,
            hitDirection = hitDirection,
            hitPosition = contactPos,
            hitType = HitType.Blunt,
            reaction = HitReaction.None
        };

        damageable.TakeDamage(ctx);

        _lastAttackTime = Time.time;
    }
}
