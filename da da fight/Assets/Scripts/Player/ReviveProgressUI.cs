using PurrNet;
using UnityEngine;
using UnityEngine.UI;

// World-space bar above a downed player. Each machine builds its own copy and
// reads the owner's synced progress, so both players see the same fill.
public class ReviveProgressUI : MonoBehaviour
{
    const float BarHeight = 2.32f;
    const float BarScale = 0.01f;

    PlayerHealth _health;
    RectTransform _bar;
    RectTransform _fillRect;
    Image _fill;
    bool _built;

    public static void Attach(PlayerHealth health)
    {
        if (health == null)
            return;
        if (health.GetComponentInChildren<ReviveProgressUI>(true) != null)
            return;

        var host = new GameObject("ReviveProgress");
        host.transform.SetParent(health.transform, false);
        host.transform.localPosition = Vector3.zero;
        host.transform.localRotation = Quaternion.identity;
        host.transform.localScale = Vector3.one;
        host.AddComponent<ReviveProgressUI>();
    }

    void Awake()
    {
        _health = GetComponentInParent<PlayerHealth>();
        BuildBar();
    }

    void LateUpdate()
    {
        if (!_built || _health == null)
            return;

        bool show = _health.isDowned && !RunOver();
        if (_bar.gameObject.activeSelf != show)
            _bar.gameObject.SetActive(show);
        if (!show)
            return;

        float progress = Mathf.Clamp01(_health.ReviveProgress01);
        _fill.enabled = progress > 0.001f;
        _fillRect.anchorMax = new Vector2(progress, 1f);

        var camera = Camera.main;
        if (camera != null)
            _bar.rotation = camera.transform.rotation;

        var local = _bar.localPosition;
        var scale = _bar.localScale;
        if (Mathf.Abs(local.z) > 0.01f || scale.x < 0.001f || scale.x > 0.05f)
        {
            _bar.localPosition = new Vector3(0f, BarHeight, 0f);
            _bar.localScale = Vector3.one * BarScale;
        }
    }

    void BuildBar()
    {
        var barGo = new GameObject("ReviveBar", typeof(RectTransform));
        barGo.transform.SetParent(transform, false);
        barGo.layer = 5;

        var canvas = barGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 8;

        var scaler = barGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
        scaler.dynamicPixelsPerUnit = 2f;

        _bar = barGo.GetComponent<RectTransform>();
        _bar.pivot = new Vector2(0.5f, 0.5f);
        _bar.sizeDelta = new Vector2(92f, 36f);
        _bar.localPosition = new Vector3(0f, BarHeight, 0f);
        _bar.localRotation = Quaternion.identity;
        _bar.localScale = Vector3.one * BarScale;

        var labelGo = new GameObject("Label", typeof(RectTransform));
        labelGo.transform.SetParent(_bar, false);
        labelGo.layer = 5;
        var labelRect = (RectTransform)labelGo.transform;
        labelRect.anchorMin = new Vector2(0f, 1f);
        labelRect.anchorMax = new Vector2(1f, 1f);
        labelRect.pivot = new Vector2(0.5f, 1f);
        labelRect.sizeDelta = new Vector2(0f, 16f);
        labelRect.anchoredPosition = Vector2.zero;
        labelRect.localScale = Vector3.one;

        var label = labelGo.AddComponent<Text>();
        label.font = BuiltinFont();
        label.text = "Revive";
        label.fontStyle = FontStyle.Bold;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = Color.white;
        label.fontSize = 14;
        label.raycastTarget = false;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.verticalOverflow = VerticalWrapMode.Overflow;

        var trackGo = new GameObject("Track", typeof(RectTransform));
        trackGo.transform.SetParent(_bar, false);
        trackGo.layer = 5;
        var track = (RectTransform)trackGo.transform;
        track.anchorMin = new Vector2(0f, 0f);
        track.anchorMax = new Vector2(1f, 0f);
        track.pivot = new Vector2(0.5f, 0f);
        track.sizeDelta = new Vector2(0f, 14f);
        track.anchoredPosition = Vector2.zero;
        track.localScale = Vector3.one;

        var trackImage = trackGo.AddComponent<Image>();
        trackImage.color = new Color(0.05f, 0.05f, 0.05f, 0.9f);
        trackImage.raycastTarget = false;

        var fillGo = new GameObject("Fill", typeof(RectTransform));
        fillGo.transform.SetParent(track, false);
        fillGo.layer = 5;
        _fillRect = (RectTransform)fillGo.transform;
        _fillRect.anchorMin = Vector2.zero;
        _fillRect.anchorMax = new Vector2(0f, 1f);
        _fillRect.offsetMin = Vector2.zero;
        _fillRect.offsetMax = Vector2.zero;
        _fillRect.localScale = Vector3.one;

        _fill = fillGo.AddComponent<Image>();
        _fill.color = new Color(0.25f, 0.95f, 0.45f, 1f);
        _fill.raycastTarget = false;
        _fill.enabled = false;

        _built = true;
        barGo.SetActive(false);
    }

    static Font BuiltinFont()
    {
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null)
            font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        return font;
    }

    static bool RunOver()
    {
        return InstanceHandler.TryGetInstance(out GameManager game) && game.IsRunOver;
    }
}
