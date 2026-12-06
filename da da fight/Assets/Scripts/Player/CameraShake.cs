using UnityEngine;

public class CameraShake : MonoBehaviour
{
    public static CameraShake Instance;
    private float _timer, _magnitude;

    private void Awake() => Instance = this;

    public static void Trigger(float magnitude = 0.2f, float duration = 0.15f)
    {
        if (Instance != null) { Instance._magnitude = magnitude; Instance._timer = duration; }
    }

    private void LateUpdate()
    {
        if (_timer > 0)
        {
            _timer -= Time.deltaTime;
            transform.position += Random.insideUnitSphere * (_magnitude * Mathf.Max(0f, _timer));
        }
    }
}