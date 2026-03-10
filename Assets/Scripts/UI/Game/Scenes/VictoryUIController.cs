using UnityEngine;
using VContainer;

/// <summary>
/// 胜利界面控制器。
/// 负责显示/隐藏结算面板，以及处理“重开 / 回主菜单”按钮。
/// </summary>
public class VictoryUIController : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private GameObject root;

    private SceneFlowService _sceneFlow;

    [Inject]
    public void Construct(SceneFlowService sceneFlow)
    {
        _sceneFlow = sceneFlow;
    }

    private void Awake()
    {
        if (root == null)
            root = gameObject;

        SetVisible(false);
    }

    public void Show()
    {
        SetVisible(true);

        // Time.timeScale = 0 表示暂停依赖游戏时间推进的系统。
        Time.timeScale = 0f;
    }

    public void Hide()
    {
        SetVisible(false);
        Time.timeScale = 1f;
    }

    public async void OnClickRestart()
    {
        // 切场景前恢复时间，避免新场景也被暂停。
        Time.timeScale = 1f;

        if (_sceneFlow != null)
            await _sceneFlow.ReloadCurrentAsync();
    }

    public async void OnClickBackToMenu()
    {
        Time.timeScale = 1f;

        if (_sceneFlow != null)
            await _sceneFlow.LoadMainMenuAsync();
    }

    private void SetVisible(bool visible)
    {
        if (root != null)
            root.SetActive(visible);
    }
}
