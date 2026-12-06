using UnityEngine;
using System.Collections.Generic;
using PurrNet;
using System.Linq;

public class AttackHandler : NetworkBehaviour, ITick
{   
    private Dictionary<string, Attack> _activeAttacks = new();
    [SerializeField] private List<AttackData> _initalAttacks = new();
    [SerializeField] public int playerIndex = 1;

    [Header("Aura 視覺同步")]
    [SerializeField] private GameObject auraVisualHolder; 
    

    private SyncVar<int> _auraLevel = new SyncVar<int>(-1); // -1 代表還沒學會

    protected override void OnSpawned()
    {
        base.OnSpawned();

        if (owner.HasValue)
        {
            playerIndex = int.Parse(owner.Value.ToString());
            Debug.Log($"[AttackHandler] Player {playerIndex} 已生成並設定 ID");
        }

        _auraLevel.onChanged += OnAuraLevelChanged;

        if (!isOwner)
            return;

        foreach (var attack in _initalAttacks)
        {
            AddAttack(attack);
        }
    }

    protected override void OnDespawned()
    {
        base.OnDespawned();
        
        _auraLevel.onChanged -= OnAuraLevelChanged;
    }

    public void AddAttack(AttackData data)
    {
        if (_activeAttacks.TryGetValue(data.attackId, out var atk))
        {
            int newLevel = atk.level + 1;
            atk.Initialize(data, newLevel);
        }
        else
        {
            var attack = Instantiate(data.prefab, transform);
            attack.Initialize(data, 0);
            _activeAttacks[data.attackId] = attack;
        }

        if (data.attackId == "aura") 
        {
            SyncAuraVisual();
        }
    }

    private void SyncAuraVisual()
    {
        if (isOwner)
        {
            int currentAuraLevel = GetLevel("aura");
            if (currentAuraLevel >= 0) 
            {
                _auraLevel.value = currentAuraLevel;
            }
        }
    }

    private void OnAuraLevelChanged(int newLevel)
    {
        if (auraVisualHolder != null)
        {
            if (newLevel >= 0)
            {
                auraVisualHolder.SetActive(true);
                Debug.Log($"[Aura] 等級變為 {newLevel + 1}，視覺特效已同步顯示！");
                
            }
            else
            {
                auraVisualHolder.SetActive(false);
            }
        }
    }

    public int GetLevel(string id)
    {
        return _activeAttacks.TryGetValue(id, out var atk) ? atk.level : -1;
    }

    public void OnTick(float delta)
    {
        if (!isOwner) return;
        if (!enabled) return;

        foreach (var atk in _activeAttacks)
            atk.Value.Tick();
    }
}