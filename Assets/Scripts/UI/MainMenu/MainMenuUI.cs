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
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button quitButton;

    [Header("Save Slot Panel")]
    [SerializeField] private GameObject saveSlotPanel;
    [SerializeField] private CanvasGroup saveSlotPanelGroup;
    [SerializeField] private Button backButton;
    [SerializeField] private Button newGameButton;
    [SerializeField] private Transform slotListContent;
    [SerializeField] private SaveSlotEntryUI slotEntryPrefab;

    [Header("Settings Panel")]
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private CanvasGroup settingsPanelGroup;
    [SerializeField] private SettingsPanelUI settingsPanelUI;

    [Header("Animator")]
    [SerializeField] private MainMenuAnimator animator;

    private SceneFlowService _sceneFlow;
    private SaveService _saveService;
    private bool _isLoading;
    private bool _isTransitioning;

    [Inject]
    public void Construct(SceneFlowService sceneFlow, SaveService saveService)
    {
        _sceneFlow = sceneFlow;
        _saveService = saveService;
    }

    private void Start()
    {
        startButton.onClick.AddListener(OnStartClicked);
        settingsButton.onClick.AddListener(OnSettingsClicked);
        quitButton.onClick.AddListener(OnQuitClicked);
        backButton.onClick.AddListener(OnBackClicked);
        newGameButton.onClick.AddListener(OnNewGameClicked);

        if (settingsPanelUI != null)
            settingsPanelUI.OnBackRequested += OnSettingsBackClicked;

        ShowMainPanel();
    }

    private void OnDestroy()
    {
        startButton.onClick.RemoveListener(OnStartClicked);
        settingsButton.onClick.RemoveListener(OnSettingsClicked);
        quitButton.onClick.RemoveListener(OnQuitClicked);
        backButton.onClick.RemoveListener(OnBackClicked);
        newGameButton.onClick.RemoveListener(OnNewGameClicked);

        if (settingsPanelUI != null)
            settingsPanelUI.OnBackRequested -= OnSettingsBackClicked;
    }

    private void OnStartClicked()
    {
        if (_isTransitioning) return;
        ShowSaveSlotPanel();
    }

    private void OnSettingsClicked()
    {
        if (_isTransitioning) return;
        ShowSettingsPanel();
    }

    private void OnQuitClicked()
    {
        if (_isTransitioning) return;
        _isTransitioning = true;
        SetAllButtonsInteractable(false);

        if (animator != null)
        {
            animator.PlayFadeToBlack(() => DoQuit());
        }
        else
        {
            DoQuit();
        }
    }

    private static void DoQuit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void OnBackClicked()
    {
        if (_isTransitioning) return;
        HideCurrentPanelAndShowMain();
    }

    private void OnSettingsBackClicked()
    {
        if (_isTransitioning) return;
        HideCurrentPanelAndShowMain();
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

    private void LoadGame()
    {
        SetAllButtonsInteractable(false);

        if (animator != null)
        {
            animator.PlayFadeToBlack(() => DoLoadGame());
        }
        else
        {
            DoLoadGame();
        }
    }

    private async void DoLoadGame()
    {
        await _sceneFlow.LoadGameAsync();
    }

    // ── Panel switching ──

    private void ShowMainPanel()
    {
        mainPanel.SetActive(true);
        saveSlotPanel.SetActive(false);
        settingsPanel.SetActive(false);
    }

    private void ShowSaveSlotPanel()
    {
        settingsPanel.SetActive(false);
        RefreshSaveList();

        if (animator != null)
            animator.ShowPanel(saveSlotPanel, saveSlotPanelGroup);
        else
            saveSlotPanel.SetActive(true);
    }

    private void ShowSettingsPanel()
    {
        saveSlotPanel.SetActive(false);
        settingsPanelUI?.RefreshFromService();

        if (animator != null)
            animator.ShowPanel(settingsPanel, settingsPanelGroup);
        else
            settingsPanel.SetActive(true);
    }

    private void HideCurrentPanelAndShowMain()
    {
        _isTransitioning = true;

        GameObject activePanel = null;
        CanvasGroup activeGroup = null;

        if (saveSlotPanel.activeSelf)
        {
            activePanel = saveSlotPanel;
            activeGroup = saveSlotPanelGroup;
        }
        else if (settingsPanel.activeSelf)
        {
            activePanel = settingsPanel;
            activeGroup = settingsPanelGroup;
        }

        if (activePanel != null && animator != null)
        {
            animator.HidePanel(activePanel, activeGroup, () =>
            {
                ShowMainPanel();
                _isTransitioning = false;
            });
        }
        else
        {
            ShowMainPanel();
            _isTransitioning = false;
        }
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
        settingsButton.interactable = interactable;
        quitButton.interactable = interactable;
        backButton.interactable = interactable;
        newGameButton.interactable = interactable;
    }
}
