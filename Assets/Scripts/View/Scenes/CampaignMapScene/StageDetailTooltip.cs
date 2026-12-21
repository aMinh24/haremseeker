using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using TMPro;
using System.Linq;


public class StageDetailTooltip : MonoBehaviour
{
    public List<Image> enemyAvatars = new List<Image>(3);
    public List<GameObject> AvatarLoaders = new List<GameObject>(3);
    public List<GameObject> enemyElementGOs = new List<GameObject>(3);
    public List<Image> enemyElements = new List<Image>(3);
    public TextMeshProUGUI title;
    private CampaignStageV2 _currentStage;
    [HideInInspector] public ElementalSpriteRenderer elementalRenderer;
    private Vector3 defaultPos;
    public Sprite disabledAvatar;
    public void Awake()
    {
        defaultPos = transform.position;
        elementalRenderer = GetComponent<ElementalSpriteRenderer>();
    }

    public void Start()
    {
        ResetAvatar();
    }

    public void ShowStageInfo(CampaignStageV2 stage, Vector2 position)
    {
        _currentStage = stage;
        transform.position = position;
        StartCoroutine(RenderStageInfo());
    }

    public void Hide()
    {
        transform.position = defaultPos;
        _currentStage = null;
        ResetAvatar();
    }

    public void ResetAvatar()
    {
        if (!(enemyAvatars?.Any() ?? false))
        {
            Logger.Error("enemyAvatars is null or empty");
            return;
        }
        foreach (var enemyAvatar in enemyAvatars)
        {
            if (enemyAvatar == null) continue;
            enemyAvatar.sprite = disabledAvatar ?? null;
        }
    }

    private IEnumerator RenderStageInfo()
    {
        title.text = _currentStage.LocaleDisplayData.name ?? _currentStage.id;
        var enemies = new List<UnitConfig>();
        _currentStage.enemyIds.ForEach(id => {
            var config = Common.gameConfig.Units.First(item => item.unitInfo.id == id);
            enemies.Add(config);
        });

        for (int index = 0; index < enemyAvatars.Count; index++)
        {
            AvatarLoaders[index].SetActive(true);
            if (index > enemies.Count - 1) {
                yield return StartCoroutine(Common.RenderEmpty(enemyAvatars[index]));
                enemyElementGOs[index].SetActive(false);
                AvatarLoaders[index].SetActive(false);
                yield break;
            }
            enemyElementGOs[index].SetActive(true);
            yield return StartCoroutine(Common.RenderUnitAvatar(enemies[index].unitInfo.id, enemyAvatars[index]));
            elementalRenderer.RenderElemental(enemyElements[index], enemies[index].unitInfo.element);
            AvatarLoaders[index].SetActive(false);
        }
    }
}
