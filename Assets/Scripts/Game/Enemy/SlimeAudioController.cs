using UnityEngine;

/// <summary>
/// 史莱姆音频控制器。
/// 挂在Slime Prefab上，订阅SlimeController和EnemyHealth事件播放音效。
/// 通过AudioService.Instance访问（因为敌人是动态Instantiate生成的，不经过VContainer）。
/// </summary>
public class SlimeAudioController : MonoBehaviour
{
    [Header("Idle")]
    [SerializeField] private SFXClipEntry idleClip;

    [Header("Movement")]
    [SerializeField] private SFXClipEntry jumpClip;
    [SerializeField] private SFXClipEntry landClip;

    [Header("Hit Reaction")]
    [Tooltip("普通命中（无硬直）")]
    [SerializeField] private SFXClipEntry hitClip;
    [Tooltip("轻硬直/重击硬直")]
    [SerializeField] private SFXClipEntry staggerClip;
    [Tooltip("破势击倒")]
    [SerializeField] private SFXClipEntry poiseBreakClip;

    [Header("Death")]
    [SerializeField] private SFXClipEntry deathClip;

    private SlimeController _slime;
    private EnemyHealth _health;

    private void Awake()
    {
        _slime = GetComponent<SlimeController>();
        _health = GetComponent<EnemyHealth>();
    }

    private void OnEnable()
    {
        if (_slime != null)
        {
            _slime.OnIdleSFX += OnIdle;
            _slime.OnJumpSFX += OnJump;
            _slime.OnLandSFX += OnLand;
            _slime.OnDeathSFX += OnDeath;
        }

        if (_health != null)
            _health.OnHit += OnHitReaction;
    }

    private void OnDisable()
    {
        if (_slime != null)
        {
            _slime.OnIdleSFX -= OnIdle;
            _slime.OnJumpSFX -= OnJump;
            _slime.OnLandSFX -= OnLand;
            _slime.OnDeathSFX -= OnDeath;
        }

        if (_health != null)
            _health.OnHit -= OnHitReaction;
    }

    private void OnIdle() => PlayEntry(idleClip);
    private void OnJump() => PlayEntry(jumpClip);
    private void OnLand() => PlayEntry(landClip);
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
