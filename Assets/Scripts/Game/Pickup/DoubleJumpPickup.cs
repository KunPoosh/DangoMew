using UnityEngine;
using VContainer;

public class DoubleJumpPickup : MonoBehaviour
{
    [Header("Optional")]
    [SerializeField] private GameObject pickupEffect;
    [SerializeField] private bool destroyOnPickup = true;

    private PlayerStateService _playerState;
    private bool _picked;

    [Inject]
    public void Construct(PlayerStateService playerState)
    {
        _playerState = playerState;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (_picked) return;

        if (!other.TryGetComponent<PlayerController>(out _))
            return;

        if (_playerState == null)
        {
            Debug.LogError("DoubleJumpPickup: PlayerStateService 未注入。");
            return;
        }

        // 已经解锁就不重复处理
        if (_playerState.HasDoubleJump)
            return;

        _picked = true;

        _playerState.UnlockDoubleJump();
        Debug.Log("Double Jump Unlocked!");

        if (pickupEffect != null)
        {
            Instantiate(pickupEffect, transform.position, Quaternion.identity);
        }

        if (destroyOnPickup)
        {
            Destroy(gameObject);
        }
        else
        {
            gameObject.SetActive(false);
        }
    }
}