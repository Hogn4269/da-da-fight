using UnityEngine;
using PurrNet;
using System;

public class LevelManager : NetworkIdentity
{
    [SerializeField] private int _expToLevel = 5;
    private SyncVar<int> _level = new();
    private SyncVar<int> _exp = new();

    public static Action<int> onExpChanged;
    public static Action<int> onLevelChanged;
    
    private int expToNextLevel => _expToLevel * (_level.value + 1);
    
    public int CurrentExp => _exp.value;
    public int CurrentLevel => _level.value;
    public int ExpToNext => expToNextLevel;

    private void Awake()
    {
        InstanceHandler.RegisterInstance(this);
        _exp.onChanged += OnExpChanged;
        _level.onChanged += OnLevelChanged;
    }

    private void OnDestroy()
    {
        base.OnDestroy();
        InstanceHandler.UnregisterInstance<LevelManager>();
        _exp.onChanged -= OnExpChanged;
        _level.onChanged -= OnLevelChanged;
    }

    private void OnExpChanged(int newExp) => onExpChanged?.Invoke(newExp);
    private void OnLevelChanged(int newLevel) 
    {
        onLevelChanged?.Invoke(newLevel);
    }

    public void AddExp(int amount)
    {
        if (!isServer) return;
        _exp.value += amount;
        CheckForLevel();   
    }

    private void CheckForLevel()
    {
        if (_exp.value < expToNextLevel) return;
        _exp.value -= expToNextLevel;
        _level.value++; 
    }
}