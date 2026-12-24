using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using NaughtyAttributes;
using TMPro;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.UI;
using Random = System.Random;


public class GearUpgradeModal : MonoBehaviour
{
    [Header("Gear UI")]
    public TextMeshProUGUI ModalTitle;
    public Image ItemImg;
    public TextMeshProUGUI errorTMP;
    [HideInInspector] public string imgUri;

    [Header("Upgrade UI")]
    // Gear lv
    public TextMeshProUGUI levelValTMP;
    public TextMeshProUGUI levelUpValTMP;
    public Image levelUpArrow;

    // Main stat
    public TextMeshProUGUI mainstatNameTMP;
    public TextMeshProUGUI mainstatValTMP;
    public TextMeshProUGUI mainstatUpValTMP;
    public TextMeshProUGUI infoText;
    // Resource
    public UpgradeResourceItem gold;
    public UpgradeResourceItem blueprint;
    public UpgradeResourceItem iron;
    // Rate
    public GameObject upgradeRateTextGroup;
    public TextMeshProUGUI successRateTMP;

    [Header("FX")]
    public GameObject SuccessFx;
    public GameObject FailedFx;

    [Header("Other UI")]
    public TextMeshProUGUI resultTextPrefab;
    public GameObject Loader;
    public Button upgradeBtn;
    private GearUpgrade gearUpgrade;
    private int _mslValue = 0;
    private int _mslUpValue = 0;
    private int _msValue = 0;
    private GameObject prevResultText;
    private float _successRate;
    private UnitGear gear;
    private UnitConfig unitConfig;
    
    [HideInInspector] public Action<string> afterUpgrade = null;
    [HideInInspector] public string gearId;
    [HideInInspector] public HeroDesk.HeroDeskGetGearValidateDelegate GetGearValidateDelegate;
    private readonly Throttle _throttle = new Throttle(1);

    [Button]
    public void TriggerSuccessUpgrade()
    {
        StartCoroutine(SpawnFx(SuccessFx));

    }

    [Button]
    public void TriggerFailedUpgrade()
    {
        StartCoroutine(SpawnFx(FailedFx));
    }

    private IEnumerator SpawnFx(GameObject fx)
    {
        var fxGO = Instantiate(fx, this.transform);
        fxGO.SetActive(true);
        fxGO.transform.localPosition = new Vector3(
            fxGO.transform.localPosition.x,
            fxGO.transform.localPosition.y,
            0);
        yield return new WaitForSeconds(1f);
        Destroy(fxGO);
    }

    public void RenderGear()
    {
        var gearValidateItem = GetGearValidateDelegate(gearId);
        gear = gearValidateItem.gear;
        unitConfig = gearValidateItem.unitConfig;
        var canUpgrade = !gearValidateItem.isMaxLevel;
        var isUpgradable = gearValidateItem.canUpgrade;
        var gearLevel = gearValidateItem.level;
        var gearUpgradeInfo = gearValidateItem.gearUpgradeInfo;

        GetValues(gearLevel);

        RenderGearInfo(gear.name, imgUri);

        var statFrom = (gearLevel == 0 ? 0 : gear.levels[gearLevel - 1]);
        var statTo = (canUpgrade ? gear.levels[gearLevel] : 0);

        levelValTMP.text = gearLevel.ToString();
        mainstatNameTMP.text = $"{gear.mainstat}:";
        mainstatValTMP.text = $"{statFrom}";
        
        
        print($"canUpgrade {canUpgrade} {gearValidateItem}");

        if (gearUpgradeInfo is not null)
        {
            levelUpValTMP.text = $"{(gearLevel + 1).ToString()}";
            mainstatUpValTMP.text = $"{statTo} <color=green>(+{statTo - statFrom})</color>";
            gold.SetResourceAmount(gearValidateItem.availableGold, gearUpgradeInfo.gold);
            blueprint.SetResourceAmount(gearValidateItem.availableBlueprint, gearUpgradeInfo.blueprint);
            iron.SetResourceAmount(gearValidateItem.availableSmithinIron, gearUpgradeInfo.smithingIron);

            SetupBlueprintTooltip(gear.name, gearValidateItem.blueprintResourceId);

            var baseStat = gear.mainstat switch
            {
                "ATK" => unitConfig.unitInfo.atk,
                "SPD" => unitConfig.unitInfo.spd,
                "EQL" => unitConfig.unitInfo.eql,
                _ => unitConfig.unitInfo.hp
            };

            var increasePercent = ((float)(baseStat + statTo)) / ((float)(baseStat + statFrom)) * 100;
            infoText.text= $"Increase Unit's {gear.mainstat} by {Common.round(increasePercent)-100}%";

        }
        else
        {
            mainstatValTMP.text = $"{statFrom} <color=green>(Max)</color>";
            levelUpValTMP.text = mainstatUpValTMP.text = "";
            var increasePercent = ((float)(unitConfig.unitInfo.atk + statFrom)) / ((float)(unitConfig.unitInfo.atk)) * 100;
            infoText.text= $"Increase Unit's {gear.mainstat} by {Common.round(increasePercent)-100}%";
            upgradeBtn.gameObject.SetActive(false);
        }

        gold.gameObject.SetActive(gearUpgradeInfo is not null && gearUpgradeInfo.gold > 0);
        blueprint.gameObject.SetActive(gearUpgradeInfo is not null && gearUpgradeInfo.blueprint > 0);
        iron.gameObject.SetActive(gearUpgradeInfo is not null && gearUpgradeInfo.smithingIron > 0);

        
        
        upgradeRateTextGroup.SetActive(canUpgrade);
        levelUpArrow.gameObject.SetActive(canUpgrade);
        successRateTMP.gameObject.SetActive(canUpgrade);
        successRateTMP.text = "100%";

        upgradeBtn.interactable = isUpgradable;
    }

