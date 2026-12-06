using UnityEngine;
using PurrNet;

public class MenuReturn : NetworkIdentity
{
    [SerializeField] private GameObject returnButton;   // Host 先見到
    [SerializeField] private GameObject waitingLabel;   // Client 見 "Waiting for Host..."
    [SerializeField] private string menuSceneName = "MainMenu";

    protected override void OnSpawned()
    {
        base.OnSpawned();
        if (returnButton != null) returnButton.SetActive(isServer);
        if (waitingLabel != null) waitingLabel.SetActive(!isServer);
    }

    public void ReturnToMenu()
    {
        if (!isServer) return; // 場景管理權喺 Server
        Time.timeScale = 1f;
        NetworkManager.main.sceneModule.LoadSceneAsync(menuSceneName);
    }
}