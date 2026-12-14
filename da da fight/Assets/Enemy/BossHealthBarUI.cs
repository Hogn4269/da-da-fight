using UnityEngine;
using UnityEngine.UI;
using TMPro;
using PurrNet;

public class BossHealthBarUI : MonoBehaviour
{
    public static BossHealthBarUI Instance { get; private set; }

    [SerializeField] private GameObject barRoot;   // 成條 bar 嘅容器 (用嚟顯示/隱藏)
    [SerializeField] private Slider slider;
    [SerializeField] private TMP_Text bossName;    // 可選: "THE BOSS"
    [SerializeField] private string bossTitle = "THE BOSS";

    private bool _visible;

    private void Awake()
    {
        Instance = this;

        if (slider == null)
            slider = GetComponentInChildren<Slider>(true);

        // 腳本必須留喺一個一直開住嘅物件。隱藏自己會令 Update 停咗，血條就再唔會出現。
        if (barRoot == null && slider != null)
            barRoot = slider.transform.parent != null ? slider.transform.parent.gameObject : null;
        if (barRoot == gameObject)
            barRoot = null;

        if (bossName == null)
        {
            var labels = GetComponentsInChildren<TMP_Text>(true);
            if (labels.Length > 0)
                bossName = labels[0];
        }

        if (bossName != null && !string.IsNullOrWhiteSpace(bossTitle))
            bossName.text = bossTitle;

        if (slider != null)
        {
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;
            slider.interactable = false;
        }

        SetVisible(false);
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void Update()
    {
        // Game over leaves the boss alive, and this canvas is a separate overlay,
        // so it would keep drawing on top of the lose panel. Victory already
        // clears the boss, which hides this bar on its own.
        if (IsGameOver())
        {
            SetVisible(false);
            return;
        }

        var boss = EnemyHealth.currentBoss;
        bool show = boss != null && boss.maxHealth > 0 && boss.currentHealth > 0;
        SetVisible(show);
        if (!show || slider == null)
            return;

        float target = Mathf.Clamp01((float)boss.currentHealth / boss.maxHealth);
        if (!_visible)
            slider.value = target;
        else
            slider.value = Mathf.Lerp(slider.value, target, Time.unscaledDeltaTime * 8f);

        _visible = true;
    }

    public void Hide()
    {
        SetVisible(false);
    }

    private static bool IsGameOver()
    {
        return InstanceHandler.TryGetInstance(out GameManager gameManager) && gameManager.IsGameOver;
    }

    private void SetVisible(bool show)
    {
        if (!show)
            _visible = false;

        if (barRoot != null && barRoot != gameObject)
        {
            if (barRoot.activeSelf != show)
                barRoot.SetActive(show);
            return;
        }

        if (slider != null && slider.gameObject != gameObject && slider.gameObject.activeSelf != show)
            slider.gameObject.SetActive(show);
    }
}
