using UnityEngine;
using PurrNet;
using TMPro;
using System.Linq; 

public class GameManager : NetworkIdentity
{
    private SyncVar<bool> _isGameOver = new SyncVar<bool>(false);
    private SyncVar<bool> _isVictory = new SyncVar<bool>(false);
    [SerializeField] private GameObject gameOverUI; 
    [SerializeField] private TMP_Text statusText;   
    [SerializeField] private GameObject victoryUI; 
    [SerializeField] private TMP_Text statusVText;

    public bool IsGameOver => _isGameOver.value;
    public bool IsVictory => _isVictory.value;
    public bool IsRunOver => _isGameOver.value || _isVictory.value;

    private void Awake()
    {
        InstanceHandler.RegisterInstance(this);
        _isGameOver.onChanged += OnGameOverStateChanged;
        _isVictory.onChanged += OnVictoryStateChanged;
        
        if (gameOverUI != null) gameOverUI.SetActive(false);
        if (victoryUI != null) victoryUI.SetActive(false);
    }

    private void OnDestroy()
    {
        InstanceHandler.UnregisterInstance<GameManager>();
        _isGameOver.onChanged -= OnGameOverStateChanged;
        _isVictory.onChanged -= OnVictoryStateChanged;
    }

    public void CheckForGameOver()
    {
        if (!isServer) return;

        // No registered players means the match has not started. An empty
        // list must not count as "everyone is dead".
        if (PlayerHealth.allPlayers.Count == 0)
            return;

        bool allDead = true;
        foreach (var player in PlayerHealth.allPlayers.Values)
        {
            // One living player can still finish the round or revive the other.
            if (player == null || player.currentHealth > 0)
            {
                allDead = false;
                break;
            }
        }

        if (allDead && !_isGameOver.value && !_isVictory.value)
        {
            _isGameOver.value = true;
        }
    }

    private void OnGameOverStateChanged(bool isGameOver)
    {
        if (isGameOver)
        {
            Debug.Log("[GameManager] Game Over Triggered!");
            if (gameOverUI != null) gameOverUI.SetActive(true);
            if (statusText != null) statusText.text = "GAME OVER";
            
            if (victoryUI != null) victoryUI.SetActive(false);
            if (BossHealthBarUI.Instance != null)
                BossHealthBarUI.Instance.Hide();
            AudioManager.Play(AudioManager.Sfx.GameOver);
            Time.timeScale = 0f; 
        }
    }

    public void TriggerVictory()
    {
        if (!isServer) return;
        
        Debug.Log("[GameManager] Victory Triggered by Server!");
        _isVictory.value = true;
    }

    private void OnVictoryStateChanged(bool isVictory)
    {
        if (isVictory)
        {
            Debug.Log("[GameManager] Victory UI Displayed!");
            if (victoryUI != null) victoryUI.SetActive(true);
            if (statusVText != null) statusVText.text = "VICTORY!";
            
            if (gameOverUI != null) gameOverUI.SetActive(false);
            AudioManager.Play(AudioManager.Sfx.Victory);
            Time.timeScale = 0f; 
        }
    }
    public void ResetForNewRun()
{
    if (!isServer) return;
    _isGameOver.value = false;
    _isVictory.value = false;
}
}