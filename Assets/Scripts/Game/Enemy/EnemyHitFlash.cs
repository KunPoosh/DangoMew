using System.Collections;
using UnityEngine;

/// <summary>
/// 敌人受击闪白效果。
/// 通过短时间修改 SpriteRenderer 颜色来增强命中反馈。
/// </summary>
public class EnemyHitFlash : MonoBehaviour
{
    [SerializeField] private SpriteRenderer targetRenderer;
    [SerializeField] private Color flashColor = Color.white;
    [SerializeField] private float flashDuration = 0.08f;

    private Color _originalColor;
    private Coroutine _flashRoutine;

    private void Awake()
    {
        if (targetRenderer != null)
        {
            _originalColor = targetRenderer.color;
        }
    }

    public void PlayFlash()
    {
        if (targetRenderer == null)
            return;

        // 如果上一次闪白还没结束，就中断后重新播放。
        if (_flashRoutine != null)
        {
            StopCoroutine(_flashRoutine);
        }

        _flashRoutine = StartCoroutine(FlashRoutine());
    }

    private IEnumerator FlashRoutine()
    {
        targetRenderer.color = flashColor;
        yield return new WaitForSeconds(flashDuration);
        targetRenderer.color = _originalColor;
        _flashRoutine = null;
    }
}
