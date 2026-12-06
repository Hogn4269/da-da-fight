using UnityEngine;

public class AuraAttack : Attack
{
    private float _lastTickTime;
    [SerializeField] private GameObject visualAuraPrefab; 
    
    private GameObject _currentVisualAura;

        protected override void OnInitialize()
    {
        _lastTickTime = 0f;
        var auraData = data as AuraData;
        if (auraData == null) return;
        AuraLevelData levelData = auraData.GetLevelData(level);
        SpawnVisualAura(levelData.radius);
    }

    
    private void SpawnVisualAura(float radius)
    {
        
        if (_currentVisualAura != null)
        {
            Destroy(_currentVisualAura);
            _currentVisualAura = null;
        }
        _currentVisualAura = Instantiate(visualAuraPrefab, this.transform);
        _currentVisualAura.name = "AuraVisual_Instance";
        _currentVisualAura.transform.localPosition = Vector3.zero;
        _currentVisualAura.transform.localScale = new Vector3(radius * 1.2f, radius * 1.2f, radius * 1.2f);
    }

    public override void Tick()
    {
        var auraData = data as AuraData;
        if (auraData == null) return;

        AuraLevelData levelData = auraData.GetLevelData(level);

        if (_lastTickTime + levelData.tickRate > Time.time) return;
        _lastTickTime = Time.time;
        Collider[] hitColliders = Physics.OverlapSphere(transform.position, levelData.radius);

        foreach (var hit in hitColliders)
        {
            if (hit.transform.root == this.transform.root) continue;
            if (hit.gameObject.name.Contains("AuraVisual")) continue; 

            EnemyHealth enemy = hit.GetComponent<EnemyHealth>();
            
            if (enemy != null) 
            {
                enemy.DealDamage(levelData.damage);
            }
        }
    }

    private void OnDestroy()
    {
        if (_currentVisualAura != null)
            Destroy(_currentVisualAura);
    }
}