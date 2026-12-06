using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using PurrNet;
using TMPro;
using System.Reflection;

public class MenuManager : MonoBehaviour
{
    [Header("Main Menu Panels")]
    public GameObject mainMenuPanel;
    public GameObject panelHowToPlay;
    public GameObject panelAbout;

    [Header("Waiting Panel")]
    public GameObject waitingPanel;
    public TMP_Text playerCountText;
    public Button startGameButton;

    [Header("Network Settings")]
    public string gameSceneName = "GameScene"; 
    public TMP_InputField ipInputField;        
    public int port = 7777;                    
    public int requiredPlayers = 2; 

    private bool isHost = false;

    private void Start()
    {
        Time.timeScale = 1f;
        EnemyHealth.currentBoss = null;
        ShowMainMenu();
    }

    private void Update()
    {
        if (waitingPanel != null && waitingPanel.activeSelf)
        {
            UpdateWaitingUI();
        }
    }

    private void UpdateWaitingUI()
    {
        if (NetworkManager.main != null)
        {
            int currentPlayers = NetworkManager.main.players.Count;
            if (playerCountText != null)
            {
                playerCountText.text = $"Players: {currentPlayers} / {requiredPlayers}";
            }

            if (startGameButton != null)
            {
                startGameButton.gameObject.SetActive(isHost);
                startGameButton.interactable = (currentPlayers >= requiredPlayers); 
            }
        }
    }

    
    public void HostGame()
    {
        if (NetworkManager.main != null)
        {
            if (NetworkManager.main.players.Count > 0)
            {
                Debug.Log("[Menu] 網路已啟動，直接進入等待大廳。");
                isHost = true;
                ShowWaitingPanel();
                return;
            }

            Debug.Log("[Menu] 正在啟動 Host...");
            isHost = true;
            NetworkManager.main.StartHost();
            ShowWaitingPanel();
        }
    }
    public void StartGame()
    {
        if (!isHost) return;
        
        //Debug.Log("[Menu] 所有玩家就緒，準備載入遊戲場景...");
        
        // 🌟 核心：使用最基礎且兼容性最高的 LoadSceneAsync 重載
        if (NetworkManager.main.sceneModule != null)
        {
            Debug.Log($"[Menu] 正在透過 sceneModule 加載場景: {gameSceneName}");
            

            NetworkManager.main.sceneModule.LoadSceneAsync(gameSceneName, UnityEngine.SceneManagement.LoadSceneMode.Single);
        }
        else
        {
            Debug.LogError("[Menu] 找不到 sceneModule！請檢查 NetworkManager 的 Modules 列表中是否有加入 Scene Module。");
        }
    }
    // 🌟 Join Game
    public void JoinGame()
    {
        if (NetworkManager.main != null)
        {

            if (NetworkManager.main.players.Count > 0)
            {
                Debug.Log("[Menu] 網路已啟動，直接進入等待大廳。");
                isHost = false;
                ShowWaitingPanel();
                return;
            }

            isHost = false;
            string targetIP = "127.0.0.1";
            if (ipInputField != null && !string.IsNullOrEmpty(ipInputField.text))
            {
                targetIP = ipInputField.text.Trim();
            }

            Debug.Log($"[Menu] 準備連接到: {targetIP}:{port}");

            var transport = NetworkManager.main.transport as MonoBehaviour;
            if (transport != null)
            {
                MethodInfo method = transport.GetType().GetMethod("SetConnectionData");
                if (method != null)
                {
                    method.Invoke(transport, new object[] { targetIP, (ushort)port });
                }
            }

            NetworkManager.main.StartClient();
            ShowWaitingPanel();
        }
    }

    public void CancelAndReturn()
    {
        Debug.Log("[Menu] 取消連線，強制重置網路狀態...");
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private void ShowMainMenu()
    {
        if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
        if (waitingPanel != null) waitingPanel.SetActive(false);
        if (panelHowToPlay != null) panelHowToPlay.SetActive(false);
        if (panelAbout != null) panelAbout.SetActive(false);
    }

    private void ShowWaitingPanel()
    {
        if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
        if (waitingPanel != null) waitingPanel.SetActive(true);
    }

    public void OpenHowToPlay() => panelHowToPlay.SetActive(true);
    public void CloseHowToPlay() => panelHowToPlay.SetActive(false);
    public void OpenAbout() => panelAbout.SetActive(true);
    public void CloseAbout() => panelAbout.SetActive(false);

    public void QuitGame()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}