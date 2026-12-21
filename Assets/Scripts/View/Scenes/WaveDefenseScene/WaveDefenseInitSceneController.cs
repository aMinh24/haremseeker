using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using DG.Tweening;
using Game.WaveDefense.Entities;
// using LeTai.Asset.TranslucentImage;
using NaughtyAttributes;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.WaveDefense.UI
{
    public class WaveDefenseInitSceneController : MonoBehaviour
    {
        [SerializeField] private UnitCardList _cardList;
        [SerializeField] private Button _btnEnter;

        [Header("Spine list")]
        [SerializeField]
        private RectTransform _spineListWithFrame;
        [SerializeField] private ArenaSpineList _spineList;

        [Header("Buffs/Debuffs")]
        [SerializeField] private TextMeshProUGUI _buffText;
        [SerializeField] private TextMeshProUGUI _debuffText;
        [SerializeField] private CountdownTimer _conditionTimer;
        [SerializeField] private ContentFitterRefresh _conditionRefresher;

        [Header("Other")]
        [SerializeField] private GameObject _blackSceneGO;
        [SerializeField] private GameObject Loader;
        [SerializeField] private Canvas _guiCanvas;
        [SerializeField, ReadOnly] private bool _isStarting = false;


        public bool HasEnoughUnitSelected => _selectedUnitConfigs.Count >= GameConfig.MAX_UNIT_SELECTION;
        public bool CanStartBattle => HasEnoughUnitSelected;
        private readonly List<UnitConfig> _selectedUnitConfigs = new List<UnitConfig>();
        private readonly Throttle _throttle = new Throttle(1);

        public WaveDefenseReward waveDefenseReward;

        public GameObject battleLobby;

        private void Start()
        {
            if (_cardList != null)
            {
                _cardList.RenderUnits(_selectedUnitConfigs);
                _cardList.OnCardChanged = HandleOnUnitChanged;
                _cardList.CanSelect = !HasEnoughUnitSelected;
            }
            if (_spineList != null)
            {
                _spineList.Render(_selectedUnitConfigs);
                _spineList.OnUnitRemoved = HandleOnUnitSpineDeselected;
            }

            OpenTutorialModal();
            RenderConditions();
        }


        private async void RenderConditions()
        {
            if (Common.gameConfig?.WaveDefense == null) return;
            var conditions = await Common.gameConfig.WaveDefense.GetBuffDebuff();
            if (conditions == null || conditions.Count < 2)
            {
                ModalController.Instance?.ShowAlert("Error", "Something went wrong. Try again!",
                    okText: "Return", onOk: () =>
                    {
                        Common.LoadScene(GameScenes.BaseScene);
                    });
                return;
            }
            if (_buffText != null) _buffText.text = conditions[0].desc;
            if (_debuffText != null) _debuffText.text = conditions[1].desc;
            // Counting to the end of today
            _conditionTimer?.Countdown(DateTime.Today.AddDays(1).AddTicks(+1));
            _conditionRefresher?.RefreshContentFitters();
        }


        private void OpenTutorialModal()
        {
            if (Common.gameConfig?.GameStorage == null || ModalController.Instance == null) return;
            if (!Common.gameConfig.GameStorage.tutorialWaveDefenseCompleted)
            {
                ModalController.Instance.OpenGameModeTutorial(
                    "Wave Defense Mode",
                    "In this PvE mode, players participate in a single battle, facing consecutive waves of enemies. The objective is to endure and overcome as many waves as possible; the more waves you conquer, the greater the Gold and Crystal rewards received Players receive one free ticket every 12 hours to enter the Wave Defense mode, with a maximum of two free tickets. Upon entry, assemble a squad of three of your Units without the ability to equip Runes. Instead, the system provides randomly generated Runes each turn.\n Every day, the system assigns one favorable and one unfavorable condition at random. These conditions are displayed on the Wave Defense mode interface, allowing players to familiarize themselves before participating.",
                    2,
                    OnGameModeTutorialClick
                );
            }
        }

        private void OnGameModeTutorialClick()
        {
            Common.gameConfig.GameStorage.tutorialWaveDefenseCompleted = true;
            GameStorage.Save();

            ModalController.Instance.CloseModal();
        }

        private void HandleOnUnitSpineDeselected(UnitConfig unitConfig)
        {
            _selectedUnitConfigs.Remove(unitConfig);

            _cardList.SelectUnits(_selectedUnitConfigs);
            _cardList.CanSelect = !HasEnoughUnitSelected;
            UpdateUnitSpineList();
        }

        private void HandleOnUnitChanged(UnitConfig unitConfig, bool isSelected)
        {
            var hasChanged = false;
            switch (isSelected)
            {
                case true when !HasEnoughUnitSelected:
                    Logger.Info("HandleOnUnitChanged", $"Adding {unitConfig.unitInfo.LocaleDisplayData.name}");
                    _selectedUnitConfigs.Add(unitConfig);

                    hasChanged = true;
                    break;
                case false when _selectedUnitConfigs.Count <= GameConfig.Roguelike.MAX_UNIT_SELECTION:
                    Logger.Info("HandleOnUnitChanged", $"Removing {unitConfig.unitInfo.LocaleDisplayData.name}");
                    var index = _selectedUnitConfigs.FindIndex(u => u.unitInfo.id == unitConfig.unitInfo.id);
                    if (index > -1)
                    {
                        _selectedUnitConfigs.RemoveAt(index);
                    }

                    hasChanged = true;
                    break;
                default:
                    Logger.InvalidInfo("HandleOnUnitChanged", "Cannot add more card!");
                    break;
            }

            _cardList.CanSelect = !HasEnoughUnitSelected;
            if (!hasChanged) return;

            Logger.Info("Unit selection changed! Re-rendering");
            UpdateUnitSpineList();
        }

        private void UpdateUnitSpineList()
        {
            // update unit spines
            _spineList.Render(_selectedUnitConfigs);
        }

        private void Update()
        {
            if (_btnEnter != null) _btnEnter.interactable = HasEnoughUnitSelected;
        }

        public void StartBattle()
        {
            if (!CanStartBattle || _isStarting) return;
            _isStarting = true;
            Loader.SetActive(true);
            _throttle.Run(async () =>
            {
                if (!WaveDefenseController.HasEnoughTicket)
                {
                    ModalController.Instance.ShowAlert(
                        title: LanguageKeys.WaveDefenseModeDialogInsufficientTicketTitle.Text(),
                        message: LanguageKeys.WaveDefenseModeDialogInsufficientTicketMsg.Text(),
                        backdropType: ModalBackdropType.DarkOverlay
                    );
                    Loader.SetActive(false);
                    _isStarting = false;

                    return;
                }

                if (!await Common.gameConfig.WaveDefense.SpendTicket())
                {
                    ModalController.Instance.ShowError();
                    Loader.SetActive(false);
                    _isStarting = false;

                    return;
                }

                Loader.SetActive(false);
                StartCoroutine(IE_StartBattle());

            });
        }

        private IEnumerator IE_StartBattle()
        {

            // var stageDataInMode = _stage.mode[Common.gameConfig.Campaign.PlayerData.currentPlayingMode];
            if (_blackSceneGO != null && _guiCanvas != null)
            {
                Instantiate(_blackSceneGO, _guiCanvas.transform);
            }

            var task1 = Common.gameConfig.WaveDefense.GetBuffDebuff();
            yield return new WaitUntil(() => task1.IsCompleted);
            var conditions = task1.Result;
            var buffs = (conditions != null && conditions.Count > 0) ? new List<string>() { conditions[0].id } : new List<string>();
            var debuffs = (conditions != null && conditions.Count > 1) ? new List<string>() { conditions[1].id } : new List<string>();

            Common.LoadScene(GameScenes.Game01, new RSLoadSceneData()
            {
                initGameData = new RSInitGameData()
                {
                    gameMode = GameMode.WaveDefense,
                    waveDefenseData = new RSInitWaveDefenseData()
                    {
                        myUnits = _selectedUnitConfigs,
                        buffs = buffs,
                        debuffs = debuffs,
                    }
                }
            }, forceClearPersistentAddressable: true);
        }


        public void Exit()
        {
            Common.LoadScene(GameScenes.BaseScene, null, true);
        }

        public void ShowReward()
        {
            
            if (waveDefenseReward.isActiveAndEnabled) { return; }
            waveDefenseReward.Open();
            battleLobby.SetActive(false);
        }

        public void ShowBattleLobby()
        {
            battleLobby.SetActive(true);
            //  Start();
            RenderConditions();
            waveDefenseReward.Close();
        }
    }
}