using UnityEngine;
using System.Collections.Generic;
using PurrNet;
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

    // Owner writes the configured max with the level. The server compares them,
    // so a combo waits until that skill is at its highest rank.
    private SyncVar<int> _auraMax = new(-1, ownerAuth: true);
    private SyncVar<int> _shotgunLevel = new(-1, ownerAuth: true);
    private SyncVar<int> _shotgunMax = new(-1, ownerAuth: true);
    private SyncVar<int> _fireballLevel = new(-1, ownerAuth: true);
    private SyncVar<int> _fireballMax = new(-1, ownerAuth: true);

    // Server writes these. Both machines read the same flags.
    private SyncVar<bool> _auraCombo = new(false);
    private SyncVar<bool> _explosiveShotgun = new(false);

    // Release distance stays in effect until the server turns that combo off.
    private static bool _auraComboLatched;
    private bool _explosiveLatched;

    private GameObject _remoteAuraVisual;
    private bool _remoteComboApplied;
    private bool _spawned;

    public bool ExplosiveShotgunActive
    {
        get
        {
            if (!_explosiveShotgun.value)
                return false;

            var health = GetComponent<PlayerHealth>();
            return health == null || health.currentHealth > 0;
        }
    }

    // Read by the combo hint. The host still decides the combo in EvaluateAuraCombo.
    public bool AuraAtMax => AtMax(_auraLevel.value, _auraMax.value);
    public bool ShotgunAtMax => AtMax(_shotgunLevel.value, _shotgunMax.value);
    public bool FireballAtMax => AtMax(_fireballLevel.value, _fireballMax.value);

    private static bool AtMax(int level, int max) => max >= 0 && level >= max;

    // Server pair-state, plus this player still has Aura and is still standing.
    // A downed player's sphere drops as soon as this machine knows they are down.
    public bool AuraComboActive
    {
        get
        {
            if (_auraLevel.value < 0 || !_auraCombo.value)
                return false;

            var health = GetComponent<PlayerHealth>();
            return health == null || health.currentHealth > 0;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetAuraCombo()
    {
        _auraComboLatched = false;
    }

    protected override void OnSpawned()
    {
        base.OnSpawned();
        _spawned = true;

        if (owner.HasValue)
        {
            playerIndex = int.Parse(owner.Value.ToString());
            Debug.Log($"[AttackHandler] Player {playerIndex} 已生成並設定 ID");
        }

        _auraLevel.onChanged += OnAuraStateChanged;
        _auraScale.onChanged += OnAuraScaleChanged;
        _auraCombo.onChanged += OnAuraComboChanged;
        _explosiveShotgun.onChanged += OnExplosiveShotgunChanged;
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
        _spawned = false;
        base.OnDespawned();

        _auraLevel.onChanged -= OnAuraStateChanged;
        _auraScale.onChanged -= OnAuraScaleChanged;
        _auraCombo.onChanged -= OnAuraComboChanged;
        _explosiveShotgun.onChanged -= OnExplosiveShotgunChanged;
        _explosiveLatched = false;
        ClearRemoteAura();
    }

    private void Update()
    {
        if (!_spawned || !isServer)
            return;
        if (!IsComboArbiter())
            return;

        bool nextAura = EvaluateAuraCombo(_auraComboLatched);
        if (nextAura != _auraComboLatched)
            _auraComboLatched = nextAura;

        foreach (var health in PlayerHealth.allPlayers.Values)
        {
            if (health == null)
                continue;

            var handler = health.GetComponent<AttackHandler>();
            if (handler == null)
                continue;

            handler.SetAuraComboFromServer(_auraComboLatched);

            bool nextExplosive = EvaluateExplosiveFor(handler, handler._explosiveLatched);
            handler._explosiveLatched = nextExplosive;
            handler.SetExplosiveFromServer(nextExplosive);
        }
    }

    private bool IsComboArbiter()
    {
        AttackHandler arbiter = null;
        foreach (var health in PlayerHealth.allPlayers.Values)
        {
            if (health == null)
                continue;

            var handler = health.GetComponent<AttackHandler>();
            // A downed owner disables this component on their own machine.
            // Another living player's server copy keeps deciding the combo.
            if (handler == null || !handler._spawned || !handler.enabled)
                continue;

            if (arbiter == null || handler.GetInstanceID() < arbiter.GetInstanceID())
                arbiter = handler;
        }

        return arbiter == this;
    }

    private static bool EvaluateAuraCombo(bool currentlyActive)
    {
        Vector3 first = default;
        Vector3 second = default;
        int found = 0;

        foreach (var health in PlayerHealth.allPlayers.Values)
        {
            if (health == null || health.isDowned)
                continue;

            var handler = health.GetComponent<AttackHandler>();
            if (handler == null || !AtMax(handler._auraLevel.value, handler._auraMax.value))
                continue;

            if (found == 0)
                first = health.transform.position;
            else
                second = health.transform.position;

            found++;
            if (found == 2)
                break;
        }

        if (found < 2)
            return false;

        return AuraAttack.IsWithinComboDistance(currentlyActive, first, second);
    }

    private static bool EvaluateExplosiveFor(AttackHandler shooter, bool currentlyActive)
    {
        if (shooter == null)
            return false;

        var shooterHealth = shooter.GetComponent<PlayerHealth>();
        if (shooterHealth == null || shooterHealth.isDowned)
            return false;
        if (!AtMax(shooter._shotgunLevel.value, shooter._shotgunMax.value))
            return false;

        foreach (var otherHealth in PlayerHealth.allPlayers.Values)
        {
            if (otherHealth == null || otherHealth == shooterHealth || otherHealth.isDowned)
                continue;

            var other = otherHealth.GetComponent<AttackHandler>();
            if (other == null || !AtMax(other._fireballLevel.value, other._fireballMax.value))
                continue;

            if (AuraAttack.IsWithinComboDistance(currentlyActive, shooterHealth.transform.position, otherHealth.transform.position))
                return true;
        }

        return false;
    }

    private void SetAuraComboFromServer(bool active)
    {
        if (!_spawned || !isServer)
            return;
        if (_auraCombo.value == active)
            return;

        _auraCombo.value = active;
    }

    private void SetExplosiveFromServer(bool active)
    {
        if (!_spawned || !isServer)
            return;
        if (_explosiveShotgun.value == active)
            return;

        _explosiveShotgun.value = active;
    }

    public void ReportExplosiveBlast(Vector3 position, float radius)
    {
        if (!isOwner)
            return;

        ReportExplosiveBlastRpc(position, radius);
    }

    [ServerRpc]
    private void ReportExplosiveBlastRpc(Vector3 position, float radius)
    {
        ShowExplosiveBlast(position, radius);
    }

    [ObserversRpc]
    private void ShowExplosiveBlast(Vector3 position, float radius)
    {
        GameObject template = null;
        if (auraVisualHolder != null && auraVisualHolder.transform.childCount > 0)
            template = auraVisualHolder.transform.GetChild(0).gameObject;

        ExplosiveShotgun.PlayBlast(position, radius, template);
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

        PublishOwnedSkill(data);
    }

    private static bool IsAura(string attackId)
    {
        return string.Equals(attackId, "aura", StringComparison.OrdinalIgnoreCase);
    }

    private void PublishOwnedSkill(AttackData data)
    {
        if (!isOwner || data == null)
            return;

        int level = GetLevel(data.attackId);
        if (level < 0)
            return;

        if (IsAura(data.attackId))
        {
            _auraLevel.value = level;
            _auraMax.value = data.maxLevel;
            if (data is AuraData auraData)
            {
                // Base size only. The combo multiplies this on every machine from _auraCombo.
                _auraScale.value = auraData.GetLevelData(level).radius * AuraAttack.VisualRadiusScale;
            }
        }
        else if (IsShotgun(data.attackId))
        {
            _shotgunLevel.value = level;
            _shotgunMax.value = data.maxLevel;
        }
        else if (IsFireball(data.attackId))
        {
            _fireballLevel.value = level;
            _fireballMax.value = data.maxLevel;
        }
    }

    private static bool IsShotgun(string attackId)
    {
        return string.Equals(attackId, "shotgun", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsFireball(string attackId)
    {
        return string.Equals(attackId, "fireball", StringComparison.OrdinalIgnoreCase);
    }

    private void OnAuraStateChanged(int _) => RefreshRemoteAura();

    private void OnAuraScaleChanged(float _) => RefreshRemoteAura();

    private void OnAuraComboChanged(bool active)
    {
        if (isOwner)
        {
            Debug.Log(active
                ? "[AuraCombo] Aura combo on. Range and damage increased."
                : "[AuraCombo] Aura combo off. Aura returned to normal.");
        }

        ApplyRemoteAuraPresentation();
    }

    private void OnExplosiveShotgunChanged(bool active)
    {
        if (!isOwner)
            return;

        Debug.Log(active
            ? "[ShotgunCombo] Explosive shotgun on."
            : "[ShotgunCombo] Explosive shotgun off.");
    }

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
        ApplyRemoteAuraPresentation();
    }

    private void LateUpdate()
    {
        if (!_spawned)
            return;

        // Pulse is local. The synced scale stays the base Aura size.
        ApplyRemoteAuraPresentation();
    }

    private void ApplyRemoteAuraPresentation()
    {
        if (isOwner || _remoteAuraVisual == null)
            return;

        bool combo = AuraComboActive;
        float multiplier = combo ? AuraAttack.ComboRadiusMultiplier : 1f;
        float pulse = combo ? 1f + Mathf.Sin(Time.time * AuraAttack.ComboPulseSpeed) * AuraAttack.ComboPulseAmount : 1f;
        _remoteAuraVisual.transform.localScale = Vector3.one * (_auraScale.value * multiplier * pulse);

        if (combo == _remoteComboApplied)
            return;

        _remoteComboApplied = combo;
        AuraAttack.ApplyComboTint(_remoteAuraVisual, combo);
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
        _remoteComboApplied = false;
        return visual;
    }

    private void ClearRemoteAura()
    {
        if (_remoteAuraVisual == null)
            return;

        Destroy(_remoteAuraVisual);
        _remoteAuraVisual = null;
        _remoteComboApplied = false;
    }

    public int GetLevel(string id)
    {
        return _activeAttacks.TryGetValue(id, out var atk) ? atk.level : -1;
    }

    public void OnTick(float delta)
    {
        if (!isOwner)
            return;
        if (!enabled)
            return;

        var health = GetComponent<PlayerHealth>();
        if (health != null && health.currentHealth <= 0)
            return;

        foreach (var atk in _activeAttacks)
            atk.Value.Tick();
    }
}
