using UnityEngine;
using System.Collections;

public class HitFlash : MonoBehaviour
{
    [SerializeField] private Renderer bodyRenderer;
    [SerializeField] private Color flashColor = Color.red;
    [SerializeField] private float flashTime = 0.12f;
    private Color _original;

    private void Awake()
    {
        if (bodyRenderer == null) bodyRenderer = GetComponentInChildren<Renderer>();
        if (bodyRenderer != null) _original = bodyRenderer.material.color;
    }

    public void Flash()
    {
        if (bodyRenderer == null) return;
        StopAllCoroutines();
        StartCoroutine(Routine());
    }

    private IEnumerator Routine()
    {
        bodyRenderer.material.color = flashColor;
        yield return new WaitForSeconds(flashTime);
        bodyRenderer.material.color = _original;
    }
}