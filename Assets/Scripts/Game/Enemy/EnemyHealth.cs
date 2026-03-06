using UnityEngine;

public class EnemyHealth : MonoBehaviour, IDamageable
{
    [Header("Health")]
    [SerializeField] private int maxHp = 3;

    [Header("Refs")]
    [SerializeField] private EnemyHitFlash hitFlash;
    [SerializeField] private EnemyKnockback knockback;

    private int _currentHp;
    private bool _isDead;

    private void Reset()
    {
        if (hitFlash == null)
            hitFlash = GetComponent<EnemyHitFlash>();

        if (knockback == null)
            knockback = GetComponent<EnemyKnockback>();
    }

    private void Awake()
    {
        _currentHp = maxHp;

        if (hitFlash == null)
            hitFlash = GetComponent<EnemyHitFlash>();

        if (knockback == null)
            knockback = GetComponent<EnemyKnockback>();
    }

    public void TakeDamage(int amount, Vector2 hitDirection)
    {
        if (_isDead)
            return;

        _currentHp -= amount;
        if (_currentHp < 0)
            _currentHp = 0;

        Debug.Log($"{gameObject.name} took {amount} damage. HP = {_currentHp}");

        if (hitFlash != null)
        {
            hitFlash.PlayFlash();
        }

        if (knockback != null)
        {
            knockback.PlayKnockback(hitDirection);
        }

        if (_currentHp <= 0)
        {
            Die();
        }
    }

    private void Die()
    {
        _isDead = true;
        Destroy(gameObject);
    }
}