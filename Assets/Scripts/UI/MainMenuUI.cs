using UnityEngine;
using UnityEngine.UI;
using VContainer;

public class MainMenuUI : MonoBehaviour
{
    [SerializeField] private Button _startButton;

    private SceneFlowService _sceneFlow;

    [Inject]
    public void Construct(SceneFlowService sceneFlow)
    {
        _sceneFlow = sceneFlow;
    }

    private void Start()
    {
        _startButton.onClick.AddListener(OnStartClicked);
    }

    private void OnDestroy()
    {
        _startButton.onClick.RemoveListener(OnStartClicked);
    }

    private async void OnStartClicked()
    {
        _startButton.interactable = false;
        await _sceneFlow.LoadGameAsync();
    }
}