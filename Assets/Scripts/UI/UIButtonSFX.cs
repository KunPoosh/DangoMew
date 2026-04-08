using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 通用按钮音效组件。
/// 挂在任何 Button 上，自动播放悬停和点击音效。
/// 通过 AudioService.Instance 播放，无需额外注入。
/// </summary>
[RequireComponent(typeof(Button))]
public class UIButtonSFX : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
{
    [SerializeField] private AudioClip hoverClip;
    [SerializeField] private AudioClip clickClip;
    [Range(0f, 1f)]
    [SerializeField] private float hoverVolume = 0.7f;
    [Range(0f, 1f)]
    [SerializeField] private float clickVolume = 0.8f;

    private Button _button;

    private void Awake()
    {
        _button = GetComponent<Button>();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!_button.interactable) return;
        if (hoverClip != null)
            AudioService.Instance?.PlaySFX(hoverClip, hoverVolume);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (!_button.interactable) return;
        if (clickClip != null)
            AudioService.Instance?.PlaySFX(clickClip, clickVolume);
    }
}
