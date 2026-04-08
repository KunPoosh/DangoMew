using System;
using UnityEngine;

[Serializable]
public class AirAttackStepData
{
    [Header("Hit (% of base stats)")]
    public Vector2 attackSize = new(2.2f, 1.2f);
    public float attackPercent = 1.0f;
    public float poiseDamagePercent = 1.0f;
    public float impactPercent = 1.0f;
    public float forwardOffset = 1.2f;
    public float heightOffset = 0.2f;

    [Header("Hit Type")]
    public HitType hitType = HitType.Slash;

    [Header("Timing")]
    public float startup = 0.06f;
    public float recovery = 0.18f;

    [Header("Lunge")]
    public float lungeTime = 0f;
    public float lungeSpeed = 0f;

    [Header("SFX")]
    [Tooltip("音效触发时间点（从攻击开始算起），-1表示不触发")]
    public float sfxTriggerTime = 0f;

    [Header("Combo Window")]
    public float comboWindowOpenTime = 0.08f;
    public float comboWindowCloseTime = 0.18f;

    public float TotalDuration => startup + recovery;
}
