using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// Adds the combo note above the existing How to Play lines. The numbered
// text stays where it is; this object only uses the gap over that block.
public class HowToPlayComboNote : MonoBehaviour
{
    const string Note =
        "Combos need both skills at max level and both players standing close.\n" +
        "Aura combo: both players have max Aura and stand close.\n" +
        "Explosive shotgun: one has max Shotgun, the other has max Fireball, and they stand close.";

    TMP_Text _list;
    TMP_Text _note;
    float _placedHeight;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        var panel = FindPanel();
        if (panel == null || panel.transform.Find("ComboHowToNote") != null)
            return;

        TMP_Text list = null;
        foreach (var text in panel.GetComponentsInChildren<TMP_Text>(true))
        {
            if (text != null && text.text != null && text.text.Contains("Host Game"))
            {
                list = text;
                break;
            }
        }

        if (list == null)
            return;

        var go = new GameObject("ComboHowToNote", typeof(RectTransform));
        go.transform.SetParent(panel.transform, false);
        var note = go.AddComponent<TextMeshProUGUI>();
        note.font = list.font;
        note.fontSharedMaterial = list.fontSharedMaterial;
        note.text = Note;
        note.fontStyle = FontStyles.Bold;
        note.color = Color.white;
        note.alignment = TextAlignmentOptions.TopLeft;
        note.textWrappingMode = TextWrappingModes.Normal;
        note.overflowMode = TextOverflowModes.Overflow;
        note.enableAutoSizing = true;
        note.fontSizeMin = 10f;
        note.fontSizeMax = 15f;
        note.raycastTarget = false;

        var view = go.AddComponent<HowToPlayComboNote>();
        view._list = list;
        view._note = note;
    }

    static GameObject FindPanel()
    {
        var panels = FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var transform in panels)
        {
            if (transform.name == "Panel_HowToPlay")
                return transform.gameObject;
        }

        return null;
    }

    void OnEnable()
    {
        _placedHeight = 0f;
    }

    void LateUpdate()
    {
        var panel = transform.parent as RectTransform;
        if (panel == null || panel.rect.height < 10f)
            return;
        if (Mathf.Abs(panel.rect.height - _placedHeight) < 1f)
            return;
        if (PlaceAboveList())
            _placedHeight = panel.rect.height;
    }

    bool PlaceAboveList()
    {
        if (_list == null || _note == null)
            return true;

        var panel = transform.parent as RectTransform;
        var noteRect = (RectTransform)transform;
        if (panel == null || panel.rect.height < 10f)
            return false;

        float listTop = _list.rectTransform.anchoredPosition.y
            + _list.rectTransform.sizeDelta.y * (1f - _list.rectTransform.pivot.y) * _list.rectTransform.localScale.y;
        float listLeft = _list.rectTransform.anchoredPosition.x
            - _list.rectTransform.sizeDelta.x * _list.rectTransform.pivot.x * _list.rectTransform.localScale.x;

        float topLimit = panel.rect.height * 0.5f - 40f;
        float bottom = listTop + 8f;
        float available = topLimit - bottom;
        if (available < 32f)
        {
            available = Mathf.Max(32f, topLimit - listTop);
            bottom = topLimit - available;
        }

        float height = Mathf.Min(70f, available);
        float top = bottom + height;

        noteRect.anchorMin = new Vector2(0.5f, 0.5f);
        noteRect.anchorMax = new Vector2(0.5f, 0.5f);
        noteRect.pivot = new Vector2(0f, 1f);
        noteRect.localScale = Vector3.one;
        noteRect.localRotation = Quaternion.identity;
        noteRect.sizeDelta = new Vector2(540f, height);
        noteRect.anchoredPosition = new Vector2(listLeft, top);

        var local = noteRect.localPosition;
        noteRect.localPosition = new Vector3(local.x, local.y, 0f);
        return true;
    }
}
