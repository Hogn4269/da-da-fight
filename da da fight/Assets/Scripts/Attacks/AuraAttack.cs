using UnityEngine;

public class AuraAttack : Attack
{
    // Close enough to start the combo. At or under 4 units counts as about 3 to 4 units apart.
    public const float ComboActivateDistance = 4f;

    // Slightly farther than the start distance so standing on the edge does not flicker.
    public const float ComboReleaseDistance = 4.75f;

    public const float ComboRadiusMultiplier = 2f;
    public const int ComboDamageMultiplier = 2;

    // Matches the size Aura already used before the combo existed.
    public const float VisualRadiusScale = 1.2f;

    public const float ComboPulseSpeed = 5.5f;
    public const float ComboPulseAmount = 0.08f;

    // Same transparent Aura material as the normal sphere. The cyan is brighter,
    // and the alpha stays near the material's 0.48 so players and the floor
    // show through the larger combo sphere.
    public static readonly Color ComboTint = new Color(0.5f, 1f, 1f, 0.35f);

    private static MaterialPropertyBlock _tintBlock;

    private float _lastTickTime;
    [SerializeField] private GameObject visualAuraPrefab;

    private GameObject _currentVisualAura;
    private AttackHandler _handler;
    private bool _visualCombo;
    private int _visualInstanceId;

    public static bool IsWithinComboDistance(bool comboAlreadyActive, Vector3 a, Vector3 b)
    {
        a.y = 0f;
        b.y = 0f;
        float limit = comboAlreadyActive ? ComboReleaseDistance : ComboActivateDistance;
        return (a - b).sqrMagnitude <= limit * limit;
    }

    public static void ApplyComboTint(GameObject visual, bool combo)
    {
        if (visual == null || !visual.TryGetComponent(out Renderer renderer))
            return;

        if (!combo)
        {
            renderer.SetPropertyBlock(null);
            return;
        }

        _tintBlock ??= new MaterialPropertyBlock();
        _tintBlock.Clear();
        _tintBlock.SetColor("_BaseColor", ComboTint);
        _tintBlock.SetColor("_Color", ComboTint);
        renderer.SetPropertyBlock(_tintBlock);
    }

    protected override void OnInitialize()
    {
        _lastTickTime = 0f;
        var auraData = data as AuraData;
        if (auraData == null)
            return;

        AuraLevelData levelData = auraData.GetLevelData(level);
        SpawnVisualAura(levelData.radius);
        // The new sphere has no tint yet. LateUpdate applies it before the frame renders.
        _visualInstanceId = 0;
    }

    private void SpawnVisualAura(float radius)
    {
        if (_currentVisualAura != null)
        {
            Destroy(_currentVisualAura);
            _currentVisualAura = null;
        }

        _currentVisualAura = Instantiate(visualAuraPrefab, transform);
        _currentVisualAura.name = "AuraVisual_Instance";
        _currentVisualAura.transform.localPosition = Vector3.zero;
        _currentVisualAura.transform.localScale = Vector3.one * (radius * VisualRadiusScale);
    }

    private bool IsBoosted()
    {
        if (_handler == null)
            _handler = GetComponentInParent<AttackHandler>();
        return _handler != null && _handler.AuraComboActive;
    }

    public override void Tick()
    {
        var auraData = data as AuraData;
        if (auraData == null)
            return;

        AuraLevelData levelData = auraData.GetLevelData(level);

        if (_lastTickTime + levelData.tickRate > Time.time)
            return;
        _lastTickTime = Time.time;

        bool combo = IsBoosted();
        float radius = combo ? levelData.radius * ComboRadiusMultiplier : levelData.radius;
        int damage = combo ? levelData.damage * ComboDamageMultiplier : levelData.damage;

        Collider[] hitColliders = Physics.OverlapSphere(transform.position, radius);

        foreach (var hit in hitColliders)
        {
            if (hit.transform.root == transform.root)
                continue;
            if (hit.gameObject.name.Contains("AuraVisual"))
                continue;

            EnemyHealth enemy = hit.GetComponent<EnemyHealth>();
            if (enemy != null)
                enemy.DealDamage(damage);
        }
    }

    private void LateUpdate()
    {
        if (_currentVisualAura == null || data is not AuraData auraData)
            return;

        bool combo = IsBoosted();
        int instanceId = _currentVisualAura.GetInstanceID();
        if (combo != _visualCombo || instanceId != _visualInstanceId)
        {
            _visualCombo = combo;
            _visualInstanceId = instanceId;
            ApplyComboTint(_currentVisualAura, combo);
        }

        float radius = auraData.GetLevelData(level).radius;
        if (combo)
            radius *= ComboRadiusMultiplier;

        float pulse = combo ? 1f + Mathf.Sin(Time.time * ComboPulseSpeed) * ComboPulseAmount : 1f;
        _currentVisualAura.transform.localScale = Vector3.one * (radius * VisualRadiusScale * pulse);
    }

    private void OnDestroy()
    {
        if (_currentVisualAura != null)
            Destroy(_currentVisualAura);
    }
}
