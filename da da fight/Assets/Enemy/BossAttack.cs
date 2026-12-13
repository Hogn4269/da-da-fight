using UnityEngine;
using PurrNet;

public class BossAttack : NetworkBehaviour
{
    [Header("Nova 震地波")]
    [SerializeField] private float novaInterval = 7f;      // 每隔幾秒震一次
    [SerializeField] private float novaTelegraph = 1.2f;   // 圓盤擴大預兆時間
    [SerializeField] private float novaRadius = 5f;        // 爆炸半徑
    [SerializeField] private int novaDamage = 20;

    [Header("扇形彈幕")]
    [SerializeField] private float shootInterval = 4f;
    [SerializeField] private float minShootRange = 3f;     // 太近唔射 (留返畀 Nova 懲罰)
    [SerializeField] private int projectileCount = 3;
    [SerializeField] private float spreadAngle = 30f;
    [SerializeField] private GameObject bossProjectilePrefab;

    private float _novaTimer;
    private float _shootTimer;
    private bool _novaCharging;
    private GameObject _novaDisc;

    // 部部機各自運行 (同小怪一致)，每部機只扣「自己嘅玩家」，自動實現雙人同步
    private void Update()
    {
        var target = GetNearestAlivePlayer();
        if (target == null) return;

        // ---------- Nova 循環 ----------
        _novaTimer += Time.deltaTime;

        if (!_novaCharging && _novaTimer >= novaInterval)
        {
            _novaCharging = true;
            _novaTimer = 0f;
            SpawnNovaDisc();
        }
        else if (_novaCharging)
        {
            GrowNovaDisc();
            if (_novaTimer >= novaTelegraph)
                DetonateNova();
        }

        // ---------- 彈幕循環 ----------
        _shootTimer += Time.deltaTime;
        if (_shootTimer >= shootInterval)
        {
            _shootTimer = 0f;
            if (Vector3.Distance(target.position, transform.position) >= minShootRange)
                FireSpread(target);
        }
    }

    // ===== Nova =====
    private void SpawnNovaDisc()
    {
        _novaDisc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        _novaDisc.name = "NovaDisc";
        Destroy(_novaDisc.GetComponent<Collider>()); // 唔好擋物理
        _novaDisc.transform.SetParent(transform);
        _novaDisc.transform.localPosition = new Vector3(0, 0.05f, 0);
        _novaDisc.transform.localScale = new Vector3(0.1f, 0.01f, 0.1f);
        _novaDisc.GetComponent<Renderer>().material.color = new Color(1f, 0.15f, 0.15f, 0.6f);
    }

    private void GrowNovaDisc()
    {
        if (_novaDisc == null) return;
        float t = Mathf.Clamp01(_novaTimer / novaTelegraph);
        float size = Mathf.Lerp(0.1f, novaRadius * 2f, t);
        _novaDisc.transform.localScale = new Vector3(size, 0.01f, size);
    }

    private void DetonateNova()
    {
        // 每部機只檢查「自己擁有嘅玩家」有冇喺範圍內
        foreach (var p in PlayerHealth.allPlayers.Values)
        {
            if (p == null || !p.isOwner || p.currentHealth <= 0) continue;

            if (Vector3.Distance(p.transform.position, transform.position) <= novaRadius)
            {
                p.ChangeHealth(-novaDamage);
                Debug.Log("[Boss] Nova 命中玩家！");
            }
        }

        if (_novaDisc != null) Destroy(_novaDisc);
        _novaDisc = null;
        _novaCharging = false;
        _novaTimer = 0f;
        AudioManager.Play(AudioManager.Sfx.Explosion);
    }

    // ===== 彈幕 =====
    private void FireSpread(Transform target)
    {
        Vector3 baseDir = (target.position - transform.position).normalized;
        AudioManager.Play(AudioManager.Sfx.Shoot);

        for (int i = 0; i < projectileCount; i++)
        {
            float offset = (i - (projectileCount - 1) / 2f) * spreadAngle;
            Vector3 dir = Quaternion.Euler(0, offset, 0) * baseDir;

            var proj = Instantiate(bossProjectilePrefab, transform.position + Vector3.up * 0.5f, Quaternion.LookRotation(dir));
            proj.name = "BossProjectile";
        }
    }

    private Transform GetNearestAlivePlayer()
    {
        Transform nearest = null;
        float best = float.MaxValue;

        foreach (var p in PlayerHealth.allPlayers.Values)
        {
            if (p == null || p.currentHealth <= 0) continue;
            float d = Vector3.Distance(p.transform.position, transform.position);
            if (d < best) { best = d; nearest = p.transform; }
        }
        return nearest;
    }
}