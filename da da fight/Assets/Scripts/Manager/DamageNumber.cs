using UnityEngine;
using TMPro;

public class DamageNumber : MonoBehaviour
{
    [SerializeField] private float riseSpeed = 2f;
    [SerializeField] private float lifetime = 0.8f;
    private TMP_Text _tmp;
    private float _timer;

    private void Awake() => _tmp = GetComponent<TMP_Text>();

    public void Setup(int amount, Color color)
    {
        _tmp.text = amount.ToString();
        _tmp.color = color;
    }

    private void Update()
    {
        transform.position += Vector3.up * riseSpeed * Time.deltaTime;
        if (Camera.main != null) transform.rotation = Camera.main.transform.rotation;

        _timer += Time.deltaTime;
        if (_timer > lifetime * 0.6f) // 後 40% 時間淡出
        {
            var c = _tmp.color;
            c.a = Mathf.Lerp(1f, 0f, (_timer - lifetime * 0.6f) / (lifetime * 0.4f));
            _tmp.color = c;
        }
        if (_timer >= lifetime) Destroy(gameObject);
    }
}