using UnityEngine;

public class DamageNumberManager : MonoBehaviour
{
    public static DamageNumberManager Instance;
    [SerializeField] private GameObject damageNumberPrefab;

    private void Awake() => Instance = this;

    public static void Show(Vector3 worldPos, int amount, Color color)
    {
        if (Instance == null || Instance.damageNumberPrefab == null) return;
        var go = Instantiate(Instance.damageNumberPrefab,
            worldPos + Vector3.up * 1f + Random.insideUnitSphere * 0.3f, Quaternion.identity);
        go.GetComponent<DamageNumber>().Setup(amount, color);
    }
}