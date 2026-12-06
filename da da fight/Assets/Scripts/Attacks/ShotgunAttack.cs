using UnityEngine;

public class ShotgunAttack : Attack
{
    private float _lastCastTime;
    private GameObject _projectilePrefabObj; 

    protected override void OnInitialize()
    {
        
        var shotgunData = data as ShotgunData;
        if (shotgunData != null && shotgunData.projectilePrefab != null)
        {
            _projectilePrefabObj = shotgunData.projectilePrefab;
        }
    }

    public override void Tick()
    {
        var shotgunData = data as ShotgunData;
        if (shotgunData == null || _projectilePrefabObj == null) return;

        ShotgunLevelData levelData = shotgunData.GetLevelData(level);

        if (_lastCastTime + levelData.cooldown > Time.time) return;
        _lastCastTime = Time.time;
        AudioManager.Play(AudioManager.Sfx.Shoot);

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
            {
                proj.Initialize(levelData.damage, levelData.speed, levelData.duration); 
            }
        }
    }
}