using UnityEngine;

/// <summary>
/// 可生成敌人的统一初始化接口。
/// EnemySpawner 通过此接口初始化任意类型的敌人，
/// 无需关心具体是 EnemyController、SlimeController 还是其他类型。
/// </summary>
public interface ISpawnable
{
    void OnSpawned(Transform player, Vector2 spawnPosition);
}
