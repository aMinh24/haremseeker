using System;
using System.Collections;
using Game.Interfaces;
using Game.Tablet.Modals.Components;
using Game.Tablet.Scenes.GameScene;
using NaughtyAttributes;
using Unity.VisualScripting;
using UnityEngine;

public enum GamePhases
{
    BeforeInitPhase = -2,
    InitPhase = -1,
    CommandPhase = 0,
    ActionPhase,
    BossPhase,
    VictoryPhase,
    DefeatPhase,
    WaveClearedPhase
}

namespace Game.Managers
{
    public class GameHudManager : MonoBehaviour, IGameComponent
    {
        
        public enum PlayerUiType
        {
            NotReady,
            Ready,
            StartTurn,
            EndTurn,
            EndGame
        }

        
        [SerializeField] private Transform _hudCanvasTF;
        [SerializeField] private GameObject _gameReplayHudPrefab;
        [SerializeField] private GameObject _gameHidPrefab;
        [SerializeField, ReadOnly] public Game01 GameController;
        [SerializeField] private GameObject _unitDetailPrefab;
        [SerializeField] private GameObject _enemyDetailPrefab;
        [SerializeField] private CardDetail _cardDetailPrefab;
        [SerializeField] private Transform _detailWrapperTf;


        [Header("[DEBUG]")]
        [SerializeField, ReadOnly] private int _commandPhaseWaitingDuration = 30;
        [SerializeField, ReadOnly] private int _initPhaseWaitingDuration = 30;
        [SerializeField, ReadOnly] private GameObject _lastUnitDetailBox = null;
        [SerializeField, ReadOnly] private CardDetail _lastCardDetailBox = null;
        public Action<GamePhases> OnActionBtnClick = null;

        public Action OnDebugBtnClick
        {
            set => _currentHud?.SetDebugAction(value);
        }
        private IHud _currentHud;

        public bool IsShowingPopup => _lastCardDetailBox != null && _lastUnitDetailBox != null; 
        
        public bool IsOk { get; private set; }
        public GameHelper Helper { get; private set; }
        

        public void SetInteractable(bool value)
        {
            var canvasGroup = _currentHud.GetGameObject().GetComponent<CanvasGroup>();
            if (canvasGroup == null) return;
            canvasGroup.interactable = value;
        }

