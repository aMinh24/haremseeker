using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DG.Tweening;
using NaughtyAttributes;
using Newtonsoft.Json;
using Spine.Unity;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LevelUp : MonoBehaviour
{
    [Button]
    private void TestAction()
    {

    }

    [Header("UI")]
    public Button CloseButton;
    public TextMeshProUGUI name;
    public Canvas canvas;

    [Header("Unit detail UI (unit)")]
    [SerializeField] public Transform unitSkeletonTrans;
    [SerializeField] private GameObject skeletonUnitPrefab;

    [Header("Elements")]
    [HideInInspector] public GameObject currentElementGO;
    public Transform elementWrapperTF;
    public GameObject fireElement;
    public GameObject windElement;
    public GameObject earthElement;
    public GameObject waterElement;
    [Header("Spine")]
    private SkeletonGraphic skeletonUnit;
    private SpineAnimator unitSA;
    private GameObject _currentUnitGO;
    private string animName = null;
    private float animDuration = 0.2f;
    public GameObject SpineAnimator;

    public Button LevelUpButton;
    [Header("Level")]
    public GameObject unitLevelContainer;
    public Sprite enableSprite;
    public Sprite disableSprite;

    private UnitConfig _unitConfig;
    public UnitConfig unitConfig
    {
        get => _unitConfig;
        set
        {
            _unitConfig = value;
            Debug.Log("khoa in unittconfig:" + _unitConfig.unitInfo.id);
            RefreshUI();
        }
    }

    [Header("Fx")]
    public GameObject LevelUpFx;

    [Header("Materials")]
    public GameObject materialListSection;
    public Transform materialListTrans;
    public GameObject MaterialBlockPrefab;
    private List<MaterialBlock> requirementResourceList = new List<MaterialBlock>();

    [Header("Stats")]
    public TextMeshProUGUI currentLevel;
    public TextMeshProUGUI nextLevel;

    public TextMeshProUGUI currentBonus;
    public TextMeshProUGUI nextBonus;

    public GameObject arrow;

    public GameObject currentMaxLevelIcon;
    public GameObject nextMaxLevelIcon;

    private bool _init = true;
    private readonly int MAX_LEVEL = 5;

    [HideInInspector]
    public string nextLevelText;
    [HideInInspector]
    public string nextBonusText;

    private string _currentUnitId;

    private bool _isAnimating = false;

    private void Awake()
    {
        CloseButton.onClick.AddListener(Close);

        LevelUpButton.onClick.AddListener(async () =>
        {
            await UpgradeUnitLevel();
        });

        // GameStorage.AddImportCardEvent(ReloadInfo);
    }

    private void OnDestroy()
    {
        //GameStorage.RemoveImportCardEvent(ReloadInfo);
    }



    private void OnDisable()
    {
        LevelUpFx.SetActive(false);
        LevelUpButton.gameObject.SetActive(true);

        _isAnimating = false;
    }

    public bool IsOpen()
    {
        return gameObject.activeSelf;
    }

    public void Open()
    {
        gameObject.SetActive(true);
        Init();
    }

    public void Close()
    {
        gameObject.SetActive(false);
    }

    private void Init()
    {
        if (_init)
        {
            canvas.overrideSorting = true;
            canvas.sortingLayerName = "Modals";
            canvas.sortingOrder = 10;

            _init = false;
        }
    }

    private bool IsNotLastLevel()
    {
        return unitConfig.resource.Star < MAX_LEVEL;
    }

    public void RefreshUI()
    {
        Debug.Log("khoa check in refresh :" + _currentUnitId + "/" + unitConfig.resource.Id);
        if (_currentUnitId != unitConfig.resource.Id)
        {
            // Render info
            name.text = unitConfig.unitInfo.LocaleDisplayData.name;

            // Unit spine
            RenderUnit();

            // level
            RenderUnitLevel();

            // Unit element
            StartCoroutine(RenderUnitElement());

            RenderBonusStats();
            if (!_isAnimating)
            {
                LevelUpButton.gameObject.SetActive(IsNotLastLevel());
            }

            if (IsNotLastLevel())
            {
                materialListSection.gameObject.SetActive(true);

                RenderMaterialList();
            }
            else
            {
                materialListSection.gameObject.SetActive(false);
            }
        }
        else
        {
            RenderUnitLevel();
            RenderBonusStats();

            if (!_isAnimating)
            {
                LevelUpButton.gameObject.SetActive(IsNotLastLevel());
            }

            if (IsNotLastLevel())
            {
                materialListSection.gameObject.SetActive(true);

                RenderMaterialList();
            }
            else
            {
                materialListSection.gameObject.SetActive(false);
            }
        }

        _currentUnitId = unitConfig.resource.Id;
        print("refresh UI");
    }

    private void RenderUnit()
    {
        if (_currentUnitGO != null)
        {
            Destroy(_currentUnitGO);
            ResetSpineSkeleton();
        }

        _currentUnitGO = Instantiate(skeletonUnitPrefab);
        _currentUnitGO.transform.SetParent(unitSkeletonTrans);
        _currentUnitGO.transform.localScale = new Vector3(2f, 2f, 2f);

        RectTransform unitRT = _currentUnitGO.GetComponent<RectTransform>();
        unitRT.localPosition = new Vector2(0, -20f);

        // unitRT.anchoredPosition = new Vector2(0, -0.2009125f);

        skeletonUnit = _currentUnitGO.GetComponent<SkeletonGraphic>();

        StartCoroutine(Common.loadSkeleton(unitConfig.unitInfo.skeletonAssetUri, SkeletonLoaded));
    }

    private void RenderBonusStats()
    {
        var level = unitConfig.resource.Star;

        RenderLevel(currentLevel, level);
        currentMaxLevelIcon.gameObject.SetActive(level == MAX_LEVEL);

        RenderTerrainBonusStat(currentBonus, level);

        if (level < MAX_LEVEL)
        {
            nextLevel.transform.parent.gameObject.SetActive(true);
            nextBonus.transform.parent.gameObject.SetActive(true);

            nextLevelText = RenderLevel(nextLevel, level + 1);
            nextMaxLevelIcon.gameObject.SetActive((level + 1) == MAX_LEVEL);

            nextBonusText = RenderTerrainBonusStat(nextBonus, level + 1);

            arrow.gameObject.SetActive(true);
        }
        else
        {
            nextLevel.transform.parent.gameObject.SetActive(false);
            nextBonus.transform.parent.gameObject.SetActive(false);
            arrow.gameObject.SetActive(false);
        }
    }

    private string RenderLevel(TextMeshProUGUI textObj, int value)
    {
        textObj.text = value.ToString();

        return value.ToString();
    }

    private string RenderTerrainBonusStat(TextMeshProUGUI textObj, int value)
    {
        var stat = GetTerrainBonusStat(value);

        var valuePostfix = stat.percent ? "%" : "";


        var action = stat.action.ToString();
        switch (stat.action)
        {
            case CellEffectType.Attack:
                action = "atk";
                break;
            case CellEffectType.Speed:
                action = "spd";
                break;
            case CellEffectType.MaxHp:
                action = "maxHP";
                break;
            case CellEffectType.HpEarnAtActionPhase:
                action = "heal";
                break;
            case CellEffectType.BlockAddDefenceAtActionPhase:
                action = "block";
                break;
        }

        var text = $"{stat.value}{valuePostfix} {action}";
        textObj.text = text;

        return text;
    }

    private CellInfoUnitEffectData GetTerrainBonusStat(int level)
    {
        var cellInfo = Common.cellInfoData.cells.ToList().Find(cellInfo => cellInfo.element == unitConfig.unitInfo.element);
        Logger.Info("cell", JsonConvert.SerializeObject(cellInfo));

        var supportEffect = cellInfo.supportEffect1;
        switch (level)
        {
            case 1:
                supportEffect = cellInfo.supportEffect1;
                break;
            case 2:
                supportEffect = cellInfo.supportEffect2;
                break;
            case 3:
                supportEffect = cellInfo.supportEffect3;
                break;
            case 4:
                supportEffect = cellInfo.supportEffect4;
                break;
            case 5:
                supportEffect = cellInfo.supportEffect5;
                break;
        }

        return supportEffect;
    }

    private void RenderMaterialList()
    {
        var resourceList = Common.gameConfig.GameStorage.Resources;
        var requiredMaterialList = CardDesk.Instance != null ? CardDesk.Instance.GetRequiredMaterialList(unitConfig.resource.Star) : new List<ProductInputResource>();

        if (requirementResourceList.Count > 0)
        {
            requirementResourceList.ForEach((materialBlock) =>
            {
                Destroy(materialBlock.gameObject);
            });

            requirementResourceList.Clear();
        }

        List<bool> isSufficient = new List<bool>();

        foreach (var resource in requiredMaterialList)
        {

            var materialItem = Instantiate(MaterialBlockPrefab, materialListTrans);
            var controller = materialItem.GetComponent<MaterialBlock>();

            var currentResource = 0;
            switch (resource.id)
            {
                case "DP":
                    currentResource = unitConfig.resource.Dp;
                    var tempResource = new ProductInputResource(unitConfig.resource.ResourceId, resource.quantity);

                    controller.materialData = tempResource;

                    break;
                default:
                    currentResource = resourceList.Values.ToList().Find(product => product.ResourceId == resource.id)?.Count ?? 0;
                    controller.materialData = resource;

                    break;
            }

            controller.currentResourceAmount = currentResource;
            controller.materialQuantity = 1;

            isSufficient.Add(controller.isSufficient);

            if (isSufficient.Contains(false))
            {
                LevelUpButton.interactable = false;
            }
            else
            {
                LevelUpButton.interactable = true;
            }

            requirementResourceList.Add(controller);
        }
    }

    private IEnumerator RenderUnitElement()
    {

        var elementPrefab = fireElement;
        switch (unitConfig.unitInfo.element)
        {
            case ElementType.Fire:
                break;
            case ElementType.Wind:
                elementPrefab = windElement;
                break;
            case ElementType.Earth:
                elementPrefab = earthElement;
                break;
            case ElementType.Water:
                elementPrefab = waterElement;
                break;
        }

        // DestroyInGame prev GO
        if (currentElementGO != null)
        {
            Destroy(currentElementGO);
        }

        currentElementGO = Instantiate(elementPrefab, elementWrapperTF);
        yield return new WaitForSeconds(0.1f);

        // Common.setSortingLayerOffset(currentElementGO, "Base", 11);

        Common.setRenderLayer(currentElementGO, "Modal");
        Common.setSortingLayerOffset(currentElementGO, "Modals", 11);
        
        currentElementGO.transform.localScale = new Vector3(0, 0, 0);
        yield return IE_ElementAnimDisplay(new Vector3(100f, 100f, 100f));
    }

    public IEnumerator IE_ElementAnimDisplay(Vector3 scale)
    {
        // RectTransform rt = imgElement.transform.GetComponent<RectTransform>();
        Tween tween = currentElementGO.transform.DOScale(scale, animDuration)
            .SetEase(Ease.OutBack);
        yield return tween.WaitForCompletion();
    }

    private void SkeletonLoaded(string asset, string data, SkeletonDataAsset skeletonDataAsset)
    {
        unitSA = new SpineAnimator(skeletonDataAsset, SpineAnimator.transform, true);
        unitSA.SetAnimation("idle");
        unitSA.setSkin(0);
        unitSA.Reload();

        skeletonUnit.skeletonDataAsset = unitSA.skeletonDataAsset;
        animName = unitSA.skeletonAnimation.AnimationState.ToString();
        skeletonUnit.AnimationState.SetAnimation(0, animName, true);
    }

    private void ResetSpineSkeleton()
    {
        foreach (Transform child in SpineAnimator.transform)
        {
            Destroy(child.gameObject);
        }
    }

    private async Task UpgradeUnitLevel()
    {
        try
        {
            var rs = await ServerController.Instance.RpcClient.UpgradeUnitLevel(
                Common.gameConfig.Session,
                unitConfig.resource.Id
            );
            // Debug.Log("khoa check in upgrade " + rs);
            
            // Fx
            LevelUpFx.SetActive(false);
            LevelUpFx.SetActive(true);
            SoundManager.Instance?.PlaySfx(SfxClips.ClickMain);
            
            LevelUpButton.gameObject.SetActive(false);

            await GameStorage.ReloadResourceByCategories(new List<ResourceCategories>() { ResourceCategories.Unit, ResourceCategories.Resource });

            ReloadInfo();
        }
        catch (Exception e)
        {
            Logger.Exception(e);

            ModalController.Instance?.ShowAlert("Error", "Server error! Please try again.");
        }
    }

    private void ReloadInfo()
    {
        _isAnimating = true;
        var newUnitConfig = Common.gameConfig?.AccountUnits?.Find(unit => unit.unitInfo.id == unitConfig.unitInfo.id);
        if (newUnitConfig == null)
        {
            _isAnimating = false;
            return;
        }

        // refresh level up 
        unitConfig = newUnitConfig;

        // refresh main UI
        if (CardDesk.Instance?.heroSlotGroups != null)
        {
            var updatedSlot = CardDesk.Instance.heroSlotGroups.heroSlots?.Find(slot => slot.unitConfig.unitInfo.id == unitConfig.unitInfo.id);
            if (updatedSlot != null) updatedSlot.unitConfig = newUnitConfig;

            // refresh Card desk
            var heroDesk = CardDesk.Instance.heroSlotGroups.heroDeskObj != null ? CardDesk.Instance.heroSlotGroups.heroDeskObj.GetComponent<HeroDesk>() : null;
            if (heroDesk != null) heroDesk.unitConfig = newUnitConfig;
        }

        LevelUpButton.gameObject.SetActive(IsNotLastLevel());

        _isAnimating = false;
    }


    private void RenderUnitLevel()
    {
        try
        {
            var level = _unitConfig.resource.Star;
            for (var i = 0; i < MAX_LEVEL; i++)
            {
                var item = unitLevelContainer.transform.GetChild(i).GetComponent<Image>();
                item.sprite = i < level ? enableSprite : disableSprite;
            }
        }
        catch (Exception e)
        {
            Logger.Error("HeroDesk>RenderUnitLevel", e.ToString());
        }
    }
}
