using UnityEngine;
using System.Collections.Generic;
using PurrNet;

public class UpgradeUIManager : NetworkIdentity
{
    [Header("P1 UI")]
    [SerializeField] private GameObject levelUI_P1;
    [SerializeField] private Transform upgradeHolder_P1;
    
    [Header("P2 UI")]
    [SerializeField] private GameObject levelUI_P2;
    [SerializeField] private Transform upgradeHolder_P2;
    
    [Header("Setting")]
    [SerializeField] private GameObject levelEntryPrefab;
    [SerializeField] private List<AttackData> allAttacks;

    private void Awake()
    {
        InstanceHandler.RegisterInstance(this);
        HideAllUI();
        
        LevelManager.onLevelChanged += OnGlobalLevelChanged;
    }

    private void OnDestroy()
    {
        InstanceHandler.UnregisterInstance<UpgradeUIManager>();
        LevelManager.onLevelChanged -= OnGlobalLevelChanged;
    }

    private void HideAllUI()
    {
        if (levelUI_P1 != null) levelUI_P1.SetActive(false);
        if (levelUI_P2 != null) levelUI_P2.SetActive(false);
    }

    private void OnGlobalLevelChanged(int newLevel)
    {
        AttackHandler myHandler = null;
        foreach (var h in FindObjectsOfType<AttackHandler>())
        {
            if (h.isOwner)
            {
                myHandler = h;
                break;
            }
        }

        if (myHandler != null)
        {
            //Debug.Log($"[UpgradeUI] 全局升級！為本地玩家 (Player {myHandler.playerIndex}) 生成 UI");
            ShowUpgradeForPlayer(myHandler.playerIndex);
        }
    }

    private void ShowUpgradeForPlayer(int playerIndex)
    {

        AttackHandler targetHandler = null;
        PlayerHealth targetHealth = null;
        
        var handlers = FindObjectsOfType<AttackHandler>();
        foreach (var h in handlers)
        {
            if (h.playerIndex == playerIndex) 
            {
                targetHandler = h;
                targetHealth = h.GetComponent<PlayerHealth>(); 
                break;
            }
        }
        if (targetHandler == null || targetHealth == null || targetHealth.currentHealth <= 0)
        {
            //Debug.Log($"[UpgradeUI] Player {playerIndex} 不存在或已死亡，拒絕顯示升級 UI。");
            return; 
        }
        GameObject targetUI = (playerIndex == 1) ? levelUI_P1 : levelUI_P2;
        Transform targetHolder = (playerIndex == 1) ? upgradeHolder_P1 : upgradeHolder_P2;

        if (targetUI == null || targetHolder == null) 
        {
            //Debug.LogError($"[UpgradeUI] 錯誤：Player {playerIndex} 的 UI 或 Holder 沒有在 Inspector 設定好！");
            return;
        }

        foreach (Transform child in targetHolder) Destroy(child.gameObject);

        List<AttackData> available = GetAvailableAttacks(playerIndex);
        //Debug.Log($"[UpgradeUI] 找到 {available.Count} 個可用技能。");

        if (available.Count == 0)
        {
            //Debug.LogWarning("[UpgradeUI] 沒有可用技能！請檢查 allAttacks 列表或技能的 maxLevel。");
            return; 
        }

        List<AttackData> randoms = GetRandomAttacks(available, 3);

        // 3. 檢查預製體
        if (levelEntryPrefab == null)
        {
            //Debug.LogError("[UpgradeUI] 錯誤：LevelEntry Prefab 沒有拖入 Inspector！");
            return;
        }

        for (int i = 0; i < randoms.Count; i++)
        {
            GameObject entryObj = Instantiate(levelEntryPrefab, targetHolder);
            LevelEntry entry = entryObj.GetComponent<LevelEntry>();
            entry.Init(randoms[i], this, i, playerIndex);
        }

        targetUI.SetActive(true);
        AudioManager.Play(AudioManager.Sfx.LevelUp);
    }

    public void HideUpgradeForPlayer(int playerIndex)
    {
        if (playerIndex == 1 && levelUI_P1 != null) levelUI_P1.SetActive(false);
        if (playerIndex == 2 && levelUI_P2 != null) levelUI_P2.SetActive(false);
    }

    private List<AttackData> GetAvailableAttacks(int playerIndex)
    {
        List<AttackData> available = new List<AttackData>();
        AttackHandler targetHandler = null;
        
        foreach (var h in FindObjectsOfType<AttackHandler>())
        {
            if (h.playerIndex == playerIndex) 
            {
                targetHandler = h;
                break;
            }
        }

        if (targetHandler == null) return available;

        foreach (var attack in allAttacks)
        {
            int currentLevel = targetHandler.GetLevel(attack.attackId); 
            if (currentLevel < attack.maxLevel)
            {
                available.Add(attack);
            }
        }
        return available;
    }
    
    private List<AttackData> GetRandomAttacks(List<AttackData> available, int count)
    {
        List<AttackData> randoms = new List<AttackData>();
        while (randoms.Count < count && available.Count > 0)
        {
            int index = Random.Range(0, available.Count);
            randoms.Add(available[index]);
            available.RemoveAt(index);
        }
        return randoms;
    }
    
}