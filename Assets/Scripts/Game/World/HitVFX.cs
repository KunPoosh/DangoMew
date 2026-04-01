using UnityEngine;

/// <summary>
/// 命中特效预制体上的脚本。
/// 接收外部初始化的缩放和角度，动画播放完毕后自动销毁。
/// </summary>
public class HitVFX : MonoBehaviour
{
    [Header("Auto Destroy")]
    [Tooltip("是否在动画播放完毕后自动销毁。关闭则需要手动管理生命周期。")]
    [SerializeField] private bool autoDestroy = true;

    [Tooltip("自动销毁的兜底时间（秒）。如果 Animator 状态获取失败则使用此值。")]
    [SerializeField] private float fallbackLifetime = 0.5f;

    private Animator _animator;

    /// <summary>
    /// 由 HitVFXService 调用，初始化特效参数。
    /// </summary>
    public void Init(float scale, float angleDeg)
    {
        transform.localScale = Vector3.one * scale;
        transform.rotation = Quaternion.Euler(0f, 0f, angleDeg);
    }

    private void Awake()
    {
        _animator = GetComponent<Animator>();
    }

    private void Start()
    {
        if (!autoDestroy)
            return;

        float duration = GetAnimationDuration();
        Destroy(gameObject, duration);
    }

    private float GetAnimationDuration()
    {
        if (_animator == null)
            return fallbackLifetime;

        AnimatorStateInfo stateInfo = _animator.GetCurrentAnimatorStateInfo(0);

        // 如果 Animator 尚未进入有效状态，使用兜底时间
        if (stateInfo.length <= 0f)
            return fallbackLifetime;

        return stateInfo.length;
    }
}
