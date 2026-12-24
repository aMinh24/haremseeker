using System;
using System.Collections;
using System.Collections.Generic;
using Game.Modals.BrokkrForge;
using NaughtyAttributes;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Random = System.Random;
using UnityEngine.Serialization;

public class UpgradeInfoGear : MonoBehaviour
{
   [Header("Brokk Controller")] public BrokkrForgeController brokkContorller;
   public GameObject backgroundContainer;
   [Header("Gear upgrade UI")]
   public TextMeshProUGUI nameGear;
   public GameObject addBtn;
   public Image gearImg;
   public GameObject infoGear;
   public GameObject gearUpgradeStatSection;

   public Image wrapperImg;
   public Sprite itemDefaultBg;
   public Sprite itemMaxUpgradeBg;

   public List<Sprite> gearFrameList = new List<Sprite>();
   
   [Header("Gear lv")]
   // Gear lv
   public GameObject groupLevel;
   public TextMeshProUGUI levelValTMP;
   public TextMeshProUGUI levelUpValTMP;
   [Header("Main stat")]
   // Main stat
   public GameObject groupMainstat;
   public TextMeshProUGUI mainstatNameTMP;
   public TextMeshProUGUI mainstatValTMP;
   public TextMeshProUGUI mainstatUpValTMP;

   public GameObject arrowIcon;
   [Header("Rate")]
   // Rate
   public TextMeshProUGUI successRateTMP;
   public GameObject outLineGroup;
   public GameObject successRateInfo;
   public Button upgradeBtn;

   [Header("Resource")]
   // Resource
   public UpgradeResourceItem gold;
   public UpgradeResourceItem blueprint;
   public UpgradeResourceItem iron;

   [Header("Upgrade result")]
   // Info when upgrade
   public GameObject levelUpInfoGear;
   public TextMeshProUGUI upgradedGearName;
   public Image upgradedGearBackground;
   public Image upgradedGearIcon;
   public GameObject upgradeResultPanel;
   [FormerlySerializedAs("failController")] public GameObject failedInfoGO;
   [FormerlySerializedAs("successfulController")] public GameObject successInfoGO;
   public TextMeshProUGUI levelAfterUpgrade;
   public TextMeshProUGUI mainStatAfterUpgrade;
   public TextMeshProUGUI valueMainStatAfterUpgrade;
   public Button skipBtn;
   
   
   [Header("FX")]
   public GameObject SuccessFx;
   public GameObject FailedFx;
  
   [Header("Other UI")]
   public TextMeshProUGUI resultTextPrefab;
   public GameObject Loader;
   private GearUpgrade gearUpgrade;
   private int _mslValue = 0;
   private int _mslUpValue = 0;
   private int _msValue = 0;
   private GameObject prevResultText;
   private float _successRate;
   private UnitGear _gear;
   private int _level;
   private UnitConfig unitConfig;
   private string _gearId;

   private bool _isUpgrading = false;
   
   public string GearId
   {
      get => _gearId;
      set
      {
         if (_isUpgrading) return;
         _gearId = value;
         SetUpgradeData();
      }
   }
   [HideInInspector] public HeroDesk.HeroDeskGetGearValidateDelegate GetGearValidateDelegate;
   [HideInInspector] public EquipGearItem FirstUpdatableGear = null;

   public Action OnUpgrade;

   private int _mainstatVal;
   private int _mainstatUpVal;
   public int levelUpgrade;
   public int valMainStatUpgrade;
   public string nameMainStatUpgrade;
   private readonly Throttle _throttle = new Throttle(1);

   private class UpgradeStatInfo
   {
      public int from = 0;
      public int to = -1;
   }

   private bool IsSuccessfulUpgrade(float rate)
   {

      const double minimum = 0;
      const double maximum = 1;
      var random = new Random();
      var rolledNumber = random.NextDouble() * (maximum - minimum) + minimum;
      return rolledNumber * 1.0f <= rate;
   }

   public void ShowFirstUpgrableGear()
   {
      if (FirstUpdatableGear == null)
      {
         ModalController.Instance?.ShowError("Error" ,"No available gear to upgrade!");
         return;
      }

      GetGearValidateDelegate = FirstUpdatableGear.GetGearValidateDelegate;
      GearId = FirstUpdatableGear.GearId;
   }

