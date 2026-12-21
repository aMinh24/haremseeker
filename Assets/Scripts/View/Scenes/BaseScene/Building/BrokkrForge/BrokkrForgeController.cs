using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;
using NaughtyAttributes;
namespace Game.Modals.BrokkrForge
{
    public class BrokkrForgeController : MonoBehaviour
    {
        
        [Header("Gear list")]
        public EquipGearItem unitEquipItemCircleLight;

        public UnitEquipItem unitEquipItemTemplate;
        public RectTransform gearListRTF;
        public List<UnitEquipItem> _unitEquipItems = new List<UnitEquipItem>();
        
        [Header("Upgrade")]
        public UpgradeInfoGear upgradeInfoGear;

        [Header("Gear info popup")]
        public GearInfoPopup InfoPopup;

        private Coroutine _reloader;
        private EquipGearItem _firstUpgradableGear = null;

        [Header("ID GEAR")] public string gearId;
        public string unitId; 
        private UnitConfig _unitConfig;
        [Header("ScrollView")] public RectTransform contentTransform;
        public Scrollbar verticalScrollbar;
        [SerializeField] private Slider _slider;
        public GameObject scrollview;
        public ScrollRect scrollRect;
        public const float scrollSpeed = 0.5f;
 
        public void Exit() {

            ModalController.Instance.CloseModal();
          //  Common.LoadScene(GameScenes.BaseScene);
        }

        private void Awake()
        {
            var infoPopupCanvas = InfoPopup.AddComponent<Canvas>();
            infoPopupCanvas.overrideSorting = true;
            infoPopupCanvas.sortingLayerName = "Modals";
            infoPopupCanvas.sortingOrder = 5;
        }

        private void Start()
        { 
            RenderUnits();
           SetDataInitUpgradeGear();
           GameStorage.AddRefreshEvent(HandleOnStorageRefreshed); //Event update render all UI when upgrade
            SetCircleLightForGear();

        }
    
 
        public void ScrollToItemIndex(int itemIndex)
        {

            if (itemIndex == 0  || itemIndex < 5)
            {
                StartCoroutine(ScrollCoroutine(1));
            }
            else
            if (itemIndex > _unitEquipItems.Count - 6 )
            {
                StartCoroutine(ScrollCoroutine(0));
            }
            else
            // if (itemIndex >= 0 && itemIndex < _unitEquipItems.Count)
            {
                RectTransform contentTransform = scrollRect.content;
            
                // Lấy kích thước của Viewport và Content
                RectTransform viewport = scrollRect.viewport;
                float viewportHeight = viewport.rect.height;
                float contentHeight = contentTransform.rect.height;
            
                // Tính toán vị trí y của item trong Content
                RectTransform itemTransform = _unitEquipItems[itemIndex].GetComponent<RectTransform>();
                float itemYPos = itemTransform.localPosition.y; // Lấy vị trí y của item
            
                // Kiểm tra xem vị trí của item có nằm ngoài kích thước Content không
                float targetPosition = Mathf.Clamp01((itemYPos - viewportHeight * 0.5f) / (contentHeight - viewportHeight));
                print("targetPosition " + targetPosition);
                StartCoroutine(ScrollCoroutine(targetPosition));
            }
        }
        IEnumerator ScrollCoroutine(float targetPosition)
        {
            float elapsedTime = 0f;
            float startingNormalizedPosition = scrollRect.verticalNormalizedPosition;
        
            print("startingNormalizedPosition: "+ startingNormalizedPosition );
            while (elapsedTime < scrollSpeed)
            {
                float normalizedTime = elapsedTime / scrollSpeed;
                scrollRect.verticalNormalizedPosition = Mathf.Lerp(1, targetPosition, normalizedTime);
                elapsedTime += Time.deltaTime;
                yield return null;
            }

            scrollRect.verticalNormalizedPosition = targetPosition; 
        }

        private void HandleOnStorageRefreshed(List<ResourceCategories> categories)
        {
            if ( !categories.Contains(ResourceCategories.GearLevel) ) return;
            if (_reloader != null) StopCoroutine(_reloader);
            _reloader = StartCoroutine(IE_Reload());
            _unitEquipItems[0].FirstGear.showCircle = false;
            
        }

        [Button]
        public void ReloadUI()
        {
            ModalController.Instance.ShowLoading();
        }
      
        private void OnDestroy()
        {
            GameStorage.RemoveRefreshEvent(HandleOnStorageRefreshed);
        }

        private IEnumerator IE_Reload()
        {
            print("LOAD!!!");
           // RenderUnits();//render all unit & everyThing of gear -> lag
           UpdateAvailableGearItem();//Only update available resource need to upgrade
            yield return null;
        }
/// <summary>
/// When upgrade only update UI one gear
/// </summary>
/// <param name="gearId"></param>
        public void RenderItemGear(string gearId)
        {
                foreach (var unit in Common.gameConfig.AccountUnits)
                {
                    var unitGearUpgrade = _unitEquipItems.FirstOrDefault(i => i.UnitConfig.unitInfo.id == unit.unitInfo.id);
                    try
                    {
                        foreach (var item in unitGearUpgrade.gears)
                        {
                            if (item.GearId == gearId)
                            {
                                Debug.Log("Render gear : "+item.GearId+"Of unit : "+unit.unitInfo.LocaleDisplayData.name);
                                unitGearUpgrade.RenderGears();
                            }
                        }
                    }
                    catch (Exception e)
                    {
                        Debug.Log("FAIL TO RENDER GEAR : "+ gearId);
                        throw;
                    }
                }
            
        }
        private void RenderUnits()
        {
            foreach (var unit in Common.gameConfig.AccountUnits)
            {
                var item = _unitEquipItems.FirstOrDefault(i => i.UnitConfig.unitInfo.id == unit.unitInfo.id);
                if (item == null)
                {
                    item = Instantiate(unitEquipItemTemplate, gearListRTF.transform);
                    item.unitId = unit.unitInfo.id;
                    item.gameObject.SetActive(true);
                    item.OnGearSelected = HandleOnGearSelected;
                  //  item.OnGearHoveringIn = item => ToggleGearHover(true, item);
                  //  item.OnGearHoveringOut = item => ToggleGearHover(false, item);
                    _unitEquipItems.Add(item);
                }
                item.UnitConfig = unit;
                // Fill first available upgradable gear item
                if (_firstUpgradableGear != null) continue;
                _firstUpgradableGear = item.FirstUpgradableGear;
                if (_firstUpgradableGear == null) continue;
                upgradeInfoGear.FirstUpdatableGear = _firstUpgradableGear;
            }

            print("Total: " + _unitEquipItems.Count);
            // _unitEquipItems[0].FirstGear.showCircle = true;
        }

