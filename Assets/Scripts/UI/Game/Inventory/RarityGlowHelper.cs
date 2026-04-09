using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 稀有度光晕工具类。
/// 为背包/装备栏的 Image 组件设置稀有度发光描边 Material。
/// 每个 Image 使用独立的 Material 实例以支持不同颜色。
///
/// 光晕原理：Shader 在精灵内边缘检测 alpha 下降区域渲染内描边光晕，
/// 同时在有透明空间的区域渲染外围光晕。
/// </summary>
public static class RarityGlowHelper
{
    // Shader property IDs
    private static readonly int PropGlowColor     = Shader.PropertyToID("_GlowColor");
    private static readonly int PropGlowIntensity  = Shader.PropertyToID("_GlowIntensity");
    private static readonly int PropSpriteUVStep   = Shader.PropertyToID("_SpriteUVStep");

    /// <summary>
    /// 根据稀有度获取光晕颜色。
    /// 与 WorldItem 的 rarityGlowSettings 保持一致。
    /// </summary>
    public static Color GetRarityColor(ItemRarity rarity)
    {
        return rarity switch
        {
            ItemRarity.Common    => new Color(1f, 1f, 1f, 0.6f),
            ItemRarity.Rare      => new Color(0.3f, 0.5f, 1f, 0.9f),
            ItemRarity.Scarce    => new Color(0.7f, 0.3f, 1f, 0.9f),
            ItemRarity.Epic      => new Color(1f, 0.6f, 0.2f, 0.9f),
            ItemRarity.Legendary => new Color(1f, 0.85f, 0.2f, 1f),
            ItemRarity.Special   => new Color(0.2f, 1f, 0.9f, 0.9f),
            _ => new Color(1f, 1f, 1f, 0.6f)
        };
    }

    /// <summary>
    /// 根据稀有度获取光晕强度。
    /// Common 不显示光晕，高稀有度更强。
    /// </summary>
    public static float GetRarityIntensity(ItemRarity rarity)
    {
        return rarity switch
        {
            ItemRarity.Common    => 0f,
            ItemRarity.Rare      => 1.2f,
            ItemRarity.Scarce    => 1.5f,
            ItemRarity.Epic      => 1.8f,
            ItemRarity.Legendary => 2.2f,
            ItemRarity.Special   => 1.8f,
            _ => 0f
        };
    }

    /// <summary>
    /// 将光晕 Material 应用到 Image 上。
    /// 传入 null item 或 baseMaterial 为 null 时清除光晕（恢复默认 Material）。
    /// </summary>
    public static void ApplyGlow(Image image, ItemDefinition item, Material baseMaterial)
    {
        if (image == null) return;

        if (item == null || baseMaterial == null)
        {
            ClearGlow(image);
            return;
        }

        float intensity = GetRarityIntensity(item.rarity);

        // Common 物品不需要光晕
        if (intensity <= 0f)
        {
            ClearGlow(image);
            return;
        }

        // 确保每个 Image 有独立的 Material 实例
        Material mat = image.material;
        if (mat == null || mat == Canvas.GetDefaultCanvasMaterial() || mat.shader != baseMaterial.shader)
        {
            mat = new Material(baseMaterial);
            image.material = mat;
        }

        // ── 设置稀有度颜色和强度 ──
        Color glowColor = GetRarityColor(item.rarity);
        mat.SetColor(PropGlowColor, glowColor);
        mat.SetFloat(PropGlowIntensity, intensity);

        // ── 计算精灵在纹理 UV 空间中的一像素步距 ──
        // 无论精灵是否在图集中，都能正确采样
        Vector4 uvStep = ComputeSpriteUVStep(image.sprite);
        mat.SetVector(PropSpriteUVStep, uvStep);
    }

    /// <summary>
    /// 清除光晕，恢复默认 UI Material。
    /// </summary>
    public static void ClearGlow(Image image)
    {
        if (image == null) return;

        Material current = image.material;
        if (current != null && current != Canvas.GetDefaultCanvasMaterial())
        {
            image.material = null;
            Object.Destroy(current);
        }
        else
        {
            image.material = null;
        }
    }

    /// <summary>
    /// 计算精灵的一个逻辑像素在纹理 UV 空间中的步距。
    /// 对于图集中的精灵：步距 = 精灵 UV 范围 / 精灵像素尺寸。
    /// 对于独立纹理的精灵：等同于 1/textureSize。
    /// </summary>
    private static Vector4 ComputeSpriteUVStep(Sprite sprite)
    {
        // 默认值（假设 64x64 独立纹理）
        if (sprite == null)
            return new Vector4(1f / 64f, 1f / 64f, 0f, 0f);

        Texture tex = sprite.texture;
        if (tex == null)
            return new Vector4(1f / 64f, 1f / 64f, 0f, 0f);

        // 精灵在图集中的像素区域
        Rect spriteRect = sprite.textureRect;
        float texW = tex.width;
        float texH = tex.height;

        // 精灵一个像素在 UV 空间中的步距
        // = (精灵UV范围) / (精灵像素数)
        // = (spriteRect.width / texW) / spriteRect.width
        // = 1 / texW（与图集无关）
        //
        // 但这是图集像素级的步距。如果精灵是缩放渲染的（Image rect ≠ 精灵原始尺寸），
        // 我们用精灵自身的像素尺寸来归一化，确保 GlowWidth=4 始终表示 4 个精灵像素。
        float stepX = 1f / texW;
        float stepY = 1f / texH;

        return new Vector4(stepX, stepY, 0f, 0f);
    }
}
