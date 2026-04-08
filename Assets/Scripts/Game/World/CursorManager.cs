using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 全局光标管理器。
/// 挂载在 Boot 场景中，随 DontDestroyOnLoad 常驻。
/// Game 场景默认隐藏光标，背包打开时显示；其他场景始终显示。
/// 点击时切换为按下状态贴图。
/// </summary>
public class CursorManager : MonoBehaviour
{
    public static CursorManager Instance { get; private set; }

    [SerializeField] private Texture2D cursorNormal;
    [SerializeField] private Texture2D cursorPress;
    [SerializeField] private string gameSceneName = "Game";

    private bool _isPressed;
    private bool _inGameScene;
    private bool _gameCursorOverride; // Game 场景中由 UI 控制显示

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void Start()
    {
        ApplyCursorState();
    }

    private void Update()
    {
        if (!_isPressed && Input.GetMouseButtonDown(0))
        {
            _isPressed = true;
            UpdateCursorTexture();
        }
        else if (_isPressed && Input.GetMouseButtonUp(0))
        {
            _isPressed = false;
            UpdateCursorTexture();
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        _inGameScene = scene.name == gameSceneName;
        _gameCursorOverride = false;
        ApplyCursorState();
    }

    /// <summary>
    /// Game 场景中由 UI（如背包面板）调用，控制光标显示。
    /// </summary>
    public void SetGameCursorVisible(bool visible)
    {
        _gameCursorOverride = visible;
        ApplyCursorState();
    }

    private void ApplyCursorState()
    {
        bool shouldShow = !_inGameScene || _gameCursorOverride;
        Cursor.visible = shouldShow;

        if (shouldShow)
            UpdateCursorTexture();
    }

    private void UpdateCursorTexture()
    {
        var tex = _isPressed ? cursorPress : cursorNormal;
        Cursor.SetCursor(tex, Vector2.zero, CursorMode.Auto);
    }
}
