using System.Collections;
using UnityEngine;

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
        if (targetRenderer == null) return;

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