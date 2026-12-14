using UnityEngine;
using UnityEngine.SceneManagement;
using PurrNet;
using PurrNet.Transports;

public class MenuReturn : MonoBehaviour
{
    [SerializeField] private GameObject[] returnButtons;
    [SerializeField] private GameObject[] waitingLabels;
    [SerializeField] private string menuSceneName = "MainMenu";

    private NetworkManager _manager;
    private bool _returning;

    private void Awake()
    {
        var rect = transform as RectTransform;
        if (rect == null || rect.localScale != Vector3.zero)
            return;

        // Screen Space - Camera canvases save a zero scale and size themselves to the
        // camera. Forcing one here leaves the canvas one unit per pixel, so the HUD
        // panels (already offset hundreds of units on z) land behind the camera.
        var canvas = GetComponent<Canvas>();
        if (canvas != null && canvas.renderMode == RenderMode.ScreenSpaceCamera)
            return;

        rect.localScale = Vector3.one;
    }

    private void OnEnable()
    {
        _manager = NetworkManager.main;
        if (_manager != null)
            _manager.onClientConnectionState += OnClientState;
        RefreshRoleUI();
    }

    private void OnDisable()
    {
        if (_manager != null)
            _manager.onClientConnectionState -= OnClientState;
    }

    private void Update()
    {
        if (_manager == null)
            _manager = NetworkManager.main;
        RefreshRoleUI();
    }

    private bool IsHost()
    {
        var nm = _manager != null ? _manager : NetworkManager.main;
        if (nm == null || (!nm.isServer && !nm.isClient))
            return true;
        return nm.isServer;
    }

    private void RefreshRoleUI()
    {
        bool host = IsHost();
        SetActive(returnButtons, host);
        SetActive(waitingLabels, !host);
    }

    private static void SetActive(GameObject[] objects, bool active)
    {
        if (objects == null) return;
        foreach (var go in objects)
        {
            if (go != null && go.activeSelf != active)
                go.SetActive(active);
        }
    }

    public void ReturnToMenu()
    {
        if (_returning) return;

        var nm = _manager != null ? _manager : NetworkManager.main;
        bool connectedClient = nm != null && nm.isClient && !nm.isServer;
        if (connectedClient)
            return;

        _returning = true;
        Time.timeScale = 1f;

        if (nm != null && nm.isServer && nm.sceneModule != null)
        {
            nm.sceneModule.LoadSceneAsync(menuSceneName, LoadSceneMode.Single);
            return;
        }

        if (nm != null && nm.isServer)
            nm.StopServer();

        SceneManager.LoadScene(menuSceneName);
    }

    private void OnClientState(ConnectionState state)
    {
        if (state != ConnectionState.Disconnected || _returning)
            return;

        var nm = _manager != null ? _manager : NetworkManager.main;
        if (nm != null && nm.isServer)
            return;

        _returning = true;
        Time.timeScale = 1f;
        SceneManager.LoadScene(menuSceneName);
    }
}
