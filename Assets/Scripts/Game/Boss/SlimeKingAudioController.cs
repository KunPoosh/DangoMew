using UnityEngine;

/// <summary>
/// 史莱姆王音频控制器。
/// 挂在 SlimeKing Prefab 上，订阅 SlimeKingController 和 EnemyHealth 事件播放音效。
/// 通过 AudioService.Instance 访问（Boss 由 BossSpawnPoint 动态生成，不经过 VContainer）。
/// </summary>
public class SlimeKingAudioController : MonoBehaviour
{
    [Header("Idle")]
    [SerializeField] private SFXClipEntry idleClip;

    [Header("Movement")]
    [SerializeField] private SFXClipEntry jumpClip;
    [SerializeField] private SFXClipEntry landClip;

    [Header("Slam")]
    [Tooltip("下砸起跳")]
    [SerializeField] private SFXClipEntry slamStartClip;
    [Tooltip("下砸落地")]
    [SerializeField] private SFXClipEntry slamLandClip;

    [Header("Attack")]
    [Tooltip("投掷史莱姆")]
    [SerializeField] private SFXClipEntry throwSlimeClip;
    [Tooltip("发射粘液弹")]
    [SerializeField] private SFXClipEntry spitBarrageClip;

    [Header("Hit Reaction")]
    [Tooltip("普通命中（无硬直）")]
    [SerializeField] private SFXClipEntry hitClip;
    [Tooltip("轻硬直/重击硬直")]
    [SerializeField] private SFXClipEntry staggerClip;
    [Tooltip("破势击倒")]
    [SerializeField] private SFXClipEntry poiseBreakClip;

    [Header("Death")]
    [SerializeField] private SFXClipEntry deathClip;

    private SlimeKingController _boss;
    private EnemyHealth _health;

    private void Awake()
    {
        _boss = GetComponent<SlimeKingController>();
        _health = GetComponent<EnemyHealth>();
    }

    private void OnEnable()
    {
        if (_boss != null)
        {
            _boss.OnIdleSFX += OnIdle;
            _boss.OnJumpSFX += OnJump;
            _boss.OnLandSFX += OnLand;
            _boss.OnSlamStartSFX += OnSlamStart;
            _boss.OnSlamLandSFX += OnSlamLand;
            _boss.OnThrowSlimeSFX += OnThrowSlime;
            _boss.OnSpitBarrageSFX += OnSpitBarrage;
            _boss.OnDeathSFX += OnDeath;
        }

        if (_health != null)
            _health.OnHit += OnHitReaction;
    }

    private void OnDisable()
    {
        if (_boss != null)
        {
            _boss.OnIdleSFX -= OnIdle;
            _boss.OnJumpSFX -= OnJump;
            _boss.OnLandSFX -= OnLand;
            _boss.OnSlamStartSFX -= OnSlamStart;
            _boss.OnSlamLandSFX -= OnSlamLand;
            _boss.OnThrowSlimeSFX -= OnThrowSlime;
            _boss.OnSpitBarrageSFX -= OnSpitBarrage;
            _boss.OnDeathSFX -= OnDeath;
        }

        if (_health != null)
            _health.OnHit -= OnHitReaction;
    }

    private void OnIdle() => PlayEntry(idleClip);
    private void OnJump() => PlayEntry(jumpClip);
    private void OnLand() => PlayEntry(landClip);
    private void OnSlamStart() => PlayEntry(slamStartClip);
    private void OnSlamLand() => PlayEntry(slamLandClip);
    private void OnThrowSlime() => PlayEntry(throwSlimeClip);
    private void OnSpitBarrage() => PlayEntry(spitBarrageClip);
    private void OnDeath() => PlayEntry(deathClip);

    private void OnHitReaction(HitReaction reaction)
    {
        switch (reaction)
        {
            case HitReaction.None:
                PlayEntry(hitClip);
                break;
            case HitReaction.Stagger:
            case HitReaction.HeavyStagger:
                PlayEntry(staggerClip);
                break;
            case HitReaction.PoiseBreak:
                PlayEntry(poiseBreakClip);
                break;
        }
    }

    private void PlayEntry(SFXClipEntry entry)
    {
        if (entry.clip != null)
            AudioService.Instance?.PlaySFXAtPosition(entry.clip, entry.volume, transform.position);
    }
}
