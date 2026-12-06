using UnityEngine;
using PurrNet.StateMachine;
using PurrNet;
using System.Collections.Generic;
public class GameState_Levelup : StateNode
{
    [SerializeField] private StateNode _runningState;
    [SerializeField] private List<AttackData> _allAttacks = new();

    [Header("UI")]
    [SerializeField] private GameObject _levelScreen;
    [SerializeField] private GameObject _waitingScreen;
    [SerializeField] private Transform _upgradeHolder;
    [SerializeField] private LevelEntry _entryPrefab;

    private List<PlayerID> _readyPlayers = new();

    private void Awake()
    {
        _levelScreen.SetActive(false);
        _waitingScreen.SetActive(false);
    }

    public override void Enter(bool asServer)
    {
        base.Enter(asServer);
        if(asServer)
        {
            return;
        }
        _readyPlayers.Clear();
        SetupLevelOption();
        _levelScreen.SetActive(true);
        _waitingScreen.SetActive(false);
        
    }
    public override void Exit(bool asServer)
    {
        base.Exit(asServer);
        if(asServer)
        {
            return;
        }
        _levelScreen.SetActive(false);
        _waitingScreen.SetActive(false);
        Time.timeScale = 1f;
    }
    private void SetupLevelOption()
    {
        foreach(Transform child in _upgradeHolder)
        {
            Destroy(child.gameObject);
        }
        List<AttackData> availableAttacks = GetAvailableAttacks();
        if(availableAttacks == null || availableAttacks.Count <= 0)
        {
            Debug.LogWarning($"No available attacks to level up");
            return;
        }
        var randomAttacks = new List<AttackData>();
        while(randomAttacks.Count < 3 && availableAttacks.Count > 0)
        {
            int randomIndex = Random.Range(0, availableAttacks.Count);
            randomAttacks.Add(availableAttacks[randomIndex]);
            availableAttacks.RemoveAt(randomIndex);
        }
        foreach(var attack in randomAttacks)
        {
            var entry = Instantiate(_entryPrefab, _upgradeHolder);
            //entry.Init(attack, this);
        }
    }
    private List<AttackData> GetAvailableAttacks()
    {
        
        if(!InstanceHandler.TryGetInstance(out AttackHandler attackHandler))
            return null;

        List<AttackData> availableAttacks = new List<AttackData>();
        foreach(var attack in _allAttacks)
        {
            if(attackHandler.GetLevel(attack.attackId) < attack.maxLevel)
                availableAttacks.Add(attack);
        }
        return availableAttacks;   
    }
    public void SetReady()
    {
        _waitingScreen.SetActive(true);
        SetReadyRpc();
    }

    [ServerRpc(requireOwnership:false)]
    private void SetReadyRpc(RPCInfo info = default)
    {
        if (_readyPlayers.Contains(info.sender))
            return;

        _readyPlayers.Add(info.sender);

        if (_readyPlayers.Count < PlayerHealth.allPlayers.Count)
            return;
    }
}
