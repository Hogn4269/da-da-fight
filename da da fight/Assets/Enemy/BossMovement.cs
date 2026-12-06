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
    [SerializeField] private float telegraphTime = 0.8f;  // 蓄力時間 (變紅警告)
    [SerializeField] private float chargeSpeed = 9f;      // 衝鋒速度
    [SerializeField] private float chargeDuration = 0.45f;// 衝鋒持續時間
    [SerializeField] private float recoverTime = 0.6f;    // 衝完硬直 (反擊窗口)

    [Header("視覺 (可選)")]
    [SerializeField] private Renderer bodyRenderer;       // 蓄力時變紅用

    private BossState _state = BossState.Chase;
    private float _stateTimer;
    private float _nextChargeTime;
    private Vector3 _chargeDirection;
    private Color _originalColor;

    private void Awake()
    {
        if (bodyRenderer != null)
            _originalColor = bodyRenderer.material.color;
    }

    private void Update()
    {
        // ⚠️ 注意：如果你嘅 EnemyMovement 冇 isServer 檢查 (即係部部機自己跑)，
        //    就刪走呢行，保持同小怪一致。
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

        // 蓄力變紅 = 視覺警告
        if (bodyRenderer != null)
        {
            bodyRenderer.material.color =
                (s == BossState.Telegraph) ? Color.red : _originalColor;
        }
    }
}