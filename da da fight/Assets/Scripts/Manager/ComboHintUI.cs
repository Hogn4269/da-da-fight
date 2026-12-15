using System.Text;
using PurrNet;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Screen-space overlay created at runtime. It is not parented under the GameScene
// camera canvas: that canvas is saved at zero scale with children pushed far back
// on z, and forcing a scale there hides the existing HUD.
public class ComboHintUI : MonoBehaviour
{
    static readonly Color ReadyText = new Color(1f, 0.82f, 0.28f);
    static readonly Color ActiveText = new Color(0.45f, 1f, 1f);
    static readonly Color ReadyBack = new Color(0.09f, 0.07f, 0.02f, 0.9f);
    static readonly Color ActiveBack = new Color(0.02f, 0.1f, 0.12f, 0.9f);

    RectTransform _canvasRect;
    GameObject _panel;
    Image _background;
    TMP_Text _label;
    string _shown = string.Empty;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != "GameScene")
            return;
        if (FindFirstObjectByType<ComboHintUI>() != null)
            return;

        var host = new GameObject("ComboHintUI");
        host.AddComponent<ComboHintUI>();
    }

    void Awake()
    {
        BuildOverlay();
    }

    void LateUpdate()
    {
        KeepOverlayInFrontOfCamera();

        if (RunOver() || _label == null)
        {
            SetVisible(false);
            return;
        }

        bool auraActive = false;
        bool auraReady = false;
        bool explosiveActive = false;
        bool explosiveReady = false;
        Evaluate(ref auraActive, ref auraReady, ref explosiveActive, ref explosiveReady);

        if (!auraActive && !auraReady && !explosiveActive && !explosiveReady)
        {
            SetVisible(false);
            return;
        }

        var body = new StringBuilder(96);
        AppendLine(body, "Aura combo", auraActive, auraReady);
        AppendLine(body, "Explosive shotgun", explosiveActive, explosiveReady);

        string next = body.ToString().TrimEnd();
        bool anyActive = auraActive || explosiveActive;
        if (next != _shown)
        {
            _shown = next;
            _label.text = next;
            float height = 64f;
            if (_label.font != null)
            {
                _label.ForceMeshUpdate();
                height = Mathf.Max(52f, _label.preferredHeight + 20f);
            }
            var panelRect = (RectTransform)_panel.transform;
            panelRect.sizeDelta = new Vector2(540f, height);
        }

        _background.color = anyActive ? ActiveBack : ReadyBack;
        SetVisible(true);
    }

    static void Evaluate(ref bool auraActive, ref bool auraReady, ref bool explosiveActive, ref bool explosiveReady)
    {
        int living = 0;
        int auraMax = 0;

        foreach (var health in PlayerHealth.allPlayers.Values)
        {
            if (health == null || health.isDowned)
                continue;

            var handler = health.GetComponent<AttackHandler>();
            if (handler == null)
                continue;

            living++;
            if (handler.AuraAtMax)
                auraMax++;
            if (handler.AuraComboActive)
                auraActive = true;
            if (handler.ExplosiveShotgunActive)
                explosiveActive = true;
        }

        // Same max-level gate the host uses. Distance stays inside the synced flags.
        auraReady = !auraActive && living >= 2 && auraMax >= 2;

        if (explosiveActive)
            return;

        foreach (var shooterHealth in PlayerHealth.allPlayers.Values)
        {
            if (shooterHealth == null || shooterHealth.isDowned)
                continue;

            var shooter = shooterHealth.GetComponent<AttackHandler>();
            if (shooter == null || !shooter.ShotgunAtMax)
                continue;

            foreach (var otherHealth in PlayerHealth.allPlayers.Values)
            {
                if (otherHealth == null || otherHealth == shooterHealth || otherHealth.isDowned)
                    continue;

                var other = otherHealth.GetComponent<AttackHandler>();
                if (other != null && other.FireballAtMax)
                {
                    explosiveReady = true;
                    return;
                }
            }
        }
    }

    static void AppendLine(StringBuilder body, string name, bool active, bool ready)
    {
        if (!active && !ready)
            return;
        if (body.Length > 0)
            body.Append('\n');

        string hex = ColorUtility.ToHtmlStringRGB(active ? ActiveText : ReadyText);
        string mark = active ? "●" : "○";
        string state = active ? "active" : "ready";
        body.Append("<color=#").Append(hex).Append('>').Append(mark).Append("  ")
            .Append(name).Append(' ').Append(state).Append("</color>");
    }

    void BuildOverlay()
    {
        var canvasGo = new GameObject("ComboHintCanvas", typeof(RectTransform));
        canvasGo.transform.SetParent(transform, false);

        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30;
        canvas.pixelPerfect = false;

        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        _canvasRect = canvasGo.GetComponent<RectTransform>();
        _canvasRect.localPosition = Vector3.zero;
        _canvasRect.localRotation = Quaternion.identity;

        _panel = new GameObject("ComboHintPanel", typeof(RectTransform));
        _panel.transform.SetParent(_canvasRect, false);
        var panelRect = (RectTransform)_panel.transform;
        panelRect.anchorMin = new Vector2(0f, 1f);
        panelRect.anchorMax = new Vector2(0f, 1f);
        panelRect.pivot = new Vector2(0f, 1f);
        panelRect.anchoredPosition = new Vector2(24f, -188f);
        panelRect.sizeDelta = new Vector2(540f, 56f);
        panelRect.localRotation = Quaternion.identity;
        panelRect.localScale = Vector3.one;
        panelRect.localPosition = new Vector3(panelRect.localPosition.x, panelRect.localPosition.y, 0f);

        _background = _panel.AddComponent<Image>();
        _background.color = ReadyBack;
        _background.raycastTarget = false;

        var labelGo = new GameObject("ComboHintLabel", typeof(RectTransform));
        labelGo.transform.SetParent(panelRect, false);
        var labelRect = (RectTransform)labelGo.transform;
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = new Vector2(14f, 6f);
        labelRect.offsetMax = new Vector2(-14f, -6f);
        labelRect.localScale = Vector3.one;
        labelRect.localRotation = Quaternion.identity;

        _label = labelGo.AddComponent<TextMeshProUGUI>();
        var font = FindFont();
        if (font != null)
            _label.font = font;
        _label.fontSize = 26f;
        _label.fontStyle = FontStyles.Bold;
        _label.alignment = TextAlignmentOptions.MidlineLeft;
        _label.textWrappingMode = TextWrappingModes.Normal;
        _label.overflowMode = TextOverflowModes.Overflow;
        _label.color = ReadyText;
        _label.raycastTarget = false;
        _label.text = string.Empty;

        _panel.SetActive(false);
    }

    void KeepOverlayInFrontOfCamera()
    {
        if (_canvasRect == null)
            return;

        var pos = _canvasRect.localPosition;
        if (pos.z > 0.01f || pos.z < -0.01f)
            _canvasRect.localPosition = new Vector3(pos.x, pos.y, 0f);

        // Overlay canvases saved at zero scale never draw. Keep this one at a real size.
        if (_canvasRect.localScale.sqrMagnitude < 0.0001f)
            _canvasRect.localScale = Vector3.one;
    }

    void SetVisible(bool visible)
    {
        if (_panel != null && _panel.activeSelf != visible)
            _panel.SetActive(visible);
        if (!visible)
            _shown = string.Empty;
    }

    static bool RunOver()
    {
        return InstanceHandler.TryGetInstance(out GameManager game) && game.IsRunOver;
    }

    static TMP_FontAsset FindFont()
    {
        var texts = FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var text in texts)
        {
            if (text != null && text.font != null)
                return text.font;
        }

        return TMP_Settings.defaultFontAsset;
    }
}
