using UnityEngine;
using UnityEngine.InputSystem;
using VContainer;
using VContainer.Unity;

/// <summary>
/// 存档点交互组件。
/// 玩家进入 Trigger 范围后按交互键触发存档。
/// 当前阶段保存到“活动存档”：
/// - 若活动存档文件不存在则创建
/// - 若存在则覆盖
///
/// 注意：由于场景中可能存在多个 Checkpoint，无法使用 RegisterComponentInHierarchy
/// 注册单例。依赖在 Start 中从 GameLifetimeScope 容器手动解析。
/// </summary>
public class Checkpoint : MonoBehaviour
{
    [Tooltip("存档点唯一标识，读档时用于定位出生位置")]
    [SerializeField] private string checkpointId;

    private SaveService _saveService;
    private RoomService _roomService;

    private PlayerInputActions _inputActions;
    private bool _playerInRange;

    public string CheckpointId => checkpointId;

    private void Awake()
    {
        _inputActions = new PlayerInputActions();
    }

    private void Start()
    {
        var scope = FindFirstObjectByType<GameLifetimeScope>();
        if (scope?.Container != null)
        {
            _saveService = scope.Container.Resolve<SaveService>();
            _roomService = scope.Container.Resolve<RoomService>();
        }

        if (_saveService == null)
            Debug.LogError($"[Checkpoint:{checkpointId}] SaveService 未解析，请检查 BootLifetimeScope 是否配置了 ItemDatabase");
        if (_roomService == null)
            Debug.LogError($"[Checkpoint:{checkpointId}] RoomService 未解析");
    }

    private void OnEnable()
    {
        _inputActions.Enable();
        _inputActions.Player.Interact.performed += OnInteract;
    }

    private void OnDisable()
    {
        _inputActions.Player.Interact.performed -= OnInteract;
        _inputActions.Disable();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.TryGetComponent<PlayerController>(out _))
        {
            _playerInRange = true;
            Debug.Log($"[Checkpoint:{checkpointId}] 玩家进入范围");
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.TryGetComponent<PlayerController>(out _))
        {
            _playerInRange = false;
            Debug.Log($"[Checkpoint:{checkpointId}] 玩家离开范围");
        }
    }

    private void OnInteract(InputAction.CallbackContext context)
    {
        Debug.Log($"[Checkpoint:{checkpointId}] Interact 按键触发, playerInRange={_playerInRange}");

        if (!_playerInRange) return;

        if (_saveService == null)
        {
            Debug.LogError($"[Checkpoint:{checkpointId}] SaveService 为 null，无法存档");
            return;
        }

        string roomId = _roomService?.CurrentRoomId ?? "";
        Vector2 pos = transform.position;

        string saveId = _saveService.SaveCurrentSnapshot(checkpointId, roomId, pos);

        Debug.Log($"[Checkpoint] 存档成功! id={saveId}, checkpoint={checkpointId}, room={roomId}");
    }
}
