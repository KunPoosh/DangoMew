using UnityEngine;

/// <summary>
/// 运行时附加到刷怪器生成的敌人上，负责消亡距离追踪。
/// 超出消亡半径后开始倒计时，回到范围内则重置；倒计时结束直接销毁（不触发死亡事件）。
/// </summary>
public class SpawnedEnemy : MonoBehaviour
{
    private Transform _player;
    private float _despawnRadius;
    private float _despawnTime;
    private float _timer;

    public void Initialize(Transform player, float despawnRadius, float despawnTime)
    {
        _player = player;
        _despawnRadius = despawnRadius;
        _despawnTime = despawnTime;
        _timer = despawnTime;
    }

    private void Update()
    {
        if (_player == null) return;

        float dist = Vector2.Distance(transform.position, _player.position);

        if (dist > _despawnRadius)
        {
            _timer -= Time.deltaTime;
            if (_timer <= 0f)
                Destroy(gameObject);
        }
        else
        {
            _timer = _despawnTime;
        }
    }
}
