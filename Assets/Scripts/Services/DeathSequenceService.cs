using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// 死亡阶段枚举，供 UI / 动画 / 摄像机等外部系统订阅使用。
/// </summary>
public enum DeathPhase
{
    None,       // 正常游戏中
    Dying,      // 死亡动画播放中（输入已锁定）
    FadeOut,    // 黑屏渐入
    Reloading,  // 场景重载中（黑屏遮挡下）
    FadeIn,     // 黑屏渐出 + 摄像机恢复
}

/// <summary>
/// 死亡流程主驱动服务（全局单例）。
/// 在 DontDestroyOnLoad 的 MonoBehaviour 上运行协程，
/// 确保场景重载后流程不中断。
/// </summary>
public class DeathSequenceService
{
    private readonly SaveService _saveService;
    private readonly SceneFlowService _sceneFlow;

    private DeathSequenceRunner _runner;

    public DeathPhase CurrentPhase { get; private set; } = DeathPhase.None;
    public bool IsRunning => CurrentPhase != DeathPhase.None;

    /// <summary>阶段变更事件。UI / 摄像机 / 动画等系统可订阅。</summary>
    public event Action<DeathPhase> OnPhaseChanged;

    // ── 可配置时长 ──
    public float DyingDuration { get; set; } = 1f;
    public float FadeOutDuration { get; set; } = 1.5f;
    public float ReloadHoldDuration { get; set; } = 0.5f;
    public float FadeInDuration { get; set; } = 2.5f;

    public DeathSequenceService(SaveService saveService, SceneFlowService sceneFlow)
    {
        _saveService = saveService;
        _sceneFlow = sceneFlow;

        // 创建协程载体
        var go = new GameObject("[DeathSequenceRunner]");
        UnityEngine.Object.DontDestroyOnLoad(go);
        _runner = go.AddComponent<DeathSequenceRunner>();
    }

    /// <summary>
    /// 由 PlayerHealth.Die() 调用，启动死亡流程。
    /// 如果已经在流程中则忽略。
    /// </summary>
    public void BeginDeathSequence()
    {
        if (IsRunning) return;
        _runner.StartCoroutine(DeathCoroutine());
    }

    /// <summary>
    /// 场景入场流程（从 MainMenu 进入 Game 时调用）。
    /// 假设屏幕已经是黑屏状态，执行：黑屏停留 → FadeIn。
    /// 如果死亡流程正在运行则忽略（由死亡流程自行处理）。
    /// </summary>
    public void BeginSceneEntrance()
    {
        if (IsRunning) return;
        _runner.StartCoroutine(SceneEntranceCoroutine());
    }

    private IEnumerator SceneEntranceCoroutine()
    {
        // 黑屏停留
        SetPhase(DeathPhase.Reloading);
        yield return new WaitForSecondsRealtime(ReloadHoldDuration);

        // 淡入
        SetPhase(DeathPhase.FadeIn);
        yield return new WaitForSecondsRealtime(FadeInDuration);

        SetPhase(DeathPhase.None);
    }

    private IEnumerator DeathCoroutine()
    {
        // ── Dying ──
        SetPhase(DeathPhase.Dying);
        yield return new WaitForSeconds(DyingDuration);

        // ── FadeOut ──
        SetPhase(DeathPhase.FadeOut);
        yield return new WaitForSeconds(FadeOutDuration);

        // ── Reloading ──
        SetPhase(DeathPhase.Reloading);

        // 读取当前活动存档
        string saveId = _saveService.ActiveSaveId;
        SaveData saveData = null;

        if (!string.IsNullOrEmpty(saveId))
            saveData = _saveService.Load(saveId);

        if (saveData != null)
        {
            _saveService.SetPendingLoad(saveData);
        }
        else
        {
            // 没有存档时按新游戏重置
            Debug.LogWarning("[DeathSequence] 无活动存档，将按新游戏状态重载");
            _saveService.ResetForNewGame();
        }

        // ���载场景
        var reloadTask = _sceneFlow.ReloadCurrentAsync();
        // 等待 Awaitable 完成
        while (!reloadTask.IsCompleted)
            yield return null;

        // 场景加载完毕，等一帧让所有 Start/Awake 执行完
        yield return null;

        // 黑屏最低停留时间，避免加载太快一���而过
        yield return new WaitForSecondsRealtime(ReloadHoldDuration);

        // ── FadeIn ──
        SetPhase(DeathPhase.FadeIn);
        yield return new WaitForSecondsRealtime(FadeInDuration);

        // ── 完成 ──
        SetPhase(DeathPhase.None);
    }

    private void SetPhase(DeathPhase phase)
    {
        CurrentPhase = phase;
        OnPhaseChanged?.Invoke(phase);
    }
}