        public void Init(Game01 game01, GameHelper helper)
        {
            GameController = game01;
            GameObject controllerGo = null;
            switch (GameController.Mode)
            {
                case GameMode.Playback:
                {
                    controllerGo = Instantiate(_gameReplayHudPrefab, _hudCanvasTF);
                    if (Common.IsTablet)
                    {
                        var controller = controllerGo.GetComponentInChildren<Tablet_GameReplayHUD>();
                        if (controller != null)
                        {
                            var rt = controller.GetComponent<RectTransform>();
                            if (rt != null)
                            {
                                rt.offsetMin = Vector2.zero;
                                rt.offsetMax = Vector2.zero;
                            }

                            controller.game01 = GameController;
                            controller.Init();
                            _currentHud = controller;
                        }
                    }

                    if (_currentHud == null)
                    {
                        var controller = controllerGo.GetComponentInChildren<GameReplayHUD>();
                        var rt = controller.GetComponent<RectTransform>();
                        if (rt != null)
                        {
                            rt.offsetMin = Vector2.zero;
                            rt.offsetMax = Vector2.zero;
                        }

                        controller.game01 = GameController;
                        controller.Init();
                        _currentHud = controller;
                    }

                    break;
                }
                default:
                {
                    controllerGo = Instantiate(_gameHidPrefab, _hudCanvasTF);

                    if (Common.IsTablet)
                    {
                        var controller = controllerGo.GetComponentInChildren<Tablet_GameHID>();
                        if (controller != null)
                        {
                            var rt = controller.GetComponent<RectTransform>();
                            if (rt != null)
                            {
                                rt.offsetMin = Vector2.zero;
                                rt.offsetMax = Vector2.zero;
                            }

                            controller.game01 = GameController;
                            controller.Init();
                            controller.ToggleSpeedUpButton(false);
                            _currentHud = controller;
                        }
                    }

                    if (_currentHud == null)
                    {
                        var controller = controllerGo.GetComponentInChildren<GameHID>();
                        var rt = controller.GetComponent<RectTransform>();
                        if (rt != null)
                        {
                            rt.offsetMin = Vector2.zero;
                            rt.offsetMax = Vector2.zero;
                        }

                        controller.game01 = GameController;
                        controller.Init();
                        controller.ToggleSpeedUpButton(false);
                        _currentHud = controller;
                    }

                    _commandPhaseWaitingDuration = game01.Helper.GetCommandPhaseDelay(GameController.Mode);
                    _initPhaseWaitingDuration = game01.Helper.GetInitPhaseDelay(GameController.Mode);
                    break;
                }
            }

            if (controllerGo.GetComponent<CanvasGroup>() == null)
            {
                controllerGo.AddComponent<CanvasGroup>().interactable = true;
            }
            
            ToggleActionBtns(false, false);
            Logger.ValidInfo("HUD", "Loaded");
            IsOk = true;
        }
        /// <summary>
        /// shouldShowSpeedUp: prevent game mode arena
        /// forceShow: true when _unusedCards and _showingCards out of quantity
        /// </summary>
        /// <param name="forceShow"></param>
        public void ToggleSpeedUpButton(bool forceShow=false)
        {
            var shouldShowSpeedUp = GameController.Mode != GameMode.Host &&
                                    GameController.Mode != GameMode.Client &&
                                    GameController.Mode != GameMode.Playback;
            _currentHud.ToggleSpeedUpButton(forceShow && shouldShowSpeedUp);
        }
        public void RenderPlayers(Challenger player1, Challenger player2 = null)
        {
            GameController.ActionLogger.Info($"[INIT_PLAYERS] {player1.name} >< {player2?.name}");
            _currentHud.RenderPlayers(GameController.Mode, player1, player2);
        }

        public void SetCardCounter(int count)
        {
            _currentHud.SetCardCounter(count);
        }
        
        public void OpenSettings() {}
        

        public void StartTimer(int seconds, Action onTimeOut = null)
        {
            _currentHud.StartTimer(seconds, onTimeOut);
        }

        public void StopTimer(bool shouldHide = true)
        {
            _currentHud.StopTimer(shouldHide);
        }

        public void SetTurn(int turn)
        {
            _currentHud.SetTurn(turn);
        }

        public void SetPhaseAction(GamePhases phase)
        {
            Logger.Info("Setting phase", phase.ToString());
            switch (phase)
            {
                case GamePhases.BeforeInitPhase:
                {
                    SetPlayerUI(PlayerUiType.NotReady);
                    StartTimer(_initPhaseWaitingDuration, () =>  OnActionBtnClick(GamePhases.BeforeInitPhase));
                    break;
                }
                case GamePhases.InitPhase:
                {
                    ToggleActionBtns(false, false);
                    StopTimer();
                    break;
                }
                case GamePhases.CommandPhase:
                {
                    SetPlayerUI(PlayerUiType.StartTurn);
                    StartTimer(_commandPhaseWaitingDuration, () =>  OnActionBtnClick(GamePhases.CommandPhase));
                    break;
                }
                case GamePhases.ActionPhase:
                {
                    SetPlayerUI(PlayerUiType.EndTurn);
                    ToggleActionBtns(false, true);
                    StopTimer();
                    break;
                }
                default:
                {
                    SetPlayerUI(PlayerUiType.EndGame);
                    StopTimer();
                    break;
                }
            }
        }

        public IEnumerator CountCardOnMove(int from, int to)
        {
            for (var i = 1; i <= from - to ; i++)
            {
                if (i > 0) yield return GameController.Helper.Delay(0.05f * i);
                SetCardCounter(from - i);
            }
        }
  
