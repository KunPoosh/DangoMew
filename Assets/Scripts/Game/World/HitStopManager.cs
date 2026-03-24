using System.Collections;
using UnityEngine;

/// <summary>
/// 全局命中停顿管理器。
/// 通过短暂冻结 Time.timeScale 实现"卡肉"打击感。
/// 同帧多次调用取最长时长；兼容背包暂停（timeScale 已为 0 时跳过）。
/// </summary>
public class HitStopManager : MonoBehaviour
{
    public static HitStopManager Instance { get; private set; }

    private Coroutine _activeStop;
    private float _savedTimeScale = 1f;
    private float _stopEndRealtime;

    private void Awake() => Instance = this;
    private void OnDestroy() { if (Instance == this) Instance = null; }

    public void Play(float duration)
    {
        if (duration <= 0f) return;

        float newEnd = Time.realtimeSinceStartup + duration;

        if (_activeStop != null)
        {
            if (newEnd <= _stopEndRealtime) return;
            StopCoroutine(_activeStop);
        }
        else
        {
            _savedTimeScale = Time.timeScale;
            if (_savedTimeScale <= 0f) return;
        }

        _stopEndRealtime = newEnd;
        Time.timeScale = 0f;
        _activeStop = StartCoroutine(StopRoutine(duration));
    }

    private IEnumerator StopRoutine(float duration)
    {
        yield return new WaitForSecondsRealtime(duration);
        Time.timeScale = _savedTimeScale;
        _activeStop = null;
    }
}
