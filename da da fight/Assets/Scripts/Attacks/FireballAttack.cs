using UnityEngine;

public class FireballAttack : Attack
{  
   [SerializeField] private SimpleProjectile _projectile;
   private FireballData.LevelData _levelData;
   private  float _lastCastTime;

   protected  override void OnInitialize()
   {
        var FireballData = (FireballData)data;
        _levelData = FireballData.GetLevelData(level);
   }

   public  override void Tick()
   {
        if(_lastCastTime + _levelData.cooldown > Time.time)
            return;
        _lastCastTime = Time.time;
        AudioManager.Play(AudioManager.Sfx.Shoot);

        for (int i = 0; i < _levelData.projectileCount; i++)
        {
            var direction = Random.insideUnitSphere;
            direction.y = 0;
            direction.Normalize();
            var projectile = Instantiate(_projectile, transform.position + Vector3.up * 0.5f, Quaternion.LookRotation(direction));
            projectile.Initialize(_levelData.damage, _levelData.speed);
        }
   }
}
