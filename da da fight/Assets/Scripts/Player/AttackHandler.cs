using UnityEngine;
using System.Collections.Generic;
using PurrNet;
using System.Linq;
using System;

public class AttackHandler : NetworkBehaviour, ITick
{   
    private Dictionary<string, Attack> _activeAttacks = new();
    [SerializeField] private List<AttackData> _initalAttacks = new();
    [SerializeField] public int playerIndex = 1;

    [Header("Aura 視覺同步")]
    [SerializeField] private GameObject auraVisualHolder;

    // Owner writes these. Every other machine spawns its own visual from them.
    private SyncVar<int> _auraLevel = new(-1, ownerAuth: true);
    private SyncVar<float> _auraScale = new(0f, ownerAuth: true);
    private GameObject _remoteAuraVisual;

    protected override void OnSpawned()
    {
        base.OnSpawned();

        if (owner.HasValue)
        {
            playerIndex = int.Parse(owner.Value.ToString());
            Debug.Log($"[AttackHandler] Player {playerIndex} 已生成並設定 ID");
        }

        _auraLevel.onChanged += OnAuraStateChanged;
        _auraScale.onChanged += OnAuraScaleChanged;
        RefreshRemoteAura();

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
        
        _auraLevel.onChanged -= OnAuraStateChanged;
        _auraScale.onChanged -= OnAuraScaleChanged;
        ClearRemoteAura();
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

        if (IsAura(data.attackId))
            PublishAura(data);
    }

    private static bool IsAura(string attackId)
    {
        return string.Equals(attackId, "aura", StringComparison.OrdinalIgnoreCase);
    }

    private void PublishAura(AttackData data)
    {
        if (!isOwner)
            return;

        int level = GetLevel(data.attackId);
        if (level < 0)
            return;

        _auraLevel.value = level;
        if (data is AuraData auraData)
        {
            // Same size as AuraAttack.SpawnVisualAura on the owner.
            _auraScale.value = auraData.GetLevelData(level).radius * 1.2f;
        }
    }

    private void OnAuraStateChanged(int _) => RefreshRemoteAura();

    private void OnAuraScaleChanged(float _) => RefreshRemoteAura();

    private void RefreshRemoteAura()
    {
        // The owner already has the visual created by AuraAttack. Spawning
        // another one here would stack a second aura on that player.
        if (isOwner)
            return;

        if (_auraLevel.value < 0 || _auraScale.value <= 0f)
        {
            ClearRemoteAura();
            return;
        }

        if (_remoteAuraVisual == null)
            _remoteAuraVisual = SpawnLocalAuraVisual();

        if (_remoteAuraVisual == null)
            return;

        _remoteAuraVisual.SetActive(true);
        _remoteAuraVisual.transform.localScale = Vector3.one * _auraScale.value;
    }

    private GameObject SpawnLocalAuraVisual()
    {
        if (auraVisualHolder == null || auraVisualHolder.transform.childCount == 0)
        {
            Debug.LogWarning("[Aura] auraVisualHolder needs an inactive Aura visual child so other players can spawn one locally.");
            return null;
        }

        var template = auraVisualHolder.transform.GetChild(0).gameObject;
        var visual = Instantiate(template, transform);
        visual.name = "AuraVisual_Instance";
        visual.SetActive(true);
        visual.transform.localPosition = Vector3.zero;
        visual.transform.localRotation = Quaternion.identity;
        return visual;
    }

    private void ClearRemoteAura()
    {
        if (_remoteAuraVisual == null)
            return;

        Destroy(_remoteAuraVisual);
        _remoteAuraVisual = null;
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