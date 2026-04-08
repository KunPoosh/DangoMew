using UnityEngine;
using UnityEngine.UI;
using VContainer;

/// <summary>
/// 设置面板 UI 控制器。
/// 独立组件，仅依赖 AudioService（DI 注入），可复用于 MainMenu 和 Game 场景。
/// 持有 4 个 Slider 对应主音量 / BGM / SFX / Voice。
/// </summary>
public class SettingsPanelUI : MonoBehaviour
{
    [Header("Sliders")]
    [SerializeField] private Slider masterSlider;
    [SerializeField] private Slider bgmSlider;
    [SerializeField] private Slider sfxSlider;
    [SerializeField] private Slider voiceSlider;

    [Header("Back")]
    [SerializeField] private Button backButton;

    private AudioService _audioService;

    /// <summary>返回按钮点击时触发，由外部（MainMenuUI等）设置回调。</summary>
    public event System.Action OnBackRequested;

    [Inject]
    public void Construct(AudioService audioService)
    {
        _audioService = audioService;
    }

    private void Start()
    {
        // 初始化 Slider 范围
        InitSlider(masterSlider);
        InitSlider(bgmSlider);
        InitSlider(sfxSlider);
        InitSlider(voiceSlider);

        // 绑定回调
        masterSlider.onValueChanged.AddListener(OnMasterChanged);
        bgmSlider.onValueChanged.AddListener(OnBGMChanged);
        sfxSlider.onValueChanged.AddListener(OnSFXChanged);
        voiceSlider.onValueChanged.AddListener(OnVoiceChanged);
        backButton.onClick.AddListener(OnBackClicked);
    }

    private void OnDestroy()
    {
        masterSlider.onValueChanged.RemoveListener(OnMasterChanged);
        bgmSlider.onValueChanged.RemoveListener(OnBGMChanged);
        sfxSlider.onValueChanged.RemoveListener(OnSFXChanged);
        voiceSlider.onValueChanged.RemoveListener(OnVoiceChanged);
        backButton.onClick.RemoveListener(OnBackClicked);
    }

    /// <summary>面板显示时同步 Slider 到当前音量值。</summary>
    public void RefreshFromService()
    {
        if (_audioService == null) return;

        masterSlider.SetValueWithoutNotify(_audioService.MasterVolume);
        bgmSlider.SetValueWithoutNotify(_audioService.MusicVolume);
        sfxSlider.SetValueWithoutNotify(_audioService.SFXVolume);
        voiceSlider.SetValueWithoutNotify(_audioService.CVVolume);
    }

    private void OnMasterChanged(float value)
    {
        if (_audioService != null)
            _audioService.MasterVolume = value;
    }

    private void OnBGMChanged(float value)
    {
        if (_audioService != null)
            _audioService.MusicVolume = value;
    }

    private void OnSFXChanged(float value)
    {
        if (_audioService != null)
            _audioService.SFXVolume = value;
    }

    private void OnVoiceChanged(float value)
    {
        if (_audioService != null)
            _audioService.CVVolume = value;
    }

    private void OnBackClicked()
    {
        OnBackRequested?.Invoke();
    }

    private static void InitSlider(Slider slider)
    {
        if (slider == null) return;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.wholeNumbers = false;
    }
}
