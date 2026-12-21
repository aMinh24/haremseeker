using System;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using Game.Rougelike;
using Game.Rougelike.UI;
using NaughtyAttributes;
using UnityEngine;
using UnityEngine.UI;

namespace Mobile.UI.Roguelike
{
    public class Mobile_RoguelikeInitScene : MonoBehaviour
    {
        [SerializeField] private UnitSelector _unitSelector;
        [SerializeField] private Button _btnEnter;
        [SerializeField] private UnitCounterIndicator _counter;
        [SerializeField] private GameObject Loader;

        [Header("Spine list")] [SerializeField]
        private List<Button> _frameBtnList;
        [SerializeField]
        private RectTransform _spineListWithFrame;
        [SerializeField] private ArenaSpineList _spineList;
        [SerializeField, ReadOnly] 
        [Tooltip("-1 = Go to prev, 1 = Go to next")]
        private int _lastSelectingAction = 0;
    
        public bool HasEnoughUnitSelected => _selectedUnitConfigs.Count >= GameConfig.Roguelike.MAX_UNIT_SELECTION;
        private readonly List<UnitConfig> _selectedUnitConfigs = new List<UnitConfig>();
        private float _initSpineListPosX;


        private void Awake()
        {
            if (_spineListWithFrame != null) _initSpineListPosX = _spineListWithFrame.localPosition.x;
        }

        private void Start()
        {
            if (_unitSelector != null)
            {
                _unitSelector.Render(_selectedUnitConfigs);
                _unitSelector.OnSelectedUnitChanged = HandleOnUnitChanged;
                _unitSelector.CanSelect = !HasEnoughUnitSelected;
            }
            if (_spineList != null)
            {
                _spineList.Render(_selectedUnitConfigs);
                _spineList.OnUnitRemoved = HandleOnUnitSpineDeselected;
            }
            
            OpenTutorialModal();
        }
        
        private void OpenTutorialModal()
        {
            if (Common.gameConfig?.GameStorage != null && !Common.gameConfig.GameStorage.tutorialRougeLikeCompleted)
            {
                ModalController.Instance?.OpenGameModeTutorial(
                    "Expedition Mode",
                    "Expedition represents Rune Seeker's daily PvE game mode. In this mode, players select a squad of 3 Units equipped with Runes from their collection to start. The system then immerses the player in a completely randomly generated map, ensuring a unique experience with each turn in Roguelike Mode. The objective is to conquer challenges and matches on the map, striving to travel as far as possible. On your journey, you will also receive rewards such as new Runes, as well as upgrades exclusive to this gameplay mode such as Relics and Potions. These will all enhance your team significantly to help you progress. The farther you advance and the more you accomplish, the more significant the rewards received at the end.",
                    3,
                    OnGameModeTutorialClick
                );
            }
        }
    
        private void OnGameModeTutorialClick()
        {
            Common.gameConfig.GameStorage.tutorialRougeLikeCompleted = true;
            GameStorage.Save();
        
            ModalController.Instance.CloseModal();
        }

        private void PrePickUnits()
        {
            if (RougelikeController.HasEnoughUnitSelected)
            {
                _selectedUnitConfigs.Clear();
                _selectedUnitConfigs.AddRange(
                    GameStorage.GetGameUnits(Common.gameConfig.Rougelike.PlayerData.unitSpecs
                            .Select(u => u.userResourceId)
                            .ToList()));
                
            }
        }

        private void HandleOnUnitSpineDeselected(UnitConfig unitConfig)
        {
            _selectedUnitConfigs.Remove(unitConfig);
            _lastSelectingAction = -1;
            
            _unitSelector.SelectUnits(_selectedUnitConfigs);
            _unitSelector.CanSelect = !HasEnoughUnitSelected;    
            UpdateUnitSpineList();
            UpdateUnitCounter();
        }

