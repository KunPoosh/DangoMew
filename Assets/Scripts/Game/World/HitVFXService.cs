using UnityEngine;

/// <summary>
/// 场景级命中特效管理器。
/// 监听 HitEventBus，根据 HitContext 在命中位置生成对应的特效预制体。
/// </summary>
public class HitVFXService : MonoBehaviour
{
    [Header("VFX Prefabs")]
    [Tooltip("斩击命中特效预制体")]
    [SerializeField] private GameObject slashVFXPrefab;
    [Tooltip("刺击命中特效预制体")]
    [SerializeField] private GameObject thrustVFXPrefab;
    [Tooltip("钝击命中特效预制体（预留）")]
    [SerializeField] private GameObject bluntVFXPrefab;

    [Header("Scale by Reaction")]
    [Tooltip("普通命中（无硬直）时的特效缩放")]
    [SerializeField] private float scaleNone = 0.7f;
    [Tooltip("轻硬直 / 击退时的特效缩放")]
    [SerializeField] private float scaleStagger = 1.0f;
    [Tooltip("重击时的特效缩放")]
    [SerializeField] private float scaleHeavyStagger = 1.3f;
    [Tooltip("破防眩晕时的特效缩放")]
    [SerializeField] private float scalePoiseBreak = 1.6f;

    private void OnEnable()
    {
        HitEventBus.OnHitResolved += HandleHit;
    }

    private void OnDisable()
    {
        HitEventBus.OnHitResolved -= HandleHit;
    }

    private void HandleHit(HitContext ctx)
    {
        GameObject prefab = GetPrefab(ctx.hitType);
        if (prefab == null)
            return;

        float scale = GetScale(ctx.reaction);
        float angle = GetAngle(ctx);

        Quaternion rotation = Quaternion.Euler(0f, 0f, angle);
        GameObject instance = Instantiate(prefab, ctx.hitPosition, rotation);
        instance.transform.localScale = Vector3.one * scale;

        HitVFX vfx = instance.GetComponent<HitVFX>();
        if (vfx != null)
        {
            vfx.Init(scale, angle);
        }
    }

    private GameObject GetPrefab(HitType hitType)
    {
        return hitType switch
        {
            HitType.Slash => slashVFXPrefab,
            HitType.Thrust => thrustVFXPrefab,
            HitType.Blunt => bluntVFXPrefab,
            _ => slashVFXPrefab
        };
    }

    private float GetScale(HitReaction reaction)
    {
        return reaction switch
        {
            HitReaction.None => scaleNone,
            HitReaction.Stagger => scaleStagger,
            HitReaction.HeavyStagger => scaleHeavyStagger,
            HitReaction.PoiseBreak => scalePoiseBreak,
            _ => scaleNone
        };
    }

    private float GetAngle(HitContext ctx)
    {
        return ctx.hitType switch
        {
            // 斩击：完全随机角度
            HitType.Slash => Random.Range(0f, 360f),

            // 刺击：严格沿玩家指向敌人的方向
            HitType.Thrust => Mathf.Atan2(ctx.hitDirection.y, ctx.hitDirection.x) * Mathf.Rad2Deg,

            // 钝击：预留，暂时用随机
            HitType.Blunt => Random.Range(0f, 360f),

            _ => 0f
        };
    }
}