   private void UpdateUpgradeData()
   {
      var gearValidateItem = GetGearValidateDelegate?.Invoke(GearId);
      if (gearValidateItem == null || gearValidateItem.gear == null) return;
      _gear = gearValidateItem.gear;
      unitConfig = gearValidateItem.unitConfig;
      _level = gearValidateItem.level;
      var gearUpgradeInfo = gearValidateItem.gearUpgradeInfo;

      if (wrapperImg != null && gearFrameList != null && gearFrameList.Count > 0)
      {
         wrapperImg.sprite = (gearValidateItem.level >= 0 && gearValidateItem.level < gearFrameList.Count)
            ? gearFrameList[gearValidateItem.level]
            : gearFrameList[0];
      }

      GetValues(_level);
        var hasLevels = _gear.levels != null && _gear.levels.Count > 0;
        var statFrom = (!hasLevels || _level < 1) ? 0 : _gear.levels[Math.Min(_level - 1, _gear.levels.Count - 1)];
        var statTo = !hasLevels ? 0 : _gear.levels[Math.Min(Math.Max(0, _level), _gear.levels.Count - 1)];

        nameGear.text = _gear.name;
        levelValTMP.text = _level.ToString();
        mainstatNameTMP.text = $"{_gear.mainstat}".Replace("EQL", LanguageKeys.CommonEql.Text());
        mainstatValTMP.text = $"{statFrom}";
        
        var shouldShowBtn = true;
        
        if (gearUpgradeInfo is not null  && !gearValidateItem.isMaxLevel)
        {
            levelUpgrade = _level + 1;
            valMainStatUpgrade = statTo;
            nameMainStatUpgrade = _gear.mainstat;
            
            levelUpValTMP.text = $"{levelUpgrade.ToString()}";
            mainstatUpValTMP.text = GetStatHypertext(statFrom, statTo);
            
            gold.SetResourceAmount(gearValidateItem.availableGold, gearUpgradeInfo.gold);
            blueprint.SetResourceAmount(gearValidateItem.availableBlueprint, gearUpgradeInfo.blueprint);
            iron.SetResourceAmount(gearValidateItem.availableSmithinIron, gearUpgradeInfo.smithingIron);

            SetupBlueprintTooltip(_gear.name, gearValidateItem.blueprintResourceId);
            successRateTMP.text = $"{gearUpgradeInfo.successRate * 100}%";
            successRateInfo.SetActive(true);
            arrowIcon.SetActive(true);
            var newPositionGroupLevel = new Vector3(-50, groupLevel.transform.localPosition.y, 0);
            var newPositionGroupMainStat = new Vector3(-50, groupMainstat.transform.localPosition.y, 0);
            groupLevel.transform.localPosition = newPositionGroupLevel;
            groupMainstat.transform.localPosition = newPositionGroupMainStat;
        }
        else
        {
           mainstatValTMP.text = GetStatHypertext(statFrom, max: true);
            levelUpValTMP.text = mainstatUpValTMP.text = "";
            shouldShowBtn = false;
            successRateInfo.SetActive(false);
            arrowIcon.SetActive(false);
            var newPositionGroupLevel = new Vector3(40, groupLevel.transform.localPosition.y, 0);
            var newPositionGroupMainStat = new Vector3(40, groupMainstat.transform.localPosition.y, 0);
            groupLevel.transform.localPosition = newPositionGroupLevel;
            groupMainstat.transform.localPosition = newPositionGroupMainStat;
        }
        
        upgradeBtn.gameObject.SetActive(shouldShowBtn && gearValidateItem.canUpgrade);
        gold.gameObject.SetActive(gearUpgradeInfo is not null && gearUpgradeInfo.gold > 0 &&!gearValidateItem.isMaxLevel);
        blueprint.gameObject.SetActive(gearUpgradeInfo is not null && gearUpgradeInfo.blueprint > 0 &&!gearValidateItem.isMaxLevel);
        iron.gameObject.SetActive(gearUpgradeInfo is not null && gearUpgradeInfo.smithingIron > 0 && !gearValidateItem.isMaxLevel);
   }


