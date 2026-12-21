using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

namespace Game.Tablet.Scenes.CampaignMapScene
{
    public class Tablet_CampaignStageTooltip : MonoBehaviour
    {
          [SerializeField] private List<UnitAvatarWithElement> _enemyAvatars;
    [SerializeField] private TextMeshProUGUI _name;
    [SerializeField] private ElementalSpriteRenderer _elementalRenderer;
    
    
    private Vector3 _defaultPos;
    private CampaignStageV2 _currentStage;
    public void Awake()
    {
        _defaultPos = transform.position;
        _elementalRenderer = GetComponentInChildren<ElementalSpriteRenderer>();
        if (_elementalRenderer == null)
        {
            Logger.Error("ElementalSpriteRenderer not found");
        }
    }

    public void Start()
    {
        
        // Assign elementalRenderer to each enemyAvatar
        foreach (var enemyAvatar in _enemyAvatars)
        {
            if (enemyAvatar == null)
            {
                Logger.Error("enemyAvatar is null");
                continue;
            }
            enemyAvatar.ElementalRenderer = _elementalRenderer;
        }
        
        ResetAvatar();
    }

    public void ShowStageInfo(CampaignStageV2 stage, Vector2 position)
    {
        if (stage == null)
        {
            Logger.Error("Stage is null");
        }
        _currentStage = stage;
        transform.position = position;
        RenderStageInfo();
    }

    public void Hide()
    {
        transform.position = _defaultPos;
        _currentStage = null;
        ResetAvatar();
    }

    public void ResetAvatar()
    {
        foreach (var enemyAvatar in _enemyAvatars)
        {
            if (enemyAvatar == null)
            {
                Logger.Error("enemyAvatar is null");
                continue;
            }
            enemyAvatar.Reset();
        }
    }

    private void RenderStageInfo()
    {
        _name.text = _currentStage.LocaleDisplayData.name ?? _currentStage.id;
        var enemies = _currentStage.enemyIds.Select(id => {
            var config = Common.gameConfig.Units.FirstOrDefault(item => item.unitInfo.id == id);
            if (config == null) {
                Logger.Error("Unit config not found for id: " + id);
                return null;
            }

            return config;
        }).ToList();

        for (int index = 0; index < _enemyAvatars.Count; index++)
        {
            if (index < enemies.Count)
            {
                _enemyAvatars[index].UnitInfo = enemies[index].unitInfo;
            }
            else
            {
                _enemyAvatars[index].Reset();
            }
        }
    }
    }
}