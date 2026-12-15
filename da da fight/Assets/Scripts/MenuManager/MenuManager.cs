using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using PurrNet;
using PurrNet.Transports;
using TMPro;

public class MenuManager : MonoBehaviour
{
    const string DefaultRoomName = "dada-fight";
    const string RoomPlaceholder = "Enter room name...";
    const int MaxRoomNameLength = 32;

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
        if (ipInputField != null)
            ipInputField.characterLimit = MaxRoomNameLength;
        RestoreRoomPlaceholder();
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

            if (!TryApplyRoomName())
                return;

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

            if (!TryApplyRoomName())
                return;

            isHost = false;
            NetworkManager.main.StartClient();
            ShowWaitingPanel();
        }
    }

    // A blank box uses DefaultRoomName so two builds can meet without typing.
    // That name is public on the anonymous relay, so a private match should type its own.
    bool TryApplyRoomName()
    {
        if (!TryReadRoomName(out string room))
            return false;

        if (NetworkManager.main.transport is not PurrTransport transport)
        {
            Debug.LogError("[Menu] NetworkManager is not using Purr Transport.");
            return false;
        }

        transport.roomName = room;
        RestoreRoomPlaceholder();
        Debug.Log($"[Menu] Purr Transport room: {room}");
        return true;
    }

    bool TryReadRoomName(out string room)
    {
        room = DefaultRoomName;
        if (ipInputField == null || string.IsNullOrWhiteSpace(ipInputField.text))
            return true;

        string raw = ipInputField.text.Trim();
        if (raw.Length > MaxRoomNameLength || !IsRoomToken(raw))
        {
            const string message = "Use letters, numbers, . - or _";
            Debug.LogWarning("[Menu] Room name was not applied. " + message + ". Blank uses " + DefaultRoomName + ".");
            if (ipInputField.placeholder is TMP_Text placeholder)
                placeholder.text = message;
            return false;
        }

        room = raw;
        return true;
    }

    static bool IsRoomToken(string value)
    {
        for (int i = 0; i < value.Length; i++)
        {
            char c = value[i];
            bool ok = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9')
                || c == '.' || c == '-' || c == '_';
            if (!ok)
                return false;
        }

        return value.Length > 0;
    }

    void RestoreRoomPlaceholder()
    {
        if (ipInputField != null && ipInputField.placeholder is TMP_Text placeholder)
            placeholder.text = RoomPlaceholder;
    }

    public void CancelAndReturn()
    {
        Debug.Log("[Menu] 取消連線，強制重置網路狀態...");
        var nm = NetworkManager.main;
        if (nm != null)
        {
            if (nm.clientState is ConnectionState.Connecting or ConnectionState.Connected)
                nm.StopClient();
            if (nm.serverState is ConnectionState.Connecting or ConnectionState.Connected)
                nm.StopServer();
        }

        isHost = false;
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
