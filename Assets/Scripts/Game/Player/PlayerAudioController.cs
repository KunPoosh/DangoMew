using System;
using System.Collections.Generic;
using UnityEngine;
using VContainer;

/// <summary>
/// 玩家音频控制器。
/// 挂在Player Prefab上，订阅自身事件，直接引用AudioClip播放。
/// </summary>
public class PlayerAudioController : MonoBehaviour
{
    [Header("Ground Attack SFX (按连段索引，每段独立配置)")]
    [SerializeField] private SFXClipEntry[] groundAttackEntries;

    [Header("Air Attack SFX (按连段索引，每段独立配置)")]
    [SerializeField] private SFXClipEntry[] airAttackEntries;

    [Header("Movement")]
    [SerializeField] private SFXClipEntry jumpEntry = new() { volume = 1f };

    [Header("Footstep SFX")]
    [SerializeField] private FootstepMaterialSFX[] footstepMaterials;
    [SerializeField] private SFXClipEntry footstepFallback = new() { volume = 0.4f };

    [Header("Footstep Ground Check")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float groundCheckRadius = 0.15f;
    [SerializeField] private LayerMask groundLayer;

    [Header("Combat — Hit Reaction")]
    [SerializeField] private SFXClipEntry lightHitEntry = new() { volume = 1f };
    [SerializeField] private SFXClipEntry heavyHitEntry = new() { volume = 1f };
    [SerializeField] private SFXClipEntry launchHitEntry = new() { volume = 1f };

    [Header("Death")]
    [SerializeField] private SFXClipEntry deathEntry = new() { volume = 1f };
    [Tooltip("死亡时 BGM 渐出时长")]
    [SerializeField] private float deathBGMFadeOutDuration = 0.5f;

    [Header("Item Pickup — Default")]
    [SerializeField] private SFXClipEntry pickupDefault = new() { volume = 1f };

    [Header("Item Pickup — Per-Item Override")]
    [Tooltip("为特定物品ID指定专属拾取音效，未匹配时使用上方默认。")]
    [SerializeField] private ItemPickupSFXOverride[] pickupOverrides;

    private AudioService _audio;
    private GameAudioController _gameAudio;
    private PlayerAttack _playerAttack;
    private PlayerController _playerController;
    private PlayerHealth _playerHealth;

    private Dictionary<string, SFXClipEntry> _pickupOverrideMap;

    [Inject]
    public void Construct(AudioService audio, GameAudioController gameAudio)
    {
        _audio = audio;
        _gameAudio = gameAudio;
    }

    private void Awake()
    {
        _playerAttack = GetComponent<PlayerAttack>();
        _playerController = GetComponent<PlayerController>();
        _playerHealth = GetComponent<PlayerHealth>();

        // 构建查找表
        BuildFootstepMap();
        _pickupOverrideMap = new Dictionary<string, SFXClipEntry>();
        if (pickupOverrides != null)
        {
            foreach (var entry in pickupOverrides)
            {
                if (!string.IsNullOrEmpty(entry.itemId) && entry.sfx.clip != null)
                    _pickupOverrideMap[entry.itemId] = entry.sfx;
            }
        }
    }

    private void OnEnable()
    {
        if (_playerAttack != null)
            _playerAttack.OnAttackSFXTriggered += OnAttackSFX;

        if (_playerController != null)
            _playerController.OnJumped += OnJumped;

        if (_playerHealth != null)
        {
            _playerHealth.OnLightHit += OnLightHit;
            _playerHealth.OnHeavyHit += OnHeavyHit;
            _playerHealth.OnLaunchHit += OnLaunchHit;
            _playerHealth.OnDied += OnDied;
        }

        WorldItem.OnPickedUp += OnItemPickedUp;
    }

    private void OnDisable()
    {
        if (_playerAttack != null)
            _playerAttack.OnAttackSFXTriggered -= OnAttackSFX;

        if (_playerController != null)
            _playerController.OnJumped -= OnJumped;

        if (_playerHealth != null)
        {
            _playerHealth.OnLightHit -= OnLightHit;
            _playerHealth.OnHeavyHit -= OnHeavyHit;
            _playerHealth.OnLaunchHit -= OnLaunchHit;
            _playerHealth.OnDied -= OnDied;
        }

        WorldItem.OnPickedUp -= OnItemPickedUp;
    }

    // ── 事件回调 ──

    private void OnAttackSFX(AttackSFXEventArgs args)
    {
        if (_audio == null) return;

        SFXClipEntry[] entries = args.attackMode == 0 ? groundAttackEntries : airAttackEntries;

        if (entries == null || args.comboIndex < 0 || args.comboIndex >= entries.Length)
            return;

        PlayEntry(entries[args.comboIndex]);
    }

    private void OnJumped()
    {
        PlayEntry(jumpEntry);
    }

    private void OnLightHit() => PlayEntry(lightHitEntry);
    private void OnHeavyHit() => PlayEntry(heavyHitEntry);
    private void OnLaunchHit() => PlayEntry(launchHitEntry);

    private void OnDied()
    {
        PlayEntry(deathEntry);
        _gameAudio?.FadeOutImmediate(deathBGMFadeOutDuration);
    }


    private void OnItemPickedUp(ItemPickupEventArgs args)
    {
        if (_pickupOverrideMap.TryGetValue(args.itemId, out var overrideEntry))
            PlayEntry(overrideEntry);
        else
            PlayEntry(pickupDefault);
    }

    // ── Footstep ──

    private Dictionary<GroundMaterialType, FootstepMaterialSFX> _footstepMap;

    private void BuildFootstepMap()
    {
        _footstepMap = new Dictionary<GroundMaterialType, FootstepMaterialSFX>();
        if (footstepMaterials == null) return;

        foreach (var entry in footstepMaterials)
        {
            if (entry.clips != null && entry.clips.Length > 0)
                _footstepMap[entry.materialType] = entry;
        }
    }

    /// <summary>
    /// 由 FootstepEventRelay（动画事件）调用。
    /// 检测脚下地面材质，播放对应的脚步音效。
    /// </summary>
    public void PlayFootstep()
    {
        if (_audio == null) return;

        var material = DetectGroundMaterial();
        if (_footstepMap != null && _footstepMap.TryGetValue(material, out var entry))
        {
            var clip = entry.clips[UnityEngine.Random.Range(0, entry.clips.Length)];
            _audio.PlaySFX(clip, entry.volume);
        }
        else if (footstepFallback.clip != null)
        {
            _audio.PlaySFX(footstepFallback.clip, footstepFallback.volume);
        }
    }

    private GroundMaterialType DetectGroundMaterial()
    {
        if (groundCheck == null) return GroundMaterialType.Stone;

        var hit = Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer);
        if (hit != null)
        {
            var gm = hit.GetComponent<GroundMaterial>();
            if (gm != null)
                return gm.MaterialType;
        }

        return GroundMaterialType.Stone;
    }

    // ── Helper ──

    private void PlayEntry(SFXClipEntry entry)
    {
        if (_audio != null && entry.clip != null)
            _audio.PlaySFX(entry.clip, entry.volume);
    }
}

/// <summary>音效条目：AudioClip + 独立音量。</summary>
[Serializable]
public struct SFXClipEntry
{
    public AudioClip clip;
    [Range(0f, 1f)] public float volume;
}

/// <summary>物品拾取音效覆盖：按itemId指定专属音效。</summary>
[Serializable]
public struct ItemPickupSFXOverride
{
    [Tooltip("物品ID (对应ItemDefinition.itemId)")]
    public string itemId;
    public SFXClipEntry sfx;
}

/// <summary>地面材质对应的脚步音效组。</summary>
[Serializable]
public struct FootstepMaterialSFX
{
    public GroundMaterialType materialType;
    [Tooltip("同一材质的多个随机音效，避免重复感")]
    public AudioClip[] clips;
    [Range(0f, 1f)] public float volume;
}
