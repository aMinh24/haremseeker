using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using Game;
using Game.Rougelike.UI;
using Game.WaveDefense;
using Game.WaveDefense.Entities;
// using LeTai.Asset.TranslucentImage;
using NaughtyAttributes;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Mobile.UI
{
    public class Mobile_WaveDefenseInitScene : MonoBehaviour
    {
        
        [SerializeField] private UnitSelector _unitSelector;
        [SerializeField] private Button _btnEnter;
        [SerializeField] private GameObject Loader;
        [SerializeField] private GameObject _blackSceneGO;
        [SerializeField] private Canvas _guiCanvas;

        [Header("Spine list")] [SerializeField]
        private List<Button> _frameBtnList;
        [SerializeField]
        private RectTransform _spineListWithFrame;
        [SerializeField] private ArenaSpineList _spineList;
        
        
        [Header("Buffs/Debuffs")]
        [SerializeField] private TextMeshProUGUI _buffText;
        [SerializeField] private TextMeshProUGUI _debuffText;
        [SerializeField] private CountdownTimer _conditionTimer;
        [SerializeField] private ContentFitterRefresh _conditionRefresher;
        [SerializeField] private ContentFitterRefresh _conditionTimerRefresher;

        [Header("Other")] [SerializeField] private GameObject _leaderboardModalTemplate;
        [Header("Read only!!!")]
        [SerializeField, ReadOnly] private bool _isStarting = false;
        private readonly Throttle _throttle = new Throttle(1);
        public bool HasEnoughUnitSelected => _selectedUnitConfigs.Count >= GameConfig.MAX_UNIT_SELECTION;
        private readonly List<UnitConfig> _selectedUnitConfigs = new List<UnitConfig>();

        public WaveDefenseReward waveDefenseReward;
        
        private void OnEnable()
        {
            
            OpenTutorialModal();
            RenderConditions();
        }
        private void Start()
        {
            _unitSelector.Render(_selectedUnitConfigs);
            _spineList.Render(_selectedUnitConfigs);

            _unitSelector.OnSelectedUnitChanged = HandleOnUnitChanged;
            _unitSelector.CanSelect = !HasEnoughUnitSelected;
            _spineList.OnUnitRemoved = HandleOnUnitSpineDeselected;
            waveDefenseReward.SetBattlePassTabStatus();
        }
        
        private async void RenderConditions()
        {
            var conditions = await Common.gameConfig.WaveDefense.GetBuffDebuff();
            if (conditions == null)
            {
                ModalController.Instance.ShowAlert("Error", "Something went wrong. Try again!",
                    okText: "Return", onOk: () =>
                    {
                        Common.LoadScene(GameScenes.BaseScene);
                    });
                return;
            }
            
            var currentDataLang= Common.BuffDebuffWaveDefense.GetCurrentLang();

            _buffText.text = currentDataLang[conditions[0].id];
            _debuffText.text = currentDataLang[conditions[1].id];
            // Counting to the end of today
            _conditionTimer.Countdown(DateTime.Today.AddDays(1).AddTicks(+1));
            _conditionRefresher.RefreshContentFitters();
        }
        
        private void OpenTutorialModal()
        {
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
        
        private void HandleOnUnitSpineDeselected(UnitConfig unitConfig)
        {
            _selectedUnitConfigs.Remove(unitConfig);
            _unitSelector.SelectUnits(_selectedUnitConfigs);
            _unitSelector.CanSelect = !HasEnoughUnitSelected;
            UpdateUnitSpineList();
        }

        private void OnGameModeTutorialClick()
        {
            Common.gameConfig.GameStorage.tutorialWaveDefenseCompleted = true;
            GameStorage.Save();

            ModalController.Instance.CloseModal();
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
                case false:
                    Logger.Info("HandleOnUnitChanged", $"Removing {unitConfig.unitInfo.LocaleDisplayData.name}");
                    var index = _selectedUnitConfigs.FindIndex(u => u.unitInfo.id == unitConfig.unitInfo.id);
                    if (index > -1)
                    {
                        _selectedUnitConfigs.RemoveAt(index);
                    }
                    
                    hasChanged = true;
                    break;
                // default:
                //     Logger.InvalidInfo("HandleOnUnitChanged", "Cannot add more card!");
                //     break;
            }

            _unitSelector.CanSelect = !HasEnoughUnitSelected;
            if (!hasChanged) return;
            Logger.Info("Unit selection changed! Re-rendering");
            _unitSelector.SelectUnits(_selectedUnitConfigs);
            if(HasEnoughUnitSelected){
            //_unitSelector.DisableSelect();
            _unitSelector.CloseMenu();
            }
            UpdateUnitSpineList();
        }
        
        private void UpdateUnitSpineList()
        {
            // update unit spines
            _spineList.Render(_selectedUnitConfigs);
            // toggle unused unit frame btn
            for (var i = 0; i < _selectedUnitConfigs.Count; i++)
            {
                var frameBtn = _frameBtnList.ElementAtOrDefault(i);
                if (frameBtn == null) continue;
                frameBtn.targetGraphic.gameObject.SetActive(false);
            }
            for (var i = _selectedUnitConfigs.Count; i < GameConfig.MAX_UNIT_SELECTION; i++)
            {
                var frameBtn = _frameBtnList.ElementAtOrDefault(i);
                if (frameBtn == null) continue;
                frameBtn.targetGraphic.gameObject.SetActive(true);
            }
        }
        
        private void Update()
        {
            if (_btnEnter != null ) _btnEnter.interactable = HasEnoughUnitSelected;
        }
        
        public void OpenLeaderboard()
        {
            ModalController.Instance?.ShowAlert("Warning", "Coming soon!");
        }

        public void Exit()
        {
           // Common.LoadScene(GameScenes.BaseScene);
           ModalController.Instance.CloseModal();
        }
        
        public void StartBattle()
        {
            Logger.ConditionalInfo("StartBattle -> HasEnoughUnitSelected", isTrue: HasEnoughUnitSelected);
            Logger.ConditionalInfo("StartBattle -> _isStarting", isTrue: _isStarting);
            if (!HasEnoughUnitSelected || _isStarting) return;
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
          //  var blackScene = Instantiate(_blackSceneGO, _guiCanvas.transform);
            // var img = blackScene.transform.GetComponent<TranslucentImage>();
            // var blackSceneCanvas = blackScene.GetComponent<Canvas>();
            // blackSceneCanvas.sortingLayerName = "RewardSubscenes";
            // var tw = img.DOColor(Color.black, 1f);
            // yield return tw.WaitForCompletion();

            Common.gameConfig.PlayingMode = GameMode.WaveDefense;
            var task1 = Common.gameConfig.WaveDefense.GetBuffDebuff();
            yield return new WaitUntil(() => task1.IsCompleted);
            var conditions = task1.Result;

            Common.LoadScene(GameScenes.Game01, new RSLoadSceneData()
            {
                initGameData = new RSInitGameData()
                {
                    gameMode = GameMode.WaveDefense,
                    waveDefenseData = new RSInitWaveDefenseData()
                    {
                        myUnits = _selectedUnitConfigs,
                        buffs = new List<string>() { conditions[0].id },
                        debuffs = new List<string>() { conditions[1].id },
                    }
                }
            }, true, forceClearPersistentAddressable: true);
        }
        
        public void ShowReward()
        {
            //turn off logic 
          //  if (waveDefenseReward.isActiveAndEnabled) { return; }
            waveDefenseReward.Open();
        }

    }

  
}