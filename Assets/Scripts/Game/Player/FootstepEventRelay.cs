using UnityEngine;

/// <summary>
/// 动画事件转发器。
/// 挂在拥有 Animator 的子对象（Jummi-v1.2）上，
/// 将跑步动画中的脚步事件转发给父级的 PlayerAudioController。
/// </summary>
public class FootstepEventRelay : MonoBehaviour
{
    private PlayerAudioController _audioController;

    private void Awake()
    {
        _audioController = GetComponentInParent<PlayerAudioController>();
    }

    /// <summary>
    /// 由跑步动画的 Animation Event 调用。
    /// 在 Animation Clip 中添加事件，Function 填写 OnFootstep。
    /// </summary>
    public void OnFootstep()
    {
        if (_audioController != null)
            _audioController.PlayFootstep();
    }
}
