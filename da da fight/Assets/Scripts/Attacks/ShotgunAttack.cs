using UnityEngine;

public class ShotgunAttack : Attack
{
    private float _lastCastTime;
    private GameObject _projectilePrefabObj;
    private AttackHandler _handler;

    protected override void OnInitialize()
    {
        var shotgunData = data as ShotgunData;
        if (shotgunData != null && shotgunData.projectilePrefab != null)
            _projectilePrefabObj = shotgunData.projectilePrefab;
    }

    private AttackHandler Handler
    {
        get
        {
            if (_handler == null)
                _handler = GetComponentInParent<AttackHandler>();
            return _handler;
        }
    }

    public override void Tick()
    {
        var shotgunData = data as ShotgunData;
        if (shotgunData == null || _projectilePrefabObj == null)
            return;

        ShotgunLevelData levelData = shotgunData.GetLevelData(level);

        if (_lastCastTime + levelData.cooldown > Time.time)
            return;
        _lastCastTime = Time.time;
        AudioManager.Play(AudioManager.Sfx.Shoot);

        bool explosive = Handler != null && Handler.ExplosiveShotgunActive;

        Vector3 forward = transform.forward;
        float startAngle = -levelData.spreadAngle / 2f;
        float angleStep = levelData.projectileCount > 1 ? levelData.spreadAngle / (levelData.projectileCount - 1) : 0f;

        for (int i = 0; i < levelData.projectileCount; i++)
        {
            float currentAngle = startAngle + (angleStep * i);
            Quaternion rotation = Quaternion.AngleAxis(currentAngle, Vector3.up) * Quaternion.LookRotation(forward);
            Vector3 direction = rotation * Vector3.forward;
            Vector3 spawnPos = transform.position + transform.forward * 0.5f;

            GameObject projObj = Instantiate(_projectilePrefabObj, spawnPos, Quaternion.LookRotation(direction));

            SimpleProjectile proj = projObj.GetComponent<SimpleProjectile>();
            if (proj != null)
                proj.Initialize(levelData.damage, levelData.speed, levelData.duration, explosive, Handler);
        }
    }
}

public static class ExplosiveShotgun
{
    public const float BlastRadius = 2f;
    public const float BlastLifetime = 0.25f;

    // Orange, and transparent enough that the burst reads as a flash.
    public static readonly Color BlastTint = new Color(1f, 0.45f, 0.08f, 0.5f);
    public static readonly Color PelletTint = new Color(1f, 0.55f, 0.05f, 1f);

    public static void TintPellet(GameObject projectile)
    {
        if (projectile == null)
            return;

        var renderers = projectile.GetComponentsInChildren<Renderer>(true);
        var block = new MaterialPropertyBlock();
        foreach (var renderer in renderers)
        {
            renderer.GetPropertyBlock(block);
            block.SetColor("_BaseColor", PelletTint);
            block.SetColor("_Color", PelletTint);
            renderer.SetPropertyBlock(block);
        }
    }

    public static void PlayBlast(Vector3 position, float radius, GameObject template)
    {
        GameObject blast;
        if (template != null)
        {
            blast = Object.Instantiate(template, position, Quaternion.identity);
            blast.SetActive(true);
        }
        else
        {
            blast = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            var collider = blast.GetComponent<Collider>();
            if (collider != null)
                Object.Destroy(collider);
        }

        blast.name = "ExplosiveBlast";
        // The Aura sphere mesh has radius 0.5, so this scale matches BlastRadius in the world.
        blast.transform.localScale = Vector3.one * Mathf.Max(0.1f, radius * 2f);

        var renderers = blast.GetComponentsInChildren<Renderer>(true);
        var block = new MaterialPropertyBlock();
        foreach (var renderer in renderers)
        {
            renderer.GetPropertyBlock(block);
            block.SetColor("_BaseColor", BlastTint);
            block.SetColor("_Color", BlastTint);
            renderer.SetPropertyBlock(block);
        }

        Object.Destroy(blast, BlastLifetime);
        AudioManager.Play(AudioManager.Sfx.Explosion);
    }
}
