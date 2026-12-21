using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.UIElements;
using Button = UnityEngine.UI.Button;

namespace Game
{
    public class CampaignMenu : MonoBehaviour
    {
        [HideInInspector] public Game01 gameController;
        public TMP_InputField powerMultiplier;
        public TMP_InputField unitIdsInputField;
        public TMP_InputField enemyIdsInputField;


        private readonly List<UnitConfig> _selectedUnits = new List<UnitConfig>();
        private readonly List<UnitConfig> _selectedEnemies = new List<UnitConfig>();

        public TMP_Dropdown unitSelector;
        public TMP_Dropdown enemySelector;

        private void Start()
        {
            unitSelector.options = Common.gameConfig.Units.FindAll(x => x.unitInfo.id.StartsWith("U-")).Select(x =>
                new TMP_Dropdown.OptionData()
                {
                    text = $"[{x.unitInfo.id}] {x.unitInfo.LocaleDisplayData.name}"
                }).ToList();
            enemySelector.options = Common.gameConfig.Units.FindAll(x => x.unitInfo.id.StartsWith("M-")).Select(x =>
                new TMP_Dropdown.OptionData()
                {
                    text = $"[{x.unitInfo.id}] {x.unitInfo.LocaleDisplayData.name}"
                }).ToList();
        }

        public void RefreshData()
        {
            unitIdsInputField.text = string.Join(",",
                Common.LoadSceneData?.initGameData.campaignStageData.myUnits.Select(u => u.unitInfo.id));
            enemyIdsInputField.text = string.Join(",",
                Common.LoadSceneData?.initGameData.campaignStageData.enemyUnits.Select(u => u.unitInfo.id));
            powerMultiplier.text = Common.LoadSceneData?.initGameData.campaignStageData.increasedPower.ToString() ?? "";
        }

        public void ValidateUnitIds()
        {
            var unitIds = unitIdsInputField.text.Split(",").Select(id => id.Trim());
            foreach (var id in unitIds)
            {
                var config = Common.gameConfig.Units.FirstOrDefault(x => x.unitInfo.id == id);
                if (config == null)
                {
                    _selectedUnits.Clear();
                    return;
                }

                _selectedUnits.Add(config);
            }
        }

        public void ValidateEnemyIds()
        {
            var unitIds = enemyIdsInputField.text.Split(",").Select(id => id.Trim());
            foreach (var id in unitIds)
            {
                var config = Common.gameConfig.Units.FirstOrDefault(x => x.unitInfo.id == id);
                if (config == null)
                {
                    _selectedEnemies.Clear();
                    return;
                }

                _selectedEnemies.Add(config);
            }
        }

        public void Save()
        {
            if (_selectedUnits.Count < 1)
            {
                _selectedUnits.Clear();
                _selectedUnits.AddRange(Common.LoadSceneData?.initGameData.campaignStageData.myUnits);
            }

            if (_selectedEnemies.Count < 1)
            {
                _selectedEnemies.Clear();
                _selectedEnemies.AddRange(Common.LoadSceneData?.initGameData.campaignStageData.enemyUnits);
            }


            if (!string.IsNullOrEmpty(unitIdsInputField.text) && _selectedUnits.Count < 3)
            {
                ModalController.Instance.ShowAlert("Error", "Invalid unit id!");
                return;
            }

            if (!string.IsNullOrEmpty(enemyIdsInputField.text) && _selectedEnemies.Count < 3)
            {
                ModalController.Instance.ShowAlert("Error", "Invalid enemy id!");
                return;
            }

            var increasedPower = float.Parse(powerMultiplier.text);

            var hasChanges =
                increasedPower != Common.LoadSceneData?.initGameData.campaignStageData.increasedPower ||
                !_selectedEnemies.TrueForAll(x => Common.LoadSceneData?.initGameData.campaignStageData.enemyUnits
                    .Any(u => u.unitInfo.id == x.unitInfo.id) ?? false) ||
                !_selectedUnits.TrueForAll(x => Common.LoadSceneData?.initGameData.campaignStageData.enemyUnits
                    .Any(u => u.unitInfo.id == x.unitInfo.id) ?? false);

            if (!hasChanges) return;

            ModalController.Instance.ShowConfirm(
                LanguageKeys.RoguelikeDialogLeaveWarningTitle.Text(),
                LanguageKeys.CampaignResetMatch.Text(),
                onOk: () =>
                {
                    Common.LoadScene(GameScenes.Game01, new RSLoadSceneData()
                    {
                        initGameData = new RSInitGameData()
                        {
                            map = Common.LoadSceneData?.initGameData.map ?? InGameMap.Earth1,
                            gameMode = GameMode.Campaign,
                            campaignStageData = new RSInitCampaignData()
                            {
                                enemyUnits = _selectedEnemies,
                                increasedPower = increasedPower,
                                type = Common.LoadSceneData?.initGameData.campaignStageData.type ??
                                       RSInitCampaignModeType.Easy,
                                cards = Common.LoadSceneData?.initGameData.campaignStageData.cards,
                                myUnits = _selectedUnits,
                            }
                        }
                    }, shouldCleanUpAddressable:true, forceClearPersistentAddressable:true);
                });
            return;
        }

        public void Close()
        {
            ModalController.Instance.CloseModal();
        }
    }
}