using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 存档栏位条目 UI。挂载在存档条目预制体上，
/// 显示存档摘要信息，点击时通过回调将 saveId 传回。
/// </summary>
public class SaveSlotEntryUI : MonoBehaviour
{
    [SerializeField] private TMP_Text displayNameText;
    [SerializeField] private TMP_Text saveTimeText;
    [SerializeField] private TMP_Text infoText;
    [SerializeField] private TMP_Text playedTimeText;
    [SerializeField] private Button button;

    private string _saveId;
    private Action<string> _onClicked;

    public void Setup(SaveHeader header, Action<string> onClicked)
    {
        _saveId = header.saveId;
        _onClicked = onClicked;

        displayNameText.text = header.displayName;
        saveTimeText.text = FormatTime(header.saveTime);
        infoText.text = $"HP {header.currentHp}/{header.maxHp}  {header.roomId}";

        string played = FormatPlayedTime(header.playedSeconds);
        if (playedTimeText != null)
            playedTimeText.text = $"游玩时长 {played}";
        else
            infoText.text += $"  时长 {played}";

        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(() => _onClicked?.Invoke(_saveId));
    }

    private static string FormatTime(string isoTime)
    {
        if (DateTime.TryParse(isoTime, out var dt))
            return dt.ToString("yyyy-MM-dd HH:mm");
        return isoTime;
    }

    private static string FormatPlayedTime(float seconds)
    {
        int total = Mathf.Max(0, Mathf.FloorToInt(seconds));
        int hours = total / 3600;
        int minutes = (total % 3600) / 60;
        int secs = total % 60;

        return $"{hours:D2}:{minutes:D2}:{secs:D2}";
    }
}
