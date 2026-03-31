using UnityEngine;

/// <summary>
/// 房间视觉裁剪标记。挂载在需要被房间边界裁剪的视差层对象上。
/// 自动将子级 SpriteRenderer 的材质替换为裁剪材质，
/// 并通过 MaterialPropertyBlock 设置裁剪矩形（来自父级 RoomController.clipRect）。
/// 可选的 Tint 颜色通过 Shader 属性 _Tint 应用，不依赖 SpriteRenderer.color。
/// </summary>
public class RoomClipTarget : MonoBehaviour
{
    [Tooltip("使用 Sprite-Lit-Clipped Shader 的材质")]
    [SerializeField] private Material clippedMaterial;

    [Header("Tint")]
    [Tooltip("着色（通过 Shader 属性应用，不受 MaterialPropertyBlock 与 sr.color 冲突影响）")]
    [SerializeField] private Color tint = Color.white;

    private static readonly int PropClipRect = Shader.PropertyToID("_ClipRect");
    private static readonly int PropClipEnabled = Shader.PropertyToID("_ClipEnabled");
    private static readonly int PropTint = Shader.PropertyToID("_Tint");

    private RoomController _room;
    private SpriteRenderer[] _renderers;
    private MaterialPropertyBlock _mpb;
    private bool _initialized;

    private void Awake()
    {
        _room = GetComponentInParent<RoomController>();
        _renderers = GetComponentsInChildren<SpriteRenderer>(true);
        _mpb = new MaterialPropertyBlock();

        if (clippedMaterial != null)
            AssignClippedMaterial();
    }

    private void Start()
    {
        _initialized = true;
        RefreshClip();
    }

    private void OnEnable()
    {
        if (_initialized)
            RefreshClip();
    }

    /// <summary>
    /// 将所有子级 SpriteRenderer 的 sharedMaterial 替换为裁剪材质。
    /// 仅替换使用默认 Sprite 材质的渲染器，跳过已使用自定义 Shader 的渲染器。
    /// </summary>
    private void AssignClippedMaterial()
    {
        foreach (var sr in _renderers)
        {
            if (sr.sharedMaterial == null) continue;

            string shaderName = sr.sharedMaterial.shader.name;
            bool isDefaultSprite = shaderName.Contains("Sprite") &&
                                   (shaderName.Contains("Default") || shaderName.Contains("Lit"));

            if (isDefaultSprite)
                sr.sharedMaterial = clippedMaterial;
        }
    }

    /// <summary>
    /// 从父级 RoomController 读取 clipRect 并写入 MaterialPropertyBlock。
    /// RoomManager 在房间切换时调用此方法。
    /// </summary>
    public void RefreshClip()
    {
        if (_room == null || _renderers == null) return;

        Vector4 clipVec = _room.ClipRectVector4;
        bool hasValidRect = _room.ClipRect.width > 0 && _room.ClipRect.height > 0;

        foreach (var sr in _renderers)
        {
            if (sr == null) continue;

            sr.GetPropertyBlock(_mpb);
            _mpb.SetVector(PropClipRect, clipVec);
            _mpb.SetFloat(PropClipEnabled, hasValidRect ? 1f : 0f);
            _mpb.SetColor(PropTint, tint);
            sr.SetPropertyBlock(_mpb);
        }
    }
}