        private async Task UpdateAvailableGearItem()
        {
           //update ValidateGearUpgrade(available iron,gold . . .) each item gear of unit
           foreach (var unit in _unitEquipItems)
           {
               foreach (var item in unit.gears)
               {
                   unit.UpdateValidateGearUpgrade(item);
               }
               await Task.Delay(60);
           }
          //validate status of gear (icon can upgrade...)
           foreach (var unit2 in _unitEquipItems)
           {
               foreach (var item in unit2.gears)
               {
                   item.Validate();
               }
           }
        }
        
        public void SetCircleLightForGear()
        {
            if (gearId != "")
            {
                _unitEquipItems[0].FirstGear.showCircle = false;
                
                var indextUnitEquipItem = GetUnitEquipItemIndexByID(unitId);
                
                print("indexEquipItem: " + indextUnitEquipItem);
                var distance = 240; 
               
              

                // contentTransform.offsetMax = new Vector2(0f, indextUnitEquipItem * distance  );
             
                var gear = GetEquipGearItemByID(gearId);
                unitEquipItemCircleLight = gear;
                gear.showCircle = true;

                var unitEquipItem = GetUnitEquipItemByID(unitId);
                ScrollToItemIndex(indextUnitEquipItem);

                // contentTransform.anchoredPosition = new Vector2(
                //  0 , 180
                //
                // );

                print("Unit ---  ID: "+ unitEquipItem.unitId);
                print("Local position: " + contentTransform.transform.localPosition.y);
                print("Unit ---  Index: " + GetUnitEquipItemIndexByID(unitId));
                // unitEquipItem.GetComponent<RectTransform>().transform.localPosition



            }
            else
            {
    
                _unitEquipItems[0].FirstGear.showCircle = true;

            }
        }
        
        public int GetUnitEquipItemIndexByID(string id)
        {
            for (int i = 0; i < _unitEquipItems.Count; i++)
            {
                if (_unitEquipItems[i].unitId == id)
                {
                    return i; 
                }
            }

            return -1;
        }

        public UnitEquipItem GetUnitEquipItemByID(string id)
        {
            print("unitId:  " + unitId);
            foreach (var unitEquipItem in _unitEquipItems)
            {
                    if (unitEquipItem.unitId == id)
                    {
                        return unitEquipItem;
                    }
            }

            return null; 
        }
        public EquipGearItem GetEquipGearItemByID(string id)
        {
            print("unitId:  " + unitId);
            foreach (var unitEquipItem in _unitEquipItems)
            {
                foreach (var equipItem in unitEquipItem.gears)
                {
                    if (equipItem.GearId == id && unitEquipItem.unitId == unitId)
                    {
                        return equipItem;
                    }
                }
            }

            return null; 
        }


        public void DeactivateUpgradeInfo()
        {
            upgradeInfoGear.levelUpInfoGear.gameObject.SetActive(false);
            upgradeInfoGear.outLineGroup.gameObject.SetActive(false);
        }
       
        private void HandleOnGearSelected(EquipGearItem gear)
        {
            _unitEquipItems[0].FirstGear.showCircle = false;
            if (unitEquipItemCircleLight != null)
            {
                unitEquipItemCircleLight.showCircle = false;
            }
            unitEquipItemCircleLight = gear;
            if (unitEquipItemCircleLight != null)
            {
                unitEquipItemCircleLight.showCircle = true;
            }
            
            upgradeInfoGear.GetGearValidateDelegate = gear.GetGearValidateDelegate;
            upgradeInfoGear.GearId = gear.GearId;
            DeactivateUpgradeInfo();
        }

        private void PrepareGearUpgradeInformation()
        {
            var gear = GetEquipGearItemByID(gearId);
            upgradeInfoGear.GetGearValidateDelegate = gear.GetGearValidateDelegate;
            upgradeInfoGear.GearId = gear.GearId;
            DeactivateUpgradeInfo();
        }
        
        private void SetDataInitUpgradeGear()
        {
            if (gearId != "")
            {
                PrepareGearUpgradeInformation();
            }
            else
            {
                upgradeInfoGear.GetGearValidateDelegate = _unitEquipItems[0].FirstGear.GetGearValidateDelegate;
                upgradeInfoGear.GearId = _unitEquipItems[0].FirstGear.GearId;
                DeactivateUpgradeInfo();

            }
  
        }
        
        private void ToggleGearHover(bool isHovering, EquipGearItem gear)
        {
            if (isHovering)
            {
                InfoPopup.GetGearValidateDelegate = gear.GetGearValidateDelegate;
                InfoPopup.ShowInfo(gear.GearId, (RectTransform) gear.transform);
            }
            else
            {
                InfoPopup.Hide();
            }
        }
    }
}
