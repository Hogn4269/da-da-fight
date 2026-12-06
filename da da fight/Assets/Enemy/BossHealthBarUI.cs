using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class BossHealthBarUI : MonoBehaviour
{
    [SerializeField] private GameObject barRoot;   // 成條 bar 嘅容器 (用嚟顯示/隱藏)
    [SerializeField] private Slider slider;
    [SerializeField] private TMP_Text bossName;    // 可選: "THE BOSS"

    private void Update()
    {
        var boss = EnemyHealth.currentBoss;
        bool show = boss != null && boss.currentHealth > 0;

        if (barRoot != null && barRoot.activeSelf != show)
            barRoot.SetActive(show);
        if (!show || slider == null) return;

        slider.value = Mathf.Lerp(slider.value,
            (float)boss.currentHealth / Mathf.Max(1, boss.maxHealth),
            Time.unscaledDeltaTime * 8f);
    }
}