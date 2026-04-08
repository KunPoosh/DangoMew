using UnityEngine;

/// <summary>
/// 地面材质类型。用于匹配脚步音效。
/// </summary>
public enum GroundMaterialType
{
    Stone,
    Grass,
    Wood,
    Sand,
    Metal
}

/// <summary>
/// 地面材质标记。挂在 Tilemap 或地面 Collider 上，标识该地面的材质类型。
/// </summary>
public class GroundMaterial : MonoBehaviour
{
    [SerializeField] private GroundMaterialType materialType = GroundMaterialType.Stone;

    public GroundMaterialType MaterialType => materialType;
}
