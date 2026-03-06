using UnityEngine;

public class PlayerStateService
{
    public int MaxHp { get; private set; } = 5;
    public int CurrentHp { get; private set; } = 5;

    public bool HasDoubleJump { get; private set; }

    public void ResetForNewGame()
    {
        MaxHp = 5;
        CurrentHp = 5;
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

    public void UnlockDoubleJump()
    {
        HasDoubleJump = true;
    }
}