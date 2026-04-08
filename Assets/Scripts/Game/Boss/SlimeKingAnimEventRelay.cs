using UnityEngine;

/// <summary>
/// 动画事件转发器。
/// 挂在 Animator 所在的 GameObject 上，将动画事件转发给父级的 SlimeKingController。
/// </summary>
public class SlimeKingAnimEventRelay : MonoBehaviour
{
    private SlimeKingController _controller;

    private void Awake()
    {
        _controller = GetComponentInParent<SlimeKingController>();
        if (_controller == null)
            Debug.LogError("[SlimeKingAnimEventRelay] No SlimeKingController found in parent!");
    }

    /// <summary>
    /// 由 Throw 动画片段的 Animation Event 调用。
    /// </summary>
    public void OnThrowAnimEvent()
    {
        _controller?.OnThrowAnimEvent();
    }
}
