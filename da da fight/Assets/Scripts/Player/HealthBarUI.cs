using UnityEngine;
using UnityEngine.UI;

public class HealthBarUI : MonoBehaviour
{
    [SerializeField] private Slider slider;
    [SerializeField] private bool billboardToCamera = true; // 自動面向相機
    [SerializeField] private bool hideWhenDead = true;      // 倒地時隱藏血條
    [SerializeField] private float smoothSpeed = 10f;       // 扣血平滑速度

    private PlayerHealth _playerHealth;

    private void Awake()
    {
        if (slider == null) slider = GetComponentInChildren<Slider>();
        _playerHealth = GetComponentInParent<PlayerHealth>();
    }

    private void LateUpdate()
    {
        if (_playerHealth == null || slider == null) return;

        // 倒地時隱藏
        if (hideWhenDead)
        {
            bool alive = _playerHealth.currentHealth > 0;
            if (slider.gameObject.activeSelf != alive)
                slider.gameObject.SetActive(alive);
            if (!alive) return;
        }

        // 計算目標比例並平滑過渡
        float target = _playerHealth.maxHealth > 0
            ? (float)_playerHealth.currentHealth / _playerHealth.maxHealth
            : 0f;

        slider.value = Mathf.Lerp(slider.value, target, Time.unscaledDeltaTime * smoothSpeed);

        // World Space 血條自動面向相機（任何相機角度都睇得見）
        if (billboardToCamera && Camera.main != null)
            transform.rotation = Camera.main.transform.rotation;
    }
}