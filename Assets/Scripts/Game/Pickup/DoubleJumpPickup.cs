using UnityEngine;
using VContainer;

/// <summary>
/// 二段跳能力拾取物。
/// 玩家碰到后解锁 HasDoubleJump，并根据设置决定销毁或隐藏自身。
/// </summary>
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
        // 防止重复触发。
        if (_picked)
            return;

        // out _ 表示“我只关心有没有这个组件，不需要把变量保存下来”。
        if (!other.TryGetComponent<PlayerController>(out _))
            return;

        if (_playerState == null)
        {
            Debug.LogError("DoubleJumpPickup: PlayerStateService 未注入。");
            return;
        }

        // 已经解锁过就不重复处理。
        if (_playerState.HasDoubleJump)
            return;

        _picked = true;

        _playerState.UnlockDoubleJump();
        Debug.Log("Double Jump Unlocked!");

        if (pickupEffect != null)
        {
            // Instantiate 会在运行时复制出一个对象实例。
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
