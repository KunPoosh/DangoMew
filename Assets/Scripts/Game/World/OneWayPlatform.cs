using System.Collections;
using UnityEngine;

/// <summary>
/// 单向平台。依赖 PlatformEffector2D 实现仅上表面碰撞，
/// 提供 DropThrough 方法供玩家按下 Down+Jump 时临时穿过。
/// </summary>
[RequireComponent(typeof(BoxCollider2D))]
[RequireComponent(typeof(PlatformEffector2D))]
public class OneWayPlatform : MonoBehaviour
{
    [SerializeField] private float disableDuration = 0.35f;

    private Collider2D _collider;

    private void Awake()
    {
        _collider = GetComponent<Collider2D>();
    }

    public void DropThrough(Collider2D other)
    {
        StartCoroutine(DisableCollision(other));
    }

    private IEnumerator DisableCollision(Collider2D other)
    {
        Physics2D.IgnoreCollision(other, _collider, true);
        yield return new WaitForSeconds(disableDuration);
        if (other != null)
            Physics2D.IgnoreCollision(other, _collider, false);
    }
}
