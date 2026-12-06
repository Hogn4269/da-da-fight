using UnityEngine;
using Unity.Cinemachine;

public class CameraShake : MonoBehaviour
{
    public static CameraShake Instance;

    private float _timer;
    private float _duration;
    private float _magnitude;
    private bool _brainDroveThisFrame;
    private Vector3 _fallbackOffset;

    private void OnEnable()
    {
        Instance = this;
        CinemachineCore.CameraUpdatedEvent.AddListener(OnCameraUpdated);
    }

    private void OnDisable()
    {
        CinemachineCore.CameraUpdatedEvent.RemoveListener(OnCameraUpdated);
        if (_fallbackOffset != Vector3.zero)
        {
            transform.position -= _fallbackOffset;
            _fallbackOffset = Vector3.zero;
        }
        if (Instance == this)
            Instance = null;
    }

    public static void Trigger(float magnitude = 0.2f, float duration = 0.15f)
    {
        if (Instance == null)
            Instance = FindAnyObjectByType<CameraShake>();
        if (Instance == null) return;

        Instance._magnitude = magnitude;
        Instance._duration = Mathf.Max(0.01f, duration);
        Instance._timer = Instance._duration;
    }

    private void OnCameraUpdated(CinemachineBrain brain)
    {
        if (brain == null || brain.OutputCamera == null || brain.OutputCamera.gameObject != gameObject)
            return;

        _brainDroveThisFrame = true;
        if (_timer <= 0f) return;

        float damp = Mathf.Clamp01(_timer / _duration);
        Vector2 jitter = Random.insideUnitCircle * (_magnitude * damp);
        Transform cam = brain.OutputCamera.transform;
        cam.position += cam.right * jitter.x + cam.up * jitter.y;
    }

    private void LateUpdate()
    {
        if (_timer > 0f && !_brainDroveThisFrame)
        {
            transform.position -= _fallbackOffset;
            float damp = Mathf.Clamp01(_timer / _duration);
            Vector2 jitter = Random.insideUnitCircle * (_magnitude * damp);
            _fallbackOffset = transform.right * jitter.x + transform.up * jitter.y;
            transform.position += _fallbackOffset;
        }
        else if (_fallbackOffset != Vector3.zero)
        {
            transform.position -= _fallbackOffset;
            _fallbackOffset = Vector3.zero;
        }

        if (_timer > 0f)
            _timer -= Time.deltaTime;

        _brainDroveThisFrame = false;
    }
}