        private void HandleOnUnitChanged(UnitConfig unitConfig, bool isSelected)
        {
            var hasChanged = false;
            switch (isSelected)
            {
                case true when !HasEnoughUnitSelected:
                    Logger.Info("HandleOnUnitChanged", $"Adding {unitConfig.unitInfo.LocaleDisplayData.name}");
                    _selectedUnitConfigs.Add(unitConfig);
                    _lastSelectingAction = +1;
                    
                    hasChanged = true;
                    break;
                case false when _selectedUnitConfigs.Count <= GameConfig.Roguelike.MAX_UNIT_SELECTION:
                    Logger.Info("HandleOnUnitChanged", $"Removing {unitConfig.unitInfo.LocaleDisplayData.name}");
                    var index = _selectedUnitConfigs.FindIndex(u => u.unitInfo.id == unitConfig.unitInfo.id);
                    if (index > -1)
                    {
                        _selectedUnitConfigs.RemoveAt(index);
                        _lastSelectingAction = -1;
                    }
                    
                    hasChanged = true;
                    break;
                default:
                    Logger.InvalidInfo("HandleOnUnitChanged", "Cannot add more card!");
                    break;
            }

            _unitSelector.CanSelect = !HasEnoughUnitSelected;
            if (!hasChanged) return;
            if(HasEnoughUnitSelected){
            //_unitSelector.DisableSelect();
            _unitSelector.CloseMenu();
            }
            Logger.Info("Unit selection changed! Re-rendering");
            _unitSelector.SelectUnits(_selectedUnitConfigs);
            UpdateUnitSpineList();
            UpdateUnitCounter();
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
            for (var i = _selectedUnitConfigs.Count; i < GameConfig.Roguelike.MAX_UNIT_SELECTION; i++)
            {
                var frameBtn = _frameBtnList.ElementAtOrDefault(i);
                if (frameBtn == null) continue;
                frameBtn.targetGraphic.gameObject.SetActive(true);
            }
            
            var maxDisplayCard = 3;
            var moveableCardCount = GameConfig.Roguelike.MAX_UNIT_SELECTION - maxDisplayCard;
            var canMove = _lastSelectingAction > 0
                ? _selectedUnitConfigs.Count >= maxDisplayCard &&
                  _selectedUnitConfigs.Count < moveableCardCount + maxDisplayCard
                : _selectedUnitConfigs.Count <= maxDisplayCard &&
                  _selectedUnitConfigs.Count > 1;
            var cardDistance = _selectedUnitConfigs.Count - maxDisplayCard + 1;
            var paddingX = -360;

            if (canMove)
            {
                _spineListWithFrame.DOAnchorPosX(_initSpineListPosX - 1 *
                    cardDistance *
                    ((_spineListWithFrame.sizeDelta.x - paddingX * 2) / GameConfig.Roguelike.MAX_UNIT_SELECTION), 0.5f,
                    true);
            }
        }

        private void UpdateUnitCounter()
        {
            _counter.Render(_selectedUnitConfigs.Count - 1);
        }
        
        private void Update()
        {
            if (_btnEnter != null ) _btnEnter.interactable = HasEnoughUnitSelected;
        }

        public void StartRun()
        {
            ModalController.Instance?.ShowConfirm(LanguageKeys.RoguelikeDialogLeaveWarningTitle.Text(), LanguageKeys.RoguelikeDialogLeaveWarningMsg.Text(),
                onOk: async () =>
                {
                    if (Loader != null) Loader.SetActive(true);
                    if (Common.gameConfig?.Rougelike == null || !await Common.gameConfig.Rougelike.InitRun(_selectedUnitConfigs))
                    {
                        ModalController.Instance?.ShowAlert("Error", "Something went wrong!");
                        if (Loader != null) Loader.SetActive(false);
                        return;
                    }

                    Common.LoadScene(GameScenes.Mobile_RoguelikeMapScene);
                }, shouldCloseAfterOk: true);
        }

        public void OpenLeaderboard()
        {
            ModalController.Instance?.ShowAlert("Warning", "Coming soon!");
        }

        public void Exit()
        {
           // Common.LoadScene(GameScenes.BaseScene, null, true);
           ModalController.Instance.CloseModal();
        }
        
    }
}