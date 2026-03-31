using UnityEngine;

/// <summary>
/// 批量设置自身及子级所有 SpriteRenderer 的颜色。
/// 挂载在根节点上，在 Inspector 中调整 Tint 即可实时预览。
/// Awake 时在运行时也会应用一次，确保颜色在 MaterialPropertyBlock 设置前生效。
/// </summary>
[ExecuteAlways]
public class SpriteGroupTint : MonoBehaviour
{
    [SerializeField] private Color tint = Color.white;

    private void Awake()
    {
        ApplyTint();
    }

    private void OnValidate()
    {
        ApplyTint();
    }

    public void ApplyTint()
    {
        foreach (var sr in GetComponentsInChildren<SpriteRenderer>(true))
            sr.color = tint;
    }
}
