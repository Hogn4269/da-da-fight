using System.Collections.Generic;
using UnityEngine;
using PurrNet;

public class BossMovement : NetworkBehaviour
{
    private enum BossState { Chase, Telegraph, Charge, Recover }

    [Header("追擊")]
    [SerializeField] private float chaseSpeed = 2.5f;    // 比小怪慢，先有壓迫感
    [SerializeField] private float attackRange = 2f;     // 停低距離 (下一步攻擊_pattern 會用)

    [Header("衝鋒")]
    [SerializeField] private float chargeInterval = 6f;   // 每隔幾秒衝一次
    [SerializeField] private float telegraphTime = 0.8f;  // 蓄力時間 (變色警告)
    [SerializeField] private float chargeSpeed = 9f;      // 衝鋒速度
    [SerializeField] private float chargeDuration = 0.45f;// 衝鋒持續時間
    [SerializeField] private float recoverTime = 0.6f;    // 衝完硬直 (反擊窗口)

    [Header("視覺")]
    [SerializeField] private Renderer bodyRenderer;
    [SerializeField] private Material bodyMaterial;
    [SerializeField] private Color telegraphColor = Color.yellow;

    [SerializeField] private SyncVar<bool> _telegraphing = new(false);

    private BossState _state = BossState.Chase;
    private float _stateTimer;
    private float _nextChargeTime;
    private Vector3 _chargeDirection;
    private Renderer[] _bodyRenderers;
    private MaterialPropertyBlock _block;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");

    private void Awake()
    {
        CacheBodyRenderers();
        ApplyBodyMaterial();
    }

    protected override void OnSpawned()
    {
        base.OnSpawned();
        _telegraphing.onChanged += OnTelegraphChanged;
        ApplyTelegraphVisual(_telegraphing.value);
    }

    protected override void OnDespawned()
    {
        _telegraphing.onChanged -= OnTelegraphChanged;
        base.OnDespawned();
    }

    private void Update()
    {
        // 移動只喺伺服器跑。位置靠 NetworkTransform 同步，蓄力顏色靠 _telegraphing。
        if (!isServer) return;

        var target = GetNearestAlivePlayer();
        if (target == null) return; // 全部倒地時 Boss 企定定

        _stateTimer += Time.deltaTime;

        switch (_state)
        {
            case BossState.Chase:
                Chase(target);
                if (Time.time >= _nextChargeTime)
                    SetState(BossState.Telegraph);
                break;

            case BossState.Telegraph:
                FaceTowards(target.position); // 蓄力時停低 + 面向玩家
                if (_stateTimer >= telegraphTime)
                {
                    _chargeDirection = (target.position - transform.position).normalized;
                    SetState(BossState.Charge);
                }
                break;

            case BossState.Charge:
                transform.position += _chargeDirection * chargeSpeed * Time.deltaTime;
                if (_stateTimer >= chargeDuration)
                    SetState(BossState.Recover);
                break;

            case BossState.Recover:
                if (_stateTimer >= recoverTime)
                {
                    _nextChargeTime = Time.time + chargeInterval;
                    SetState(BossState.Chase);
                }
                break;
        }
    }

    private void Chase(Transform target)
    {
        Vector3 dir = target.position - transform.position;

        // 夠近就停低 (留返攻擊距離)，唔好貼實玩家
        if (dir.magnitude > attackRange)
        {
            transform.position += dir.normalized * chaseSpeed * Time.deltaTime;
            FaceTowards(target.position);
        }
    }

    // 追最近嘅「存活」玩家 (倒地嘅唔追，唔會踩屍)
    private Transform GetNearestAlivePlayer()
    {
        Transform nearest = null;
        float best = float.MaxValue;

        foreach (var p in PlayerHealth.allPlayers.Values)
        {
            if (p == null || p.currentHealth <= 0) continue;

            float d = Vector3.Distance(p.transform.position, transform.position);
            if (d < best)
            {
                best = d;
                nearest = p.transform;
            }
        }
        return nearest;
    }

    private void FaceTowards(Vector3 point)
    {
        Vector3 dir = point - transform.position;
        if (dir.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.LookRotation(dir);
    }

    private void SetState(BossState s)
    {
        _state = s;
        _stateTimer = 0f;

        bool telegraph = s == BossState.Telegraph;
        if (isServer)
            _telegraphing.value = telegraph;
        ApplyTelegraphVisual(telegraph);
    }

    private void OnTelegraphChanged(bool telegraphing)
    {
        ApplyTelegraphVisual(telegraphing);
    }

    private void CacheBodyRenderers()
    {
        var found = new List<Renderer>();
        foreach (var renderer in GetComponentsInChildren<Renderer>(true))
        {
            if (renderer is MeshRenderer || renderer is SkinnedMeshRenderer)
                found.Add(renderer);
        }

        if (bodyRenderer != null && !found.Contains(bodyRenderer))
            found.Add(bodyRenderer);

        _bodyRenderers = found.ToArray();
        if (bodyRenderer == null && _bodyRenderers.Length > 0)
            bodyRenderer = _bodyRenderers[0];
    }

    private void ApplyBodyMaterial()
    {
        if (bodyMaterial == null || _bodyRenderers == null) return;

        foreach (var renderer in _bodyRenderers)
        {
            if (renderer == null) continue;
            renderer.sharedMaterial = bodyMaterial;
        }
    }

    private void ApplyTelegraphVisual(bool telegraphing)
    {
        if (_bodyRenderers == null || _bodyRenderers.Length == 0)
            CacheBodyRenderers();
        if (_bodyRenderers == null) return;

        foreach (var renderer in _bodyRenderers)
        {
            if (renderer == null) continue;
            if (!telegraphing)
            {
                renderer.SetPropertyBlock(null);
                continue;
            }

            _block ??= new MaterialPropertyBlock();
            renderer.GetPropertyBlock(_block);
            _block.SetColor(BaseColorId, telegraphColor);
            _block.SetColor(ColorId, telegraphColor);
            renderer.SetPropertyBlock(_block);
        }
    }
}
