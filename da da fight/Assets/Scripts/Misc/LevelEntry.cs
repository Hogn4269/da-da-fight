using UnityEngine;
using TMPro;
using PurrNet;
using System.Linq;

public class LevelEntry : NetworkIdentity
{
    [SerializeField] private UnityEngine.UI.Image icon;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text descriptionText;

    private AttackData _attackData;
    private UpgradeUIManager _uiManager;
    private int _entryIndex;
    private int _playerIndex; 
    private AttackHandler _myAttackHandler; 

    public void Init(AttackData attack, UpgradeUIManager manager, int index, int playerIndex)
    {
        _attackData = attack;
        _uiManager = manager;
        _entryIndex = index;
        _playerIndex = playerIndex;

        if (icon != null) icon.sprite = attack.icon;
        if (nameText != null) nameText.text = attack.attackName;

        var handlers = FindObjectsOfType<AttackHandler>();
        _myAttackHandler = handlers.FirstOrDefault(h => h.playerIndex == playerIndex);

        if (_myAttackHandler != null && descriptionText != null)
        {
            int currentLevel = _myAttackHandler.GetLevel(attack.attackId);
            descriptionText.text = attack.GetLevelDescription(currentLevel); 
        }
    }

    private void Update()
    {

        if (!gameObject.activeInHierarchy || !isOwner) return;

        KeyCode targetKey = KeyCode.Alpha1 + _entryIndex; 
        if (Input.GetKeyDown(targetKey))
        {
            PickUpgrade();
        }
    }

    private void PickUpgrade()
    {
        if (!isOwner || _myAttackHandler == null) return;
        
        _myAttackHandler.AddAttack(_attackData);
        
        _uiManager.HideUpgradeForPlayer(_playerIndex);
    }
}