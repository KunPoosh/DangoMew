using UnityEngine;

/// <summary>
/// 玩家跨场景状态服务。
/// 当前负责保存 HP、坚韧值和能力解锁状态。
/// </summary>
public class PlayerStateService
{
    public int MaxHp { get; private set; } = 100;
    public int CurrentHp { get; private set; } = 100;

    public float BaseToughness { get; private set; } = 20f;
    public float CurrentToughness { get; private set; } = 20f;

    public bool HasDoubleJump { get; private set; }

    public void ResetForNewGame()
    {
        MaxHp = 100;
        CurrentHp = 100;
        BaseToughness = 20f;
        CurrentToughness = 20f;
        HasDoubleJump = false;
    }

    public void SetHp(int value)
    {
        CurrentHp = Mathf.Clamp(value, 0, MaxHp);
    }

    public void ChangeHp(int delta)
    {
        SetHp(CurrentHp + delta);
    }

    public void SetToughness(float value)
    {
        CurrentToughness = Mathf.Max(0f, value);
    }

    public void ChangeToughness(float delta)
    {
        SetToughness(CurrentToughness + delta);
    }

    public void UnlockDoubleJump()
    {
        HasDoubleJump = true;
    }
}
