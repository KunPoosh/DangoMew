using UnityEngine;
using UnityEngine.UI;
using VContainer;

/// <summary>
/// 主菜单 UI 控制器。
/// 当前只负责“开始游戏”按钮。
/// </summary>
public class MainMenuUI : MonoBehaviour
{
    [SerializeField] private Button _startButton;

    private SceneFlowService _sceneFlow;

    // [Inject] 表示这个方法由 VContainer 调用，
    // SceneFlowService 会自动注入进来。
    [Inject]
    public void Construct(SceneFlowService sceneFlow)
    {
        _sceneFlow = sceneFlow;
    }

    private void Start()
    {
        // 给按钮点击事件注册回调。
        _startButton.onClick.AddListener(OnStartClicked);
    }

    private void OnDestroy()
    {
        // 移除监听是个好习惯，避免对象销毁后仍保留事件引用。
        _startButton.onClick.RemoveListener(OnStartClicked);
    }

    private async void OnStartClicked()
    {
        // 防止玩家连点导致重复切场景。
        _startButton.interactable = false;
        await _sceneFlow.LoadGameAsync();
    }
}