        public void SetPlayerUI(PlayerUiType type)
        {
            _currentHud.SetPlayerUI(type, OnActionBtnClick);
        }

        public void TryTriggerActionBtn(GamePhases phase)
        {
            OnActionBtnClick?.Invoke(phase);
        }

        public void ToggleWaveDefenseCounter(bool isShown = false)
        {
            _currentHud.ToggleWaveDefenseCounter(isShown);
        }

        public void SetWave()
        {
            _currentHud.SetWave(GameController.CurrentWave);
        }

        public string GetCountdownTime()
        {
            return _currentHud.GetCountdownTime();
        }

        public UnitCircle CreateUnitCircle(bool isEnemy)
        {
            var unitCircle =  _currentHud.CreateUnitCircle(isEnemy);
            unitCircle.transform.localPosition = Vector3.zero;
            return unitCircle;
        }
        
        public void RemoveUnitCircle(UnitCircle unitCircle)
        {
            _currentHud.RemoveUnitCircle(unitCircle);
        }
        
        public void ShowUnitDetail(BattleUnit unit)
        {
            if (_lastCardDetailBox != null) return; //if open card detail -> reject open unit detail
            HideCardDetail();
            // if (IsGamePaused) return;
            // if (gameHID.isShowingOption) return;
            if (_lastUnitDetailBox != null) return;

            Logger.Info("Hi");
            // if (draggingCard != null) return;
            if (!Common.IsTablet && _lastUnitDetailBox != null && _lastUnitDetailBox.GetComponentInChildren<IDetail>()?.unit == unit) return;
            unit.CurrentCell.State = unit.isEnemy 
                ? BattleCellState.Target 
                : BattleCellState.Active;
            
            HideUnitDetail();

            if (!unit.isEnemy && !unit.IsSubUnit)
            {
                _lastUnitDetailBox = Instantiate(_unitDetailPrefab);
                _lastUnitDetailBox.GetComponentInChildren<UnitDetail>()?.Show(unit, unit.transform.position);
            }
            else
            {
                _lastUnitDetailBox = Instantiate(_enemyDetailPrefab);
                _lastUnitDetailBox.GetComponentInChildren<EnemyDetail>()?.Show(unit, unit.transform.position);
            }
               
            
            
        }

        public void HideUnitDetail()
        {
            if (_lastUnitDetailBox == null) return;
            if (!Common.IsTablet)
            {
                _lastUnitDetailBox.GetComponentInChildren<IDetail>()?.Close();
            }
            else
            {
                _lastUnitDetailBox.GetComponentInChildren<IDetail>()?.Close();
            }
            _lastUnitDetailBox = null;
        }
        
        public void ShowCardDetail(BattleCard card)
        {
            if (_lastCardDetailBox != null && _lastCardDetailBox.battleCard == card) return;
        
            HideCardDetail();
            HideUnitDetail();
            _lastCardDetailBox = Instantiate(_cardDetailPrefab, new Vector3(0.0f, 0.0f), Quaternion.identity);
            _lastCardDetailBox.battleCard = card;
        }
        
        public void HideCardDetail()
        {
            if (_lastCardDetailBox == null) return;

            _lastCardDetailBox.battleCard.State = BattleCardState.Normal;
            _lastCardDetailBox.Dispose();
        	Destroy(_lastCardDetailBox.gameObject);
            _lastCardDetailBox = null;
        }

        public void ToggleActionBtns(
            bool shouldReadyBtnShown, 
            bool shouldEndTurnBtnShown,
            bool shouldReadyBtnActive = false,
            bool shouldEndTurnBtnActive = false)
        {
            _currentHud.ToggleActionBtns(shouldReadyBtnShown, shouldEndTurnBtnShown, shouldReadyBtnActive, shouldEndTurnBtnActive);
        }
    }
}