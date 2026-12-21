using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Modals.BrokkrForge
{
    public class GearInfoPopup : MonoBehaviour
    {
        public HeroDesk.HeroDeskGetGearValidateDelegate GetGearValidateDelegate;

        [Header("Icon")]
        public Image icon;
        public Image wrapperBg;
        public Sprite itemDefaultBg;
        public Sprite itemUpgradeBg;
        public List<Sprite> gearFrameList = new List<Sprite>() { };
            
        [Header("Detail")]
        public TextMeshProUGUI name;
        public TextMeshProUGUI type;
        public TextMeshProUGUI mainStat;
        public TextMeshProUGUI valueMainStat;
        public TextMeshProUGUI valueLevel;
        public TextMeshProUGUI describeIncreasedPercentage;
        public TextMeshProUGUI describeIncreasedNumber;
        
        private RectTransform _popUpInfoGearRTF;
        private UnitGear _gear;
        private int _mslValue = 0;
        private int _msValue = 0;
        private int _mslUpValue = 0;

        private Vector3 POPUP_TF_OFFSET = new Vector3(0.5f, 0.9f, 5);

        private void Awake()
        {
            _popUpInfoGearRTF = this.GetComponent<RectTransform>();
            Hide();
        }

        public void Hide()
        {
            print("HIDE");
          //  _popUpInfoGearRTF.position = new Vector3(_popUpInfoGearRTF.position.x, _popUpInfoGearRTF.position.y, 0);
        }

        public void ShowInfo(
            string gearId,
            RectTransform selectedItemRTF)
        {
            var gearValidateItem = GetGearValidateDelegate.Invoke(gearId);
            
            StartCoroutine(Common.RenderGear(gearId, icon, (sprite) =>
            {
                _popUpInfoGearRTF.position = selectedItemRTF.position + POPUP_TF_OFFSET;
            }));
            _gear = gearValidateItem.gear;
            var unitConfig = gearValidateItem.unitConfig;
            var canUpgrade = !gearValidateItem.isMaxLevel;
            var isUpgradable = gearValidateItem.canUpgrade;
            var gearLevel = gearValidateItem.level;
            var gearUpgradeInfo = gearValidateItem.gearUpgradeInfo;
            var statFrom = gearLevel == 0 ? 0 : _gear.levels[gearLevel - 1];
            var statTo = canUpgrade ? _gear.levels[gearLevel] : 0;
            
            wrapperBg.sprite = (gearValidateItem.level >= 0 && gearValidateItem.level <= gearFrameList.Count)
                ? gearFrameList[gearValidateItem.level]
                : gearFrameList[0];
            
            name.text = _gear.name;
            type.text = _gear.slot;
            GetValues(gearLevel);
            valueLevel.text = gearLevel.ToString();
            mainStat.text = _gear.mainstat;
            valueMainStat.text = statFrom.ToString();

            var baseStat = _gear.mainstat switch
            {
                "ATK" => unitConfig.unitInfo.atk,
                "SPD" => unitConfig.unitInfo.spd,
                "EQL" => unitConfig.unitInfo.eql,
                _ => unitConfig.unitInfo.hp
            };

            var percentage = (((baseStat + statFrom -baseStat) / (float)baseStat) * 100);
            var valueUpgradeGear = (int)Math.Floor(percentage);
            var numberGear = baseStat + statFrom -  baseStat;

            describeIncreasedPercentage.text = "\u2022     " + LanguageKeys.BrokkrForgeGearPopupIncreaseDesc.Text().Replace("[STAT]", _gear.mainstat)
                    .Replace("[VALUE]", valueUpgradeGear + "%");
            
            describeIncreasedNumber.text = "\u2022     " + LanguageKeys.BrokkrForgeGearPopupIncreaseDesc.Text().Replace("[STAT]", _gear.mainstat)
                .Replace("[VALUE]", numberGear.ToString());
        }
        
        private int GetValue(int gearLevel = 0, int defaultValue = 0)
        {
            if (gearLevel == 0) return 0;
            return gearLevel < _gear.levels.Count ? _gear.levels[gearLevel-1] : defaultValue;
        }
        
        private void GetValues(int val = 0)
        {
            _mslValue = GetValue(val);
            _mslUpValue = GetValue(val + 1, _mslValue);
            _msValue = _mslUpValue - _mslValue;
        }
    }
}