    private void SetupBlueprintTooltip(string name, string resourceId)
    {
        var tooltip = blueprint.GetComponent<ButtonTooltip>();
        tooltip.buttonName = name + " blueprint";
        var parts = tooltip.buttonName.Split(" ");
        var splitIndex = (int)(parts.Length / 2);
        var result = "";
        for (var i = 0; i < parts.Length; i++)
        {
            result += parts[i] + " ";
            if (i == splitIndex) result += "\n";
        }
        tooltip.buttonName = result.Trim();
        
        //setup image of blueprint
        var image = blueprint.transform.GetChild(0).GetComponent<Image>();
        StartCoroutine(Common.RenderResourceIcon(resourceId, image));
    }

    private void Awake()
    {
        errorTMP.gameObject.SetActive(false);
        resultTextPrefab.text = "";
        Loader.SetActive(false);
    }

    private void GetValues(int val = 0)
    {
        _mslValue = GetValue(val);
        _mslUpValue = GetValue(val + 1, _mslValue);
        _msValue = _mslUpValue - _mslValue;
    }
    private int GetValue(int gearLevel = 0, int defaultValue = 0)
    {
        if (gearLevel == 0) return 0;
        if (gearLevel < gear.levels.Count) {
            return gear.levels[gearLevel-1];
        }
        return defaultValue;
      
    }
    private void SpriteCompleted(AsyncOperationHandle<Sprite> handle)
    {
        if (handle.Status == AsyncOperationStatus.Succeeded)
        {
            var result = handle.Result;
            if (ItemImg == null) return;
            ItemImg.sprite = result;
            ItemImg.color = Color.white;
            ItemImg.preserveAspect = true;
            // _itemImg.SetNativeSize();
        }
    }
    public void Close()
    {
        SoundManager.Instance.PlaySfx(SfxClips.Click);
        ModalController.Instance.CloseModal();
    }
    private void DisplayError(string message = "")
    {
        if (!errorTMP.gameObject.activeSelf) errorTMP.gameObject.SetActive(true);
        errorTMP.text = message;
    }
    private bool IsSuccessfulUpgrade(float rate)
    {
        double minimum = 0;
        double maximum = 1;
        Random random = new Random();
        var rolledNumber = random.NextDouble() * (maximum - minimum) + minimum;
        return rolledNumber * 1.0f <= rate;
    }

    
    public void Upgrade()
    {
        _throttle.Run(async () =>
        {
            Loader.SetActive(true);
        
            try
            {
                var result =
                    await ServerController.Instance.RpcClient.UpgradeGearLevel(Common.gameConfig.Session, unitConfig.resource.Id,
                        gear.id);

                await GameStorage.ReloadResourceByCategories(new List<ResourceCategories>(){ ResourceCategories.GearLevel, ResourceCategories.Resource, ResourceCategories.Blueprint });
            
                afterUpgrade?.Invoke(unitConfig.unitInfo.id);
            
                RenderGear();

                ModalController.Instance.ShowAlert( 
                    title:"Congratulation", 
                    message: "Upgrade gear success", 
                    shouldAnimate: false, 
                    backdropType: ModalBackdropType.DarkOverlay
                );
            }
            catch (Exception e)
            {
                print(e);
                ModalController.Instance.ShowError(message: $"Something went wrong!!\n {e.Message}");
            }
        
            Loader.SetActive(false); 
        });
    }

    
    private void RenderGearInfo(string name = "", string imgUri = null)
    {
        ModalTitle.text = name;
        if (imgUri == null) return;
        AsyncOperationHandle<Sprite> SpriteHandle = Addressables.LoadAssetAsync<Sprite>(imgUri);
        SpriteHandle.Completed += SpriteCompleted;
    }


    private IEnumerator ShowResult(bool isSuccess, float delayBeforeDisappearInSecond = 2f)
    {
        var resultText = Instantiate(resultTextPrefab.gameObject);
        resultText.transform.SetParent(resultTextPrefab.gameObject.transform.parent);
        resultText.transform.position = resultTextPrefab.gameObject.transform.position;
        resultText.transform.localScale = new Vector3(1f, 1f, 1f);
        var component = resultText.GetComponent<TextMeshProUGUI>();
        component.color = isSuccess ? Color.green : Color.red;
        component.text = isSuccess ? "Success" : "Failed";
        var tf = resultText.GetComponent<RectTransform>();
        var pos = resultText.transform.position;

        if (prevResultText != null)
        {
            Destroy(prevResultText);
        }
        prevResultText = resultText;


        DOTween.Sequence()
        .Append(tf.DOMoveY(pos.y - 0.3f, 0.2f).From())
        .Join(component.DOFade(0, 0.2f).From());

        yield return new WaitForSeconds(2f);

        DOTween.Sequence()
        .Append(tf.DOMoveY(pos.y - 0.3f, 0.2f))
        .Join(component.DOFade(0, 0.2f));

        yield return new WaitForSeconds(0.2f);

        Destroy(resultText.gameObject);
    }
}