   private void SetUpgradeData()
   {
         ToggleResultPanel(false);
        addBtn.SetActive(false);        
        StartCoroutine(Common.RenderGear(GearId, gearImg));
        gearImg.gameObject.SetActive(true);
        infoGear.SetActive(true);
        gearUpgradeStatSection.SetActive(true);
        UpdateUpgradeData();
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
   
   private void GetValues(int val = 0)
   {
      _mslValue = GetValue(val);
      _mslUpValue = GetValue(val + 1, _mslValue);
      _msValue = _mslUpValue - _mslValue;
   }
   
   private int GetValue(int gearLevel = 0, int defaultValue = 0)
   {
      if (gearLevel <= 0 || _gear?.levels == null || _gear.levels.Count == 0) return 0;
      return gearLevel <= _gear.levels.Count ? _gear.levels[gearLevel - 1] : defaultValue;
   }

   [Button()]
   private void FakeSuccessUpgrade()
   {
      SkipResult();
      
      if (_isUpgrading) return;
      _isUpgrading = true;
      
      upgradedGearIcon.sprite = gearImg.sprite;
      upgradedGearName.text = nameGear.text;
      ToggleResultPanel(true);
      
      Loader.SetActive(true);
      Loader.SetActive(false);
      ShowUpgradeResult(); 
   }

   private string GetStatHypertext(int oldStat, int? newStat = null, bool max = false)
   {
      if (max) return $"{oldStat} <color=#00ca97>(" + LanguageKeys.CommonMaxBtn.Text() +")</color>";
      var increasedValue = newStat - oldStat;
      return $"{newStat}{(increasedValue > 0 ? $" <color=#00ca97>(+{increasedValue})</color>" : "")}";
   }
   
   [Button]
   private void FakeFailedUpgrade()
   {
      SkipResult();
      
      if (_isUpgrading) return;
      _isUpgrading = true;
      
      upgradedGearIcon.sprite = gearImg.sprite;
      upgradedGearName.text = nameGear.text;
      ToggleResultPanel(true);
      
      Loader.SetActive(true);
      Loader.SetActive(false);
      ShowUpgradeResult(false);
   }
   
   public void Upgrade()
   {
      if (_isUpgrading) return;
      _isUpgrading = true;
      
      upgradedGearIcon.sprite = gearImg.sprite;
      upgradedGearName.text = nameGear.text;
      ToggleResultPanel(true);
      
     _throttle.Run(async () =>
     {
            upgradeBtn.interactable = false;
        try
        {
           var upgradedLevel = await ServerController.Instance.RpcClient.UpgradeGearLevel(Common.gameConfig.Session, unitConfig.resource.Id,
              _gear.id);
           if (this == null) return;
           Logger.NotificationInfo("Upgrade result" ,upgradedLevel.ToString());
           var success = upgradedLevel > _level;
           ShowUpgradeResult(success); 
           upgradeBtn.interactable = true;
           // Tutorial
           Common.gameConfig.Tutorial?.Do("NV6_2");
        }
        catch (Exception e)
        {
           print(e);
           SkipResult();
           ModalController.Instance?.ShowError(message: $"Something went wrong!!\n {e.Message}");
           _isUpgrading = false;
           if (upgradeBtn != null) upgradeBtn.interactable = false;
        }
         //update data to Database
        await GameStorage.ReloadResourceByCategories(new List<ResourceCategories>()
           {ResourceCategories.GearLevel,ResourceCategories.Resource, ResourceCategories.Blueprint }); 
        if (this == null) return;
        //Update UI of this gear update
        brokkContorller?.RenderItemGear(_gearId);
        if (upgradeBtn != null) upgradeBtn.interactable = true;
     }, 1);
   }
   
   private void ShowUpgradeResult(bool success = true)
   {
      OnUpgrade?.Invoke();

      var gearValidateItem = GetGearValidateDelegate?.Invoke(GearId);
      if (gearValidateItem == null)
      {
         _isUpgrading = false;
         return;
      }
      
      SoundManager.Instance?.PlaySfx(SfxClips.ClickMain);
      StartCoroutine(SpawnFx(success ? SuccessFx : FailedFx, () =>
      {
         if (skipBtn != null) skipBtn.gameObject.SetActive(true);
         _isUpgrading = false;
      }));
      successInfoGO.SetActive(success);
      failedInfoGO.SetActive(!success);
      
      levelAfterUpgrade.text = levelUpgrade.ToString();

      var upgradedLevelResult = gearValidateItem.level;
      print("upgradedLevelResult before " + upgradedLevelResult);

      if (gearFrameList != null && gearFrameList.Count > 0)
      {
         if (success)
         {
            upgradedLevelResult += 1;
         }
         upgradedLevelResult = Mathf.Clamp(upgradedLevelResult, 0, gearFrameList.Count - 1);
         upgradedGearBackground.sprite = gearFrameList[upgradedLevelResult];
      }
      
      mainStatAfterUpgrade.text = nameMainStatUpgrade;
      valueMainStatAfterUpgrade.text = valMainStatUpgrade.ToString();
      upgradeResultPanel.SetActive(true);
   }

   private void ToggleResultPanel(bool shown)
   {
      upgradeResultPanel.SetActive(false);
      skipBtn.gameObject.SetActive(false);
      levelUpInfoGear.SetActive(shown);
   }

   public void SkipResult()
   {
      UpdateUpgradeData();
      ToggleResultPanel(false);
   }
   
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

   private IEnumerator SpawnFx(GameObject fx, Action onSpawned = null)
   {
      var fxGO = Instantiate(fx, this.transform);
      Common.setSortingLayerOffset(fxGO, "Modals", ModalController.Instance?.OpeningModalConfigs.Count ?? 1);
      fxGO.transform.localPosition = new Vector3(
         fxGO.transform.localPosition.x,
         fxGO.transform.localPosition.y,
         0);
      fxGO.SetActive(true);
      yield return new WaitForSeconds(1f);
      onSpawned?.Invoke();
      Destroy(fxGO);
   }
}