using UnityEngine;

/// <summary>
/// 可选组件，挂在 RoomRandomSFX 的点位 Transform 上。
/// 为该点位指定专属音效池，不配置时使用 RoomRandomSFX 的默认池。
/// </summary>
public class RoomSFXPoint : MonoBehaviour
{
    [SerializeField] private SFXClipEntry[] clips;

    public bool HasClips => clips != null && clips.Length > 0;

    public SFXClipEntry GetRandomClip()
    {
        return clips[Random.Range(0, clips.Length)];
    }

#if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.6f);
        Gizmos.DrawWireSphere(transform.position, 0.3f);
        Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.15f);
        Gizmos.DrawSphere(transform.position, 0.3f);
    }
#endif
}
