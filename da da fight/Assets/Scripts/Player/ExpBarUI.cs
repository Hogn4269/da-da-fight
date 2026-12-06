using UnityEngine;
using UnityEngine.UI;
using TMPro;
using PurrNet;

public class ExpBarUI : MonoBehaviour
{
    [SerializeField] private Slider slider;
    [SerializeField] private TMP_Text levelText;
    [SerializeField] private float smoothSpeed = 10f;

    private LevelManager _levelManager;

    private void Update()
    {
        // 透過 InstanceHandler 攞全局 LevelManager
        if (_levelManager == null)
        {
            InstanceHandler.TryGetInstance(out _levelManager);
            if (_levelManager == null) return;
        }

        int exp = _levelManager.CurrentExp;
        int needed = _levelManager.ExpToNext;

        if (slider != null && needed > 0)
        {
            float target = Mathf.Clamp01((float)exp / needed);
            slider.value = Mathf.Lerp(slider.value, target, Time.unscaledDeltaTime * smoothSpeed);
        }

        if (levelText != null)
            levelText.text = $"LV {_levelManager.CurrentLevel + 1}";
    }
}