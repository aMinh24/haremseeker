using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace Game.Modals.BrokkrForge
{
    
    public class UnitEquipItem : MonoBehaviour
    {
        [Header("Gear list")]
        public RectTransform listRTF;
        public EquipGearItem gearItemTemplate;
        private readonly Dictionary<string, GearUpgradeValidationResult> _gearValidateItems = new Dictionary<string, GearUpgradeValidationResult>();
        public List<EquipGearItem> gears = new List<EquipGearItem>();
        // public List<EquipGearItem> _gears = new List<EquipGearItem>();
        public EquipGearItem FirstGear = null; 
        [Header("UI")]
        public Image avatar;
        public UnitInfoPopupToggler InfoPopupToggler;

        private UnitConfig _unitConfig;
        [HideInInspector] public EquipGearItem FirstUpgradableGear = null;

        public UnitConfig UnitConfig
        {
            get => _unitConfig;
            set
            {
                var hasDataBefore = _unitConfig != null;
                _unitConfig = value;
                RenderInfo();
                ReloadRender(!hasDataBefore);
            }
        }

        private string _unitId;
        public string unitId
        {
            get => _unitId;
            set
            {
                _unitId = value;
            
            }
        }
        public Action OnUpgrade = null;
        public Action OnAfterUpgrade = null;
        public Action<EquipGearItem> OnGearSelected = null;
        public Action<EquipGearItem> OnGearHoveringIn = null;
        public Action<EquipGearItem> OnGearHoveringOut = null;
       
        public void ReloadRender(bool force = true)
        {
            if (force)
            {
                foreach (Transform item in listRTF.transform)
                {
                    if (!item.gameObject.activeSelf) continue;
                    Destroy(item.gameObject);
                }
            }
            RenderGears();
        }

        private void RenderInfo()
        {
            if (_unitConfig?.unitInfo == null) return;
            StartCoroutine(Common.RenderUnitAvatar(_unitConfig.unitInfo.id, avatar));
            if (InfoPopupToggler != null) InfoPopupToggler.SetUnitInfo(_unitConfig.unitInfo);
        }

        public void UpdateValidateGearUpgrade(EquipGearItem item)
        {
            string idGear = item.GearId;
            _gearValidateItems.Remove(idGear);
            _gearValidateItems[idGear] = GameStorage.ValidateGearUpgrade(_unitConfig, idGear);
        }
        
        public void RenderGears()
        {
            FirstUpgradableGear = null;
            _gearValidateItems.Clear();
            if (_unitConfig?.unitInfo?.gears == null) return;
            foreach (var gearId in _unitConfig.unitInfo.gears)
            {
                var validated = GameStorage.ValidateGearUpgrade(_unitConfig, gearId);
                if (validated == null) continue;
                _gearValidateItems[gearId] = validated;
                
                var gear = gears.FirstOrDefault(g => g.GearId == gearId);
                if (gear != null)
                {
                    gear.Validate();
                }
                else
                {
                    gear = Instantiate(gearItemTemplate, listRTF.transform);
                    gear.gameObject.SetActive(true);
                    gear.GetGearValidateDelegate = GetGearValidateDelegate;
                    gear.GearId = gearId;
                    gear.OnSelect += UpdateValidateGearUpgrade;
                    gear.OnSelect += OnGearSelected;
                   
                    gear.OnMouseEnter = OnGearHoveringIn;
                    gear.OnMouseExit = OnGearHoveringOut;
                    gears.Add(gear);
                    
                }
                if (FirstGear == null && gears.Count > 0)
                {
                    FirstGear = gears[0];
                }
                if (FirstUpgradableGear == null && validated.canUpgrade && !string.IsNullOrEmpty(validated.gear?.id))
                {
                    FirstUpgradableGear = gear;
                    
                }
            }
           
        }
        
        private GearUpgradeValidationResult GetGearValidateDelegate(string gearId)
        {
            return gearId != null && _gearValidateItems.TryGetValue(gearId, out var res) ? res : null;
        }
        
        

    }
}