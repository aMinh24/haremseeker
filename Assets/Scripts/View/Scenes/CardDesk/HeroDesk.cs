using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using HaremSeeker.Contracts;
using NaughtyAttributes;
using Newtonsoft.Json;
using Spine;
using Spine.Unity;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class HeroDesk : MonoBehaviour
{
    public delegate GearUpgradeValidationResult HeroDeskGetGearValidateDelegate(string gearId);

    [Header("Unit detail UI (Info)")]
    [SerializeField] public Image imgElement;
    [SerializeField] public TextMeshProUGUI textName;
    [SerializeField] public TextMeshProUGUI textAtk;
    [SerializeField] public TextMeshProUGUI textHp;
    [SerializeField] public TextMeshProUGUI textSpd;
    [SerializeField] public TextMeshProUGUI textEql;
    [SerializeField] public TextMeshProUGUI textAttackMode;
    [SerializeField] public List<Sprite> elementSprites;
    [Header("Unit detail UI (unit)")]
    [SerializeField] public Transform unitSkeletonTrans;
    [SerializeField] private GameObject skeletonUnitPrefab;
    [SerializeField] public Material motionBurMaterialLarge;
    [SerializeField] public Material motionBurMaterialSmall;
    [Header("Unit detail UI (Gears)")]
    [SerializeField] public GameObject itemLists;
    [SerializeField] public Sprite itemDefaultBg;
    [SerializeField] public Sprite itemUpgradeBg;
    [Header("Unit detail UI (SKills)")]
    [SerializeField] public GameObject skillLists;
    [Header("Elements")]
    [HideInInspector] public GameObject currentElementGO;
    public Transform elementWrapperTF;
    public GameObject fireElement;
    public GameObject windElement;
    public GameObject earthElement;
    public GameObject waterElement;
    [Header("Other UI")]
    [SerializeField] public GameObject upgradeModal;
    public Button evolutionBtn;
    [Header("Level up")]
    public Button levelUpBtn;
    public TextMeshProUGUI levelUpBtnSubText;
    public GameObject LevelUpNotificationIcon;
    public GameObject unitLevelContainer;
    private SkeletonGraphic skeletonUnitGraphic;
    private SpineAnimator unitSA;
    private GameObject _currentUnitGO;
    private string animName = null;
    private bool isShow = false;
    private bool isHide = false;
    private float animDuration = 0.2f;
    public Action onUpgrade = null;

    // [HideInInspector] public GameObject tooltipObj;
    [SerializeField] private GameObject tooltipPrefab;

    [Header("Hero detail tab controller")]
    public TabController HeroDetailTabController;

    [HideInInspector]
    public Dictionary<string, GearUpgradeValidationResult> gearValidateItems = new Dictionary<string, GearUpgradeValidationResult>();

    public Action onLevelUpButonClick;

    private readonly int MAX_LEVEL = 5;

    private bool _hasSetElementCanvasLayer = false;
    //private UserHeroSlot _userHeroSlotItem;
    //[HideInInspector]
    //public UserHeroSlot userHeroSlotItem
    //{
    //	get { return _userHeroSlotItem; }
    //	set
    //	{
    //		_userHeroSlotItem = value;
    //		Debug.Log(value.name);
    //		textName.text = value.name.ToString();
    //		//imgElementLoaded(value.avatar);

    //		StartCoroutine(IE_LoadSkeleton(value.type - 1));
    //		//StartCoroutine(IE_LoadElementFromURL(value.elementUri));
    //		imgElement.sprite = elementSprites[value.element - 1];

    //	}
    //}
    private UnitConfig _unitConfig;
    public UnitConfig unitConfig
    {
        get => _unitConfig;
        set
        {
            _unitConfig = value;
            print("hero desk unit config change " + unitConfig.resource.Dp);
            RenderHeroDesk();
        }
    }

    // private void loadedImage(string image, string data, Sprite sprite)
    // {
    // 	if (data.Contains("/amors")) item1.sprite = sprite;
    // 	if (data.Contains("/charms")) item2.sprite = sprite;
    // 	if (data.Contains("/rings")) item3.sprite = sprite;
    // 	if (data.Contains("/weapons")) item4.sprite = sprite;
    // }

    private Canvas canvas;
    private RectTransform canvasRect;

    private void RenderDPRatio()
    {
        var configs = Common.gameConfig?.GameStorage?.unitLevelUpgradeResourceConfig?.unitLevelUpgradeResource?.ToList();
        if (configs == null || configs.Count == 0 || unitConfig.resource.Star > configs.Count)
        {
            levelUpBtnSubText.text = "Max";
            return;
        }

        var requiredMaterialList = CardDesk.Instance != null ? CardDesk.Instance.GetRequiredMaterialList(unitConfig.resource.Star) : new List<ProductInputResource>();
        var dpReq = requiredMaterialList.Find(rs => rs.id == "DP");
        if (dpReq == null)
        {
            levelUpBtnSubText.text = "Max";
            return;
        }

        var currentDp = unitConfig.resource.Dp;
        var requiredDp = dpReq.quantity;

        levelUpBtnSubText.text = $"DP: {currentDp}/{requiredDp}";
    }

    private bool IsLastLevel()
    {
        var configs = Common.gameConfig?.GameStorage?.unitLevelUpgradeResourceConfig?.unitLevelUpgradeResource?.ToList();
        if (configs == null || configs.Count == 0 || unitConfig.resource.Star > configs.Count) return true;

        var requiredMaterialList = CardDesk.Instance != null ? CardDesk.Instance.GetRequiredMaterialList(unitConfig.resource.Star) : new List<ProductInputResource>();
        var reqDpItem = requiredMaterialList.Find(rs => rs.id == "DP");
        var lastMaterialList = CardDesk.Instance != null ? CardDesk.Instance.GetRequiredMaterialList(configs.Count) : new List<ProductInputResource>();
        var lastDpItem = lastMaterialList.Find(material => material.id == "DP");
        if (reqDpItem == null || lastDpItem == null) return true;

        return reqDpItem.quantity >= lastDpItem.quantity;
    }

    private void Awake()
    {
        evolutionBtn.interactable = false;
        // levelUpBtn.interactable = false;

        levelUpBtn.onClick.AddListener(() =>
        {
            onLevelUpButonClick?.Invoke();
        });

        HeroDetailTabController.OnTabSelect = OnHeroDetailTabSelectEvent;
        
        SetSpineLayer();
    }

    private void SetSpineLayer()
    {
        var order = 0;
        try
        {
            order = transform.GetComponentInParent<Canvas>().sortingOrder + 1;
        }
        catch (Exception e)
        {
            
        }
        
        Common.SetSortingLayer(LevelUpNotificationIcon.gameObject,"Modals",order);
    }

    public void RenderUnitStat()
    {
        var liveStat = _unitConfig.unitInfo.liveStat2(unitConfig.resource.Id);

        print(liveStat.ToJson());

        var atk = liveStat != null && liveStat.ContainsKey("atk") ? liveStat["atk"] : _unitConfig.unitInfo.atk;
        var hp = liveStat != null && liveStat.ContainsKey("hp") ? liveStat["hp"] : _unitConfig.unitInfo.hp;
        var spd = liveStat != null && liveStat.ContainsKey("spd") ? liveStat["spd"] : _unitConfig.unitInfo.spd;
        var eql = liveStat != null && liveStat.ContainsKey("eql") ? liveStat["eql"] : _unitConfig.unitInfo.eql;
        textAtk.text = RenderStatString(_unitConfig.unitInfo.atk, atk);
        textHp.text = RenderStatString(_unitConfig.unitInfo.hp, hp);
        textSpd.text = RenderStatString(_unitConfig.unitInfo.spd, spd);
        textEql.text = RenderStatString(_unitConfig.unitInfo.eql, eql);

        textAttackMode.text = _unitConfig.unitInfo.action switch
        {
            ActionType.BasicAtk => LanguageKeys.Single.Text(),
            ActionType.Idle => LanguageKeys.Idle.Text(),
            ActionType.Heal => LanguageKeys.Heal.Text(),
            _ => textAttackMode.text
        };

        Common.capitalizeFirstWord(textAttackMode.text);

        StartCoroutine(RenderUnitElement());
    }

    private string RenderStatString(int baseStat, int currentStat)
    {
        return baseStat == currentStat ? $"{currentStat}" : $"{baseStat} <color=green>+{currentStat - baseStat}</color>";
    }

    private IEnumerator RenderUnitElement()
    {
        var elementPrefab = fireElement;
        switch (_unitConfig.unitInfo.element)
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
        if (currentElementGO == null)
        {
            currentElementGO = Instantiate(elementPrefab, elementWrapperTF);
            yield return new WaitForSeconds(0.1f);
        }

        if (!_hasSetElementCanvasLayer)
        {
            Common.setRenderLayer(currentElementGO, "Modal");
            Common.setSortingLayerOffset(currentElementGO, "Modals", 5);

            _hasSetElementCanvasLayer = true;
        }
        currentElementGO.transform.localScale = new Vector3(0, 0, 0);
        yield return IE_ElementAnimDisplay(new Vector3(100f, 100f, 100f));
    }

    public void RenderHeroDesk()
    {
        // Render info
        // imgElement.sprite = elementSprites[(int)_unitConfig.unitInfo.element - 1];
        textName.text = _unitConfig.unitInfo.LocaleDisplayData.name;

        // RenderUnitStat();

        // Render unit spine
        RenderUnit();
        // RenderSkills();
        // RenderGears();
        // RenderUnitAction();
        // RenderUnitLevel();

        // RenderDPRatio();
        // print("can level up " + CardDesk.Instance.CanLevelUp(unitConfig));
        // LevelUpNotificationIcon.SetActive(CardDesk.Instance.CanLevelUp(unitConfig));

        canvas = transform.GetComponentInParent<Canvas>();
        if (canvas == null) return;
        canvasRect = canvas.GetComponent<RectTransform>();

        HeroDetailTabController.SelectTabByIndex();

        if (CardDesk.Instance != null && !CardDesk.Instance.ShouldAnimated()) return;

        // RectTransform elementRT = imgElement.transform.GetComponent<RectTransform>();
        // elementRT.localScale = new Vector3(0f, 0f, 1f);

        // foreach (Transform child in itemLists.transform)
        // {
        //     RectTransform rt = child.GetComponent<RectTransform>();
        //     rt.localScale = new Vector3(0f, 0f, 1f);
        // }
        // foreach (Transform child in skillLists.transform)
        // {
        //     RectTransform rt = child.GetComponent<RectTransform>();
        //     Vector3 lastPos = rt.position;
        //     lastPos.x = rt.position.x - 4f;
        //     rt.position = lastPos;
        // }

        // Color color = textName.color;
        // color.a = 0f;
        // textName.color = color;
        // textAtk.color = color;
        // textHp.color = color;
        // textSpd.color = color;
        // textEql.color = color;

        Logger.Info("Rendered here");

        Common.setObjOpacity(textName.gameObject, 0f);
        Common.setObjOpacity(textAtk.gameObject, 0f);
        Common.setObjOpacity(textHp.gameObject, 0f);
        Common.setObjOpacity(textSpd.gameObject, 0f);
        Common.setObjOpacity(textEql.gameObject, 0f);
        Common.setObjOpacity(textAttackMode.gameObject, 0f);

        StartCoroutine(IE_ChangeTextNameAlpha());
        StartCoroutine(IE_ChangeUnitInfoTextAlpha());

        // StartCoroutine(IE_ItemListsAnimDisplay(0.05f, 0.06f, new Vector3(1f, 1f, 1f), true));
        // StartCoroutine(IE_SkillListsAnimDisplay(0.05f, 0.02f, 4f, true));
        // StartCoroutine(IE_ChangeTextAlpha());
        
        // HeroDetailTabController.SelectTabByIndex();
    }

    private void RenderUnitLevel()
    {
        try
        {
            var enableSprite = unitLevelContainer.transform.GetChild(0).GetComponent<Image>().sprite;
            var disableSprite = unitLevelContainer.transform.GetChild(MAX_LEVEL - 1).GetComponent<Image>().sprite;
            var level = _unitConfig.resource.Star;
            for (var i = 0; i < MAX_LEVEL; i++)
            {
                var item = unitLevelContainer.transform.GetChild(i).GetComponent<Image>();
                item.sprite = i < level ? enableSprite : disableSprite;
                print(item.name);
            }
        }
        catch (Exception e)
        {
            Logger.Error("HeroDesk>RenderUnitLevel", e.ToString());
        }
    }

    public IEnumerator IE_ChangeTextNameAlpha(float alpha = 1f)
    {
        yield return new WaitForSeconds(0.05f);
        Common.setObjOpacity(textName.gameObject, alpha);
    }
    public IEnumerator IE_ChangeUnitInfoTextAlpha(float alpha = 1f)
    {
        yield return new WaitForSeconds(0.05f);

        Common.setObjOpacity(textAtk.gameObject, alpha);
        Common.setObjOpacity(textHp.gameObject, alpha);
        Common.setObjOpacity(textSpd.gameObject, alpha);
        Common.setObjOpacity(textEql.gameObject, alpha);
        Common.setObjOpacity(textAttackMode.gameObject, alpha);
    }

    private void RenderUnit()
    {
        if (_currentUnitGO == null)
        {
            _currentUnitGO = Instantiate(skeletonUnitPrefab);
            _currentUnitGO.transform.SetParent(unitSkeletonTrans);

            _currentUnitGO.transform.localScale = new Vector3(2.3f, 2.3f, 2.3f);
            RectTransform unitRT = _currentUnitGO.GetComponent<RectTransform>();

            unitRT.anchoredPosition = new Vector2(0f, -19f);
            unitRT.localPosition = new Vector3(unitRT.localPosition.x, unitRT.localPosition.y, 0f);

            skeletonUnitGraphic = _currentUnitGO.GetComponent<SkeletonGraphic>();
            // skeletonUnitGraphic

            StartCoroutine(Common.loadSkeleton(_unitConfig.unitInfo.skeletonAssetUri, skeletonLoaded));
        }
    }
    private void RenderSkills()
    {
        // Re-order skill by passive -> skill2 -> skill3
        var skills = new List<UnitSkill>();
        _unitConfig.unitInfo.skills.ForEach(id =>
        {
            var found = Common.unitInfoData.unitSkills.FirstOrDefault(x => x.id == id);
            if (found != null) skills.Add(found);
        });

        var orderedSkills = skills.OrderBy(item => item.slot).ToList();

        foreach (Transform skillTF in skillLists.transform)
        {
            var index = skillTF.GetSiblingIndex();
            if (index >= orderedSkills.Count) continue;
            var skillComponent = skillTF.gameObject.GetComponent<HeroDeskSkillItem>();
            var skill = orderedSkills[index];

            // Logger.Info("RenderSkills", skill.id);

            skillComponent.ShowTooltip = (skill,parentTrans) =>
            {
                StartCoroutine(IE_ShowTooltip(skill, parentTrans));
            };
            
            skillComponent.RenderSkill(skill, index);
        }
    }

    private void RenderGears()
    {
        gearValidateItems.Clear();
        foreach (Transform gearTf in itemLists.transform)
        {
            var index = gearTf.GetSiblingIndex();
            if (_unitConfig?.unitInfo?.gears == null || index >= _unitConfig.unitInfo.gears.Count) continue;
            var gearItem = gearTf.gameObject.GetComponent<HeroDeskGearItem>();
            if (gearItem == null) continue;
            gearItem.unitId = unitConfig.unitInfo.id;
            var gearId = _unitConfig.unitInfo.gears[index];
            var gearValidateItem = GameStorage.ValidateGearUpgrade(unitConfig, gearId);
            if (gearValidateItem == null) continue;
            gearValidateItems[gearId] = gearValidateItem;

            gearItem.imgUri = $"Gears/{gearId}.png";
            gearItem.gearId = gearId;
            gearItem.GetGearValidateDelegate = GetGearValidateDelegate;
            gearItem.afterUpgrade = () =>
            {
                // Re-render gear item
                RenderHeroDesk();
                onUpgrade?.Invoke();
            };

            gearItem.RenderGear();
            // Tutorial
            if (index == 0)
            {
                gearItem.tag = "TutorialObject";
            }
        }
    }

    private GearUpgradeValidationResult GetGearValidateDelegate(string gearId)
    {
        return gearValidateItems[gearId];
    }

    private void RenderUnitAction()
    {
        var canEvolve = false;

        evolutionBtn.interactable = canEvolve;
    }

    public void ToggleSkillListVisibility(bool isActive)
    {
        Common.setObjOpacity(skillLists.gameObject, isActive ? 1 : 0);
    }

    public IEnumerator IE_SkillListsAnimDisplay(float delayStart, float delayDisplay, float offsetPosX = 4f, bool isEnableBlur = false)
    {
        yield return new WaitForSeconds(delayStart);
        foreach (Transform child in skillLists.transform)
        {
            RectTransform rt = child.GetComponent<RectTransform>();

            Transform imgTrans = child.Find("Img");
            if (imgTrans == null) continue;
            Image img = imgTrans.GetComponent<Image>();
            // StartCoroutine(IE_ImageMotionBlur(img, isEnableBlur, motionBurMaterialLarge));

            Transform imgDetailTrans = child.Find("IconDetail");
            if (imgDetailTrans == null) continue;

            Image imgDetail = imgDetailTrans.GetComponent<Image>();
            StartCoroutine(IE_ImageMotionBlur(imgDetail, isEnableBlur, motionBurMaterialSmall));

            Vector3 offsetPos = rt.position;
            offsetPos.x = rt.position.x + offsetPosX;

            Tween tween = rt.DOMove(offsetPos, animDuration)
                .SetEase(Ease.OutQuad);
            //yield return tween.WaitForCompletion();

            tween.OnComplete(onComplete);

            void onComplete()
            {
                // StartCoroutine(IE_ImageMotionBlur(img, false, motionBurMaterialLarge));
                // StartCoroutine(IE_ImageMotionBlur(imgDetail, false, motionBurMaterialSmall));
            }
            yield return new WaitForSeconds(delayDisplay);
        }
    }

    public IEnumerator IE_ImageMotionBlur(Image img, bool isEnable = false, Material material = null)
    {
        if (img != null) img.material = isEnable ? material : null;
        // Debug.Log(motionBurMaterialLarge);
        yield return null;
    }

    public IEnumerator IE_ItemListsAnimDisplay(float delayStart, float delayDisplay, Vector3 doScale, bool isEnableBlur = false)
    {
        yield return new WaitForSeconds(delayStart);
        foreach (Transform child in itemLists.transform)
        {
            var itemRTF = child.GetComponent<RectTransform>();
            var component = child.GetComponent<HeroDeskGearItem>();

            // Transform imgBaseTrans = child.Find("ItemBase");
            // if (imgBaseTrans == null) continue;
            var gearImg = component.Wrapper.GetComponentInChildren<Image>();
            // Transform imgDetailTrans = child.Find("IconDetail");
            // if (imgDetailTrans == null) continue;
            var alertIconImg = component.AlertIcon.GetComponent<Image>();

            // StartCoroutine(IE_ImageMotionBlur(gearImg, isEnableBlur, motionBurMaterialLarge));
            // StartCoroutine(IE_ImageMotionBlur(alertIconImg, isEnableBlur, motionBurMaterialSmall));

            Tween tween = itemRTF.DOScale(doScale, animDuration)
                .SetEase(Ease.OutBack);

            tween.OnComplete(() =>
            {
                // StartCoroutine(IE_ImageMotionBlur(gearImg, false, motionBurMaterialLarge));
                // StartCoroutine(IE_ImageMotionBlur(alertIconImg, false, motionBurMaterialSmall));
            });

            yield return new WaitForSeconds(delayDisplay);
        }
    }

    public IEnumerator IE_UnitSkeletonAnimDisplay(float offsetPosX, bool isEnableBlur = false)
    {
        print("anim display!");
        yield return null;
        
        RectTransform rt = unitSkeletonTrans.GetComponent<RectTransform>();
        
        Transform baseTrans = unitSkeletonTrans.Find("Base");
        
        // Image baseImg = baseTrans.GetComponent<Image>();

        // temporary disable base animation
        // StartCoroutine(IE_ImageMotionBlur(baseImg, isEnableBlur, motionBurMaterialLarge));

        // yield return new WaitForSeconds(0.1f);
        Vector3 offsetPos = rt.position;
        print("posdebug offsetPos " + offsetPos.x);

        offsetPos.x = rt.position.x + offsetPosX;

        print("posdebug offsetPos after" + offsetPos.x);
        
        Tween tween = rt.DOMoveX(offsetPos.x, animDuration)
            .SetEase(Ease.OutQuad);

        tween.OnComplete(onComplete);

        void onComplete()
        {
            // StartCoroutine(IE_ImageMotionBlur(baseImg, false, motionBurMaterialLarge));
        }
    }


    public IEnumerator IE_ElementAnimDisplay(Vector3 scale)
    {
        // RectTransform rt = imgElement.transform.GetComponent<RectTransform>();
        Tween tween = currentElementGO.transform.DOScale(scale, animDuration)
            .SetEase(Ease.OutBack);
        yield return tween.WaitForCompletion();
    }

    private void skeletonLoaded(String asset, String data, SkeletonDataAsset skeletonDataAsset)
    {
        unitSA = new SpineAnimator(skeletonDataAsset, this.transform, true);
        unitSA.SetAnimation("idle");
        unitSA.setSkin(0);
        unitSA.Reload();

        skeletonUnitGraphic.skeletonDataAsset = unitSA.skeletonDataAsset;
        animName = unitSA.skeletonAnimation.AnimationState.ToString();
        skeletonUnitGraphic.AnimationState.SetAnimation(0, animName, true);
        
        RectTransform unitSkeletonRT = unitSkeletonTrans.GetComponent<RectTransform>();
        
        Vector3 unitLastPos = unitSkeletonRT.position;
        unitLastPos.x = unitSkeletonRT.position.x + 6.5f;

        unitSkeletonRT.position = unitLastPos;
        
        StartCoroutine(IE_UnitSkeletonAnimDisplay(-6.5f, true));
    }

    public void OnHeroDetailTabSelectEvent(int tabIndex)
    {
        if (unitConfig == null) return;
        print("selected tab " + tabIndex);

        switch (tabIndex)
        {
            case 0:
                // imgElement.sprite = elementSprites[(int)_unitConfig.unitInfo.element - 1];

                RectTransform elementRT = imgElement.transform.GetComponent<RectTransform>();
                elementRT.localScale = new Vector3(0f, 0f, 1f);

                RenderUnitStat();
                RenderUnitAction();
                RenderUnitLevel();

                RenderDPRatio();
                LevelUpNotificationIcon.SetActive(CardDesk.Instance != null && CardDesk.Instance.CanLevelUp(unitConfig));

                break;
            case 1:
                RenderGears();

                foreach (Transform child in itemLists.transform)
                {
                    RectTransform rt = child.GetComponent<RectTransform>();
                    rt.localScale = new Vector3(0f, 0f, 1f);
                }

                StartCoroutine(IE_ItemListsAnimDisplay(0.05f, 0.06f, new Vector3(1.65f, 1.65f, 1.65f), true));

                break;
            case 2:
                RenderSkills();
                // foreach (Transform child in skillLists.transform)
                // {
                //     RectTransform rt = child.GetComponent<RectTransform>();
                //     Vector3 lastPos = rt.position;
                //     lastPos.x = rt.position.x - 4f;
                //     rt.position = lastPos;
                // }
                //
                // StartCoroutine(IE_SkillListsAnimDisplay(0.05f, 0.1f, -4f, true));

                break;
        }

    }

    private HeroDeskSkillTooltip _skillTooltip;
    public IEnumerator IE_ShowTooltip(UnitSkill skill, Transform parentTrans)
    {
        // return if current skill is displaying
        if (_skillTooltip != null && _skillTooltip.skillData.id == skill.id)
        {
            yield break;
        }
        
        var tooltipObj = Instantiate(tooltipPrefab);
        
        StartCoroutine(IE_ShowAnim(tooltipObj));
        
        HeroDeskSkillTooltip heroSkillTooltip = tooltipObj.transform.GetComponent<HeroDeskSkillTooltip>();
        _skillTooltip = heroSkillTooltip;
        
        // Set Skill data
        heroSkillTooltip.Render(skill);

        yield return null;
        
        // Set Position
        Transform tooltipCanvasTrans = tooltipObj.transform.Find("Canvas");
        
        if (tooltipCanvasTrans == null) yield break;

        RectTransform canvasRect = tooltipCanvasTrans.GetComponent<RectTransform>();
        
        RectTransform rt = transform.GetComponent<RectTransform>();

        float posX = rt.position.x;
        float posY = rt.position.y + 1.5f;

        Vector3 offsetPos = new Vector3(posX, posY / 100f, rt.position.z);
        
        var modalCamGO = GameObject.FindGameObjectWithTag("ModalCamera");
        Camera modalCamera = null;
        if (modalCamGO != null) modalCamGO.TryGetComponent<Camera>(out modalCamera);
        if (modalCamera == null) modalCamera = Camera.main;
        Vector2 screenPoint = modalCamera != null ? modalCamera.WorldToScreenPoint(offsetPos) : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
        
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPoint, null, out var canvasPos);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(parentTrans.GetComponent<RectTransform>(), screenPoint, modalCamera, out var targetPos);
        
        // Set Tooltip position
        Vector3 tooltipPos = heroSkillTooltip.WrapperTrans.localPosition;
        
        Vector3 statusBlocksTransSize = heroSkillTooltip.StatusBlocksTrans.GetComponent<RectTransform>().sizeDelta;
        Vector3 tooltipBlockSize = heroSkillTooltip.UIObjectTrans.GetComponent<RectTransform>().sizeDelta;
        
        tooltipPos = canvasPos;

        tooltipPos.x = canvasPos.x + (statusBlocksTransSize.x + 20f)/ 2 - 56f;
        tooltipPos.y = (tooltipBlockSize.y * 1/2  - targetPos.y) / 7;
        
        heroSkillTooltip.WrapperTrans.localPosition = tooltipPos;
        
        // Set Arrow Position
        Vector3 arrowPos = heroSkillTooltip.arrow.localPosition;
        arrowPos.x = parentTrans.localPosition.x - Math.Sign(parentTrans.localPosition.x) * 58f;

        heroSkillTooltip.arrow.localPosition = arrowPos;

        // On Click outside event
        heroSkillTooltip.clickOutsideDetector.OnClickOutside = () =>
        {
            // tooltipObj.SetActive(false);
            Destroy(tooltipObj);
        };
    }

    private static IEnumerator IE_ShowAnim(GameObject obj)
    {
        Common.setObjOpacity(obj,0f);
        yield return new WaitForSeconds(0.1f);
        Common.setObjOpacity(obj,1f);
    }
}

public class GearUpgradeValidationResult
{
    public UnitGear gear;
    public UnitConfig unitConfig;
    public GearUpgradeInfo gearUpgradeInfo;
    public int availableGold;
    public int availableSmithinIron;
    public int availableBlueprint;
    public string blueprintResourceId;
    public int level;
    public bool isMaxLevel;
    public bool canUpgrade;
}