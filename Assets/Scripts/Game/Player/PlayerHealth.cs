using System.Collections;
using UnityEngine;
using VContainer;

public class PlayerHealth : MonoBehaviour, IDamageable
{
    [Header("Refs")]
    [SerializeField] private PlayerController playerController;
    [SerializeField] private Transform visualRoot;

    [Header("Invincible")]
    [SerializeField] private float invincibleDuration = 0.8f;

    [Header("Hurt")]
    [SerializeField] private float hurtLockDuration = 0.12f;
    [SerializeField] private Vector2 knockbackForce = new Vector2(8f, 6f);

    private PlayerStateService _playerState;

    private bool _isInvincible;
    private bool _isDead;
    private Coroutine _invincibleRoutine;
    private Coroutine _hurtRoutine;

    private SpriteRenderer[] _renderers;

    public int CurrentHp => _playerState != null ? _playerState.CurrentHp : 0;
    public int MaxHp => _playerState != null ? _playerState.MaxHp : 0;

    [Inject]
    public void Construct(PlayerStateService playerState)
    {
        _playerState = playerState;
    }

    private void Reset()
    {
        playerController = GetComponent<PlayerController>();
    }

    private void Awake()
    {
        if (playerController == null)
            playerController = GetComponent<PlayerController>();

        if (visualRoot == null)
            visualRoot = transform;

        _renderers = visualRoot.GetComponentsInChildren<SpriteRenderer>(true);
    }

    public void TakeDamage(int amount, Vector2 hitDirection)
    {
        if (_playerState == null)
        {
            Debug.LogError("PlayerHealth: PlayerStateService 未注入。");
            return;
        }

        if (_isDead || _isInvincible)
            return;

        _playerState.ChangeHp(-amount);

        Debug.Log($"Player TakeDamage: {amount}, HP = {_playerState.CurrentHp}");

        Vector2 finalKnockback = new Vector2(
            Mathf.Sign(hitDirection.x) * knockbackForce.x,
            knockbackForce.y
        );

        playerController.SetMoveLocked(true);
        playerController.ApplyKnockback(finalKnockback);

        if (_hurtRoutine != null)
            StopCoroutine(_hurtRoutine);
        _hurtRoutine = StartCoroutine(HurtRoutine());

        if (_playerState.CurrentHp <= 0)
        {
            Die();
            return;
        }

        if (_invincibleRoutine != null)
            StopCoroutine(_invincibleRoutine);
        _invincibleRoutine = StartCoroutine(InvincibleRoutine());
    }

    private IEnumerator HurtRoutine()
    {
        yield return new WaitForSeconds(hurtLockDuration);

        if (!_isDead)
        {
            playerController.SetMoveLocked(false);
        }

        _hurtRoutine = null;
    }

    private IEnumerator InvincibleRoutine()
    {
        _isInvincible = true;

        float timer = 0f;

        while (timer < invincibleDuration)
        {
            timer += 0.1f;

            foreach (var sr in _renderers)
            {
                if (sr != null)
                    sr.enabled = !sr.enabled;
            }

            yield return new WaitForSeconds(0.1f);
        }

        RestoreRenderersVisible();

        _isInvincible = false;
        _invincibleRoutine = null;
    }

    private void Die()
    {
        _isDead = true;
        playerController.SetMoveLocked(true);

        if (_hurtRoutine != null)
        {
            StopCoroutine(_hurtRoutine);
            _hurtRoutine = null;
        }

        if (_invincibleRoutine != null)
        {
            StopCoroutine(_invincibleRoutine);
            _invincibleRoutine = null;
        }

        RestoreRenderersVisible();

        Debug.Log("Player Dead");

        // 临时死亡处理：回到原点并回满血
        // 之后可以替换成检查点系统
        transform.position = Vector3.zero;
        _playerState.SetHp(_playerState.MaxHp);

        _isInvincible = false;
        _isDead = false;
        playerController.SetMoveLocked(false);
    }

    private void RestoreRenderersVisible()
    {
        if (_renderers == null) return;

        foreach (var sr in _renderers)
        {
            if (sr != null)
                sr.enabled = true;
        }
    }
}