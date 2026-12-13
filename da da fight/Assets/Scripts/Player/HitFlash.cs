using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class HitFlash : MonoBehaviour
{
    [SerializeField] private Renderer bodyRenderer;
    [SerializeField] private Color flashColor = new Color(1f, 0.08f, 0.08f, 1f);
    [SerializeField] private float flashTime = 0.12f;

    private struct Slot
    {
        public Material Material;
        public Color BaseColor;
        public Color Color;
        public bool HasBase;
        public bool HasColor;
        public bool HasEmission;
    }

    private Slot[] _slots;
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

    private void Awake()
    {
        var renderers = new List<Renderer>();
        if (bodyRenderer != null)
            renderers.Add(bodyRenderer);

        foreach (var renderer in GetComponentsInChildren<Renderer>(true))
        {
            if (renderer is not MeshRenderer && renderer is not SkinnedMeshRenderer)
                continue;
            if (renderer.gameObject.name.IndexOf("Aura", System.StringComparison.OrdinalIgnoreCase) >= 0)
                continue;
            if (!renderers.Contains(renderer))
                renderers.Add(renderer);
        }

        _slots = new Slot[renderers.Count];
        for (int i = 0; i < renderers.Count; i++)
        {
            var material = renderers[i].material;
            bool hasBase = material.HasProperty(BaseColorId);
            bool hasColor = material.HasProperty(ColorId);
            bool hasEmission = material.HasProperty(EmissionId);
            if (hasEmission)
                material.EnableKeyword("_EMISSION");

            _slots[i] = new Slot
            {
                Material = material,
                HasBase = hasBase,
                HasColor = hasColor,
                HasEmission = hasEmission,
                BaseColor = hasBase ? material.GetColor(BaseColorId) : Color.white,
                Color = hasColor ? material.GetColor(ColorId) : Color.white
            };
        }
    }

    public void Flash()
    {
        if (_slots == null || _slots.Length == 0) return;
        StopAllCoroutines();
        StartCoroutine(Routine());
    }

    private IEnumerator Routine()
    {
        Paint(flashColor, flashColor);
        yield return new WaitForSecondsRealtime(flashTime);
        Restore();
    }

    private void Paint(Color color, Color emission)
    {
        for (int i = 0; i < _slots.Length; i++)
        {
            var slot = _slots[i];
            if (slot.Material == null) continue;
            if (slot.HasBase) slot.Material.SetColor(BaseColorId, color);
            if (slot.HasColor) slot.Material.SetColor(ColorId, color);
            if (slot.HasEmission) slot.Material.SetColor(EmissionId, emission);
        }
    }

    private void Restore()
    {
        if (_slots == null) return;
        for (int i = 0; i < _slots.Length; i++)
        {
            var slot = _slots[i];
            if (slot.Material == null) continue;
            if (slot.HasBase) slot.Material.SetColor(BaseColorId, slot.BaseColor);
            if (slot.HasColor) slot.Material.SetColor(ColorId, slot.Color);
            if (slot.HasEmission) slot.Material.SetColor(EmissionId, Color.black);
        }
    }

    private void OnDisable()
    {
        Restore();
    }
}
