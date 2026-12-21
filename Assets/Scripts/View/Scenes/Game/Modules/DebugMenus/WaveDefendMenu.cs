using System;
using System.Collections.Generic;
using System.Linq;
using Game.Constants;
using Game.WaveDefense.Entities;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.UIElements;
using Button = UnityEngine.UI.Button;

namespace Game
{
    public class WaveDefendMenu : MonoBehaviour
    {
        [HideInInspector] public Game01 gameController;
        public TMP_InputField waveInputField;
        public TMP_Dropdown buffSelector;
        public TMP_Dropdown debuffSelector;
        public TMP_InputField unitIdsInputField;
        public TMP_Dropdown unitSelector;

        private readonly List<UnitConfig> _selectedUnits = new List<UnitConfig>();

        private void Start()
        {
            unitSelector.options = Common.gameConfig.Units.FindAll(x => x.unitInfo.id.StartsWith("U-")).Select(x =>
                new TMP_Dropdown.OptionData()
                {
                    text = $"[{x.unitInfo.id}] {x.unitInfo.LocaleDisplayData.name}"
                }).ToList();
        }

        public void RefreshData()
        {
            unitIdsInputField.text = string.Join(",",
                Common.LoadSceneData?.initGameData.waveDefenseData?.myUnits.Select(u => u.unitInfo.id) ??
                new List<string>());

            waveInputField.text = gameController.CurrentWave.ToString();
            buffSelector.options = new List<TMP_Dropdown.OptionData>()
                { new TMP_Dropdown.OptionData(WaveDefenseBuff.None) };
            debuffSelector.options = new List<TMP_Dropdown.OptionData>()
                { new TMP_Dropdown.OptionData(WaveDefenseDebuff.None) };

            for (var i = 1; i < 8; i++)
                buffSelector.options.Add(new TMP_Dropdown.OptionData()
                {
                    text = $"G-0{i + 1}"
                });
            for (var i = 0; i < 4; i++)
                debuffSelector.options.Add(new TMP_Dropdown.OptionData()
                {
                    text = $"B-0{i + 1}"
                });
            var buffIndex = buffSelector.options.FindIndex(x => gameController.ExternalBuffs.Contains(x.text));
            buffSelector.value = buffIndex > -1 ? buffIndex : 0;
            var debuffIndex = debuffSelector.options.FindIndex(x => gameController.ExternalDebuffs.Contains(x.text));
            debuffSelector.value = debuffIndex > -1 ? debuffIndex : 0;

        }

        public void ValidateWaveCount()
        {
            var newWaveCount = int.Parse(waveInputField.text);
            if (newWaveCount < 1) waveInputField.text = "1";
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

        public void Save()
        {
            if (_selectedUnits.Count < 1)
            {
                _selectedUnits.Clear();
                _selectedUnits.AddRange(Common.LoadSceneData?.initGameData.waveDefenseData.myUnits);
            }

            if (!string.IsNullOrEmpty(unitIdsInputField.text) && _selectedUnits.Count < 3)
            {
                ModalController.Instance.ShowAlert("Error", "Invalid unit id!");
                return;
            }

            var hasChanges = !gameController.HasExternalBuff(buffSelector.options[buffSelector.value].text) ||
                             !gameController.HasExternalDebuff(debuffSelector.options[debuffSelector.value]
                                 .text) ||
                             !_selectedUnits.TrueForAll(x => Common.LoadSceneData?.initGameData
                                 .waveDefenseData.myUnits
                                 .Any(u => u.unitInfo.id == x.unitInfo.id) ?? false);

            if (hasChanges)
            {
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
                                gameMode = GameMode.WaveDefense,
                                waveDefenseData = new RSInitWaveDefenseData()
                                {
                                    buffs = new List<string>() { buffSelector.options[buffSelector.value].text },
                                    debuffs = new List<string>() { debuffSelector.options[debuffSelector.value].text },
                                    myUnits = _selectedUnits.Any()
                                        ? _selectedUnits
                                        : Common.LoadSceneData?.initGameData.waveDefenseData.myUnits
                                          ?? Game01.GetWaveDefenseDemoUnits()
                                }
                            }
                        }, shouldCleanUpAddressable:true, forceClearPersistentAddressable:true);
                    });
                return;
            }

            var prevWaveCount = gameController.CurrentWave;
            try
            {
                gameController.SetWave(int.Parse(waveInputField.text) - 1);
            }
            catch (Exception)
            {
                gameController.SetWave(prevWaveCount);
            }
        }

        public void Close()
        {
            ModalController.Instance.CloseModal();
        }
    }
}