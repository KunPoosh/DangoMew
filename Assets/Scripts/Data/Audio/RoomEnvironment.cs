/// <summary>
/// 房间环境类型，决定播放哪首区域BGM。
/// 同环境房间切换时BGM不中断，不同环境切换时交叉淡化。
/// </summary>
public enum RoomEnvironment
{
    None,
    Grassland,
    Cave,
    Forest,
    Castle,
    Ruins,
    Swamp,
    Village
}
