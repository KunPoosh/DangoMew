using UnityEngine;
using UnityEngine.UI;
using VContainer;

/// <summary>
/// 主菜单 UI 控制器。
/// 管理主面板（开始游戏按钮）与存档选择面板（新游戏 + 已有存档列表）的切换。
/// </summary>
public class MainMenuUI : MonoBehaviour
{
    [Header("Main Panel")]
    [SerializeField] private GameObject mainPanel;
    [SerializeField] private Button startButton;

    [Header("Save Slot Panel")]
    [SerializeField] private GameObject saveSlotPanel;
    [SerializeField] private Button backButton;
    [SerializeField] private Button newGameButton;
    [SerializeField] private Transform slotListContent;
    [SerializeField] private SaveSlotEntryUI slotEntryPrefab;

    private SceneFlowService _sceneFlow;
    private SaveService _saveService;
    private bool _isLoading;

    [Inject]
    public void Construct(SceneFlowService sceneFlow, SaveService saveService)
    {
        _sceneFlow = sceneFlow;
        _saveService = saveService;
    }

    private void Start()
    {
        startButton.onClick.AddListener(OnStartClicked);
        backButton.onClick.AddListener(OnBackClicked);
        newGameButton.onClick.AddListener(OnNewGameClicked);

        ShowMainPanel();
    }

    private void OnDestroy()
    {
        startButton.onClick.RemoveListener(OnStartClicked);
        backButton.onClick.RemoveListener(OnBackClicked);
        newGameButton.onClick.RemoveListener(OnNewGameClicked);
    }

    private void OnStartClicked()
    {
        ShowSaveSlotPanel();
    }

    private void OnBackClicked()
    {
        ShowMainPanel();
    }

    private void OnNewGameClicked()
    {
        if (_isLoading) return;
        _isLoading = true;

        _saveService.BeginNewWorld();
        LoadGame();
    }

    private void OnSaveSlotClicked(string saveId)
    {
        if (_isLoading) return;
        _isLoading = true;

        var data = _saveService.Load(saveId);
        if (data == null)
        {
            Debug.LogError($"[MainMenuUI] 无法加载存档: {saveId}");
            _isLoading = false;
            return;
        }

        _saveService.SetPendingLoad(data);
        LoadGame();
    }

    private async void LoadGame()
    {
        SetAllButtonsInteractable(false);
        await _sceneFlow.LoadGameAsync();
    }

    // ── Panel switching ──

    private void ShowMainPanel()
    {
        mainPanel.SetActive(true);
        saveSlotPanel.SetActive(false);
    }

    private void ShowSaveSlotPanel()
    {
        mainPanel.SetActive(false);
        saveSlotPanel.SetActive(true);
        RefreshSaveList();
    }

    // ── Save list ──

    private void RefreshSaveList()
    {
        for (int i = slotListContent.childCount - 1; i >= 0; i--)
            Destroy(slotListContent.GetChild(i).gameObject);

        var headers = _saveService.GetAllSaveHeaders();
        Debug.Log($"[MainMenuUI] 找到 {headers.Count} 个存档");

        foreach (var header in headers)
        {
            var entry = Instantiate(slotEntryPrefab, slotListContent);
            entry.Setup(header, OnSaveSlotClicked);
        }
    }

    private void SetAllButtonsInteractable(bool interactable)
    {
        startButton.interactable = interactable;
        backButton.interactable = interactable;
        newGameButton.interactable = interactable;
    }
}
