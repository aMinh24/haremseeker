using System;
using System.Collections;
using System.Collections.Generic;
using Game.Interfaces;
using Game.Managers;
using NaughtyAttributes;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.Serialization;


namespace Game
{
    public class Tablet_GameHID : MonoBehaviour, IHud
    {
        // public delegate void GameHIDClickDelegate(bool isReadyButton, bool isTimeout);

        [SerializeField, ReadOnly] public Game01 game01;

        [Header("Modals")] public GameObject SettingsModalPrefab;

        [Header("Players")] [SerializeField] private RectTransform _headerRtf;
        [SerializeField] private TextMeshProUGUI player1Name;
        [SerializeField] private TextMeshProUGUI player2Name;
        // [SerializeField] private PlayerController player1;
        // [SerializeField] private PlayerController player2;
        [SerializeField] private float _headerOffsetTop = 0;

        [Header("UI")] [SerializeField] private Text textCardCounter;
        [SerializeField] private Text textTimer;
        [SerializeField] private GameObject readyBtn;
        [SerializeField] private GameObject readyJewel;
        [SerializeField] private GameObject endTurnBtn;
        [SerializeField] private GameObject endTurnJewel;
        [SerializeField] private TextMeshProUGUI debugPhaseText;
        [SerializeField] private WaveCounter waveCounter;
        [SerializeField] private GameObject _turnCounter;
        [SerializeField] private SpeedUpButton _btnSpeedUp;
        [SerializeField] private TextMeshProUGUI BtnRedText;
        [FormerlySerializedAs("_turnCounter")] [SerializeField] private TextMeshProUGUI _turnCounterValue;

        [Header("Unit circles")] [SerializeField]
        private GameObject _unitCircleTpl;
        [SerializeField]
        private Transform _allyUnitCircleContainer;
        [SerializeField] private Transform _enemyUnitCircleContainer;

        [Header("[DEBUG]")]
        // [SerializeField] private GamePhases _phaseChange;
        [SerializeField, ReadOnly]
        private int _cardCounter;

        public bool isShowingOption { get; private set; }
        // private bool _isReadyButton = false;
        // public bool isReadyButton
        // {
        //     get => _isReadyButton;
        //     set
        //     {
        //         _isReadyButton = value;
        //         readyBtn.SetActive(value);
        //         endTurnBtn.SetActive(true);
        //         SetEndTurnGrayscale(true);
        //         StopTimer();
        //     }
        // }
        // public int cardCounter
        // {
        //     get => _cardCounter;
        //     set
        //     {
        //         _cardCounter = value;
        //         UpdateCardCounter();
        //     }
        // }

        // public GameHIDClickDelegate buttonClick;
        // public ColorAnimate blackBG;
        // public List<SkeletonDataAsset> phaseDataAssets;

        // public ButtonClickDelegate cardClick;
        private Action _onDebugAction = null;
        // public GameObject particlePhase;
        // public GameObject victoryDefeatPhase;

        public void SetTurn(int turn)
        {
            _turnCounterValue.text = game01.CurrentTurn.ToString();
        }


        private GameSettingsModalController optionDialog;

        // private SpineAnimator phaseSA;
        private int secondRemaining = 0;

        private int miliSecondRemaining = 0;

        // private int timerFlag = 0;
        private Coroutine _runningTimerSecCoroutine = null;
        private Coroutine _runningTimerMsCoroutine = null;

        //======================================

        // private void UpdateCardCounter()
        // {
        //     switch (game01.Mode)
        //     {
        //         case GameMode.WaveDefense:
        //         {
        //             textCardCounter.text = "\u221e";
        //             break;
        //         }
        //         default:
        //         {
        //             textCardCounter.text = _cardCounter.ToString();
        //             break;
        //         }
        //     }
        // }

        // DEPRECATED | MANAGED BY IHUD_HUDMANAGER
        // public void RenderPlayers(GameMode gameMode)
        // {
        //     switch (gameMode)
        //     {
        //         case GameMode.Playback:
        //         case GameMode.Host:
        //         case GameMode.Client:
        //         {
        //             var currentPlayer = game01.Player1;
        //             var opponent = game01.Player2;
        //
        //             game01?.ActionLogger.Info($"[INIT_PLAYERS] {currentPlayer.name} >< {opponent.name}");
        //             player1.Render(currentPlayer.avatarGame, currentPlayer.avatarFrame, currentPlayer.name);
        //             player2.Render(opponent.avatarGame, opponent.avatarFrame, opponent.name);
        //             break;
        //         }
        //         case GameMode.Watcher:
        //         {
        //             var currentPlayer = Common.gameConfig.Arena.CurrentCustomMatch.Joiner;
        //             var opponent = Common.gameConfig.Arena.CurrentCustomMatch.Host;
        //
        //             game01?.ActionLogger.Info($"[INIT_PLAYERS] {currentPlayer.name} >< {opponent.name}");
        //             player1.Render(currentPlayer.avatarGame, currentPlayer.avatarFrame, currentPlayer.name);
        //             player2.Render(opponent.avatarGame, opponent.avatarFrame, opponent.name);
        //             break;
        //         }
        //
        //         case GameMode.WaveDefense:
        //         case GameMode.Campaign:
        //         case GameMode.RogueLike:
        //         {
        //             var currentPlayer = Common.gameConfig.Owner;
        //             game01?.ActionLogger.Info($"[INIT_PLAYERS] {currentPlayer?.name ?? "Player"} >< BOT");
        //             if (!game01.IsTesting)
        //             {
        //                 player1.Render(currentPlayer.avatarGame, currentPlayer.avatarFrame, currentPlayer.name);
        //             }
        //             
        //             player1.Render(currentPlayer.avatarGame, currentPlayer.avatarFrame, currentPlayer.name);
        //
        //             player2.gameObject.SetActive(false);
        //             break;
        //         }
        //         case GameMode.Tower:
        //         {
        //             var currentPlayer = Common.gameConfig.Owner;
        //             var opponent = Common.LoadSceneData.initGameData.towerData.enemyTowerData;
        //
        //             game01?.ActionLogger.Info($"[INIT_PLAYERS] {currentPlayer.name} >< {opponent.name}");
        //             player1.Render(
        //                 currentPlayer.avatarGame, 
        //                 currentPlayer.avatarFrame,
        //                 currentPlayer.name
        //             );
        //             player2.Render(opponent.avatarGame,currentPlayer.avatarFrame,opponent.name);
        //             break;
        //         }
        //     }
        //
        // }

        // private void InitPhaseSpine(GamePhases phase)
        // {
        //     phaseSA = new SpineAnimator(phaseDataAssets[(int)phase], transform);
        //     phaseSA.SetLayerSortingOrder("HID", 1);
        //     phaseSA.Reload();
        //     phaseSA.setRenderLayer("NoFocusCamera");
        //     phaseSA.SetAnimation(0, false);
        //     
        //     switch (phase)
        //     {
        //         // case GameHIDPhase.DefeatPhase:
        //         // case GameHIDPhase.VictoryPhase:
        //         // case GameHIDPhase.WaveClearedPhase:
        //         // {
        //         //     var skeletonAnim = phaseSA.skeletonAnimation;
        //         //     skeletonAnim.transform.localPosition = new Vector3(0, 0, -0.1f);
        //         //     skeletonAnim.gameObject.AddComponent<SkeletonRenderTexture>();
        //         //     skeletonAnim.gameObject.AddComponent<SkeletonRenderTextureFadeout>();
        //         //     var skeletonRT = skeletonAnim.gameObject.GetComponent<SkeletonRenderTexture>();
        //         //     skeletonRT.quadMaterial = quadMaterial;
        //         //     skeletonRT.layerName = "HID";
        //         //     skeletonRT.renderLayer = "NoFocusCamera";
        //         //     var skeletonRTF = skeletonAnim.gameObject.GetComponent<SkeletonRenderTextureFadeout>();
        //         //     skeletonRTF.enabled = false;
        //         //     skeletonRTF.fadeoutSeconds = 0.25f;
        //         //     break;
        //         // }
        //     }
        // }

        // DEPRECATED | MANAGED BY GameOverlay
        // public void HidePhase(float duration = 2.0f, bool shouldDestroy = false)
        // {
        //     var skeletonAnim = phaseSA?.skeletonAnimation;
        //     var skeletonRTF = skeletonAnim?.gameObject?.GetComponent<SkeletonRenderTextureFadeout>();
        //     if (skeletonRTF != null)
        //     {
        //         skeletonRTF.fadeoutSeconds = duration;
        //         skeletonRTF.enabled = true;
        //         
        //     }
        //
        //     if (!shouldDestroy) return;
        //     
        //     particlePhase.SetActive(false);
        //     victoryDefeatPhase.SetActive(false);
        //     
        //     if (phaseSA == null) return;
        //     phaseSA.SetLayerSortingOrder("Hidden", 1);
        //     phaseSA.setRenderLayer("Default");
        //     phaseSA.skeletonAnimation.gameObject.SetActive(false);
        //     // phaseSA.Destroy();
        //     // phaseSA = null;
        //     
        // }

        // public void buttonAction()
        // {
        //     buttonClick?.Invoke(isReadyButton, false);
        // }

        // [Button()]
        // public void TogglePhase(GamePhases? phase)
        // {
        //     StartCoroutine(ChangePhase(phase ?? _phaseChange, true));
        // } 

        // DEPRECATED | MANAGED BY GameOverlay
        // public IEnumerator ChangePhase(GamePhases phase, bool forceHide = false)
        // {
        //     if (phase == GamePhases.CommandPhase && game01 != null) game01.CurrentTurn++;
        //
        //     StopTimer();
        //     readyBtn.SetActive(false);
        //     SetEndTurnGrayscale(true);
        //     textTimer.text = "";
        //
        //     SoundManager.Instance.PlaySfx(phase == GamePhases.CommandPhase 
        //                                             ? SfxClips.CommandPhase 
        //                                             : SfxClips.ActionPhase);
        //
        //     if (phase == GamePhases.CommandPhase) yield return Helper.Delay(0.3f);
        //     InitPhaseSpine(phase);
        //     // game01?.showAstronomyTower(false);
        //     // game01?.showAstronomyLight(0);
        //
        //     switch (phase)
        //     {
        //         case GamePhases.DefeatPhase:
        //         case GamePhases.WaveClearedPhase:
        //         case GamePhases.VictoryPhase:
        //         {
        //             victoryDefeatPhase.SetActive(true);
        //             yield return new WaitForEndOfFrame();
        //             
        //             yield return ToggleBackdrop(true, duration: .3f);
        //             yield return Helper.Delay(1.1f);
        //
        //             if (forceHide)
        //             {
        //                 particlePhase.SetActive(false);
        //                 yield return ToggleBackdrop(false);
        //             }
        //             
        //             break;
        //         }
        //         default:
        //         {
        //             particlePhase.SetActive(true);
        //             yield return new WaitForEndOfFrame();
        //             
        //             yield return ToggleBackdrop(true, duration: .3f);
        //             yield return Helper.Delay(1.1f);
        //             
        //             particlePhase.SetActive(false);
        //             yield return ToggleBackdrop(false);
        //             
        //             // game01?.showAstronomyTower(true);
        //             // game01?.showAstronomyLight(1, 0.5f);
        //             
        //             HidePhase(shouldDestroy: true);
        //             break;
        //         }
        //     }
        // }
        //

        // DEPRECATED | MANAGED BY GameOverlay
        // public IEnumerator ToggleBackdrop(bool isShow, float blurValue = 1.0f, float blackAlpha = 0.85f, float startBlackAlpha = 0.0f, float duration = 0.3f)
        // {   
        //     if (isShow)
        //     {
        //         blackBG.gameObject.SetActive(true);
        //         blackBG.minAlpha = startBlackAlpha;
        //         blackBG.maxAlpha = blackAlpha;
        //         blackBG.duration = duration;
        //         blackBG.show();
        //         game01?.GameOverlay.ToggleBlur(true, duration: duration);
        //         yield return Helper.Delay(duration);
        //         game01?.Pause(true);
        //     }
        //     else
        //     {
        //         blackBG.duration = duration;
        //         blackBG.maxAlpha = blackAlpha;
        //         game01?.Pause(false);
        //         blackBG.hide();
        //         game01?.GameOverlay.ToggleBlur(false, duration: duration);
        //         yield return Helper.Delay(duration);
        //         blackBG.gameObject.SetActive(false);
        //     }
        // }



        public void RenderPlayers(GameMode mode, Challenger player1, Challenger player2 = null)
        {
            player1Name.text = player1.name;
            player2Name.text = player2?.name ?? "";
        }

        // public void EndTurn()
        // {
        //     StopTimer();
        //     readyBtn.SetActive(false);
        //     SetEndTurnGrayscale(true);
        //     textTimer.text = "";
        // }

        public void SetCardCounter(int count = -1)
        {
            if(game01.Mode != GameMode.Watcher){
            textCardCounter.text = count == -1 ? "\u221e" : count.ToString();
            }
        }

        public void Toggle(bool isShown)
        {
            throw new NotImplementedException();
        }

        // public void SetEndTurnGrayscale(bool isGrayscale)
        // {
        //     endTurnJewel.SetActive(!isGrayscale);
        //     
        //     endTurnBtn.GetComponent<RawImage>().MakeACopy();
        //     endTurnBtn.GetComponent<RawImage>().material.SetFloat("_GrayscaleAmount", isGrayscale ? 1.0f : 0.0f);
        // }

        public void ToggleBtnGrayscale(bool isGrayscaled, GameObject btn, GameObject jewel)
        {
            jewel.SetActive(!isGrayscaled);
            btn.GetComponentInChildren<RawImage>().MakeACopy();
            btn.GetComponentInChildren<RawImage>().material.SetFloat("_GrayscaleAmount", isGrayscaled ? 1.0f : 0.0f);
        }

        public void SetPlayerUI(GameHudManager.PlayerUiType type, Action<GamePhases> onActionBtnClick)
        {
            readyBtn.SetActive(false);
            readyJewel.SetActive(false);
            endTurnBtn.SetActive(false);
            endTurnJewel.SetActive(false);
            var readyBtnController = readyBtn.GetComponent<Button>();
            readyBtnController.onClick.RemoveAllListeners();
            var endTurnBtnController = endTurnBtn.GetComponent<Button>();
            endTurnBtnController.onClick.RemoveAllListeners();

            switch (type)
            {
                case GameHudManager.PlayerUiType.NotReady:
                {
                    readyBtn.SetActive(true);
                    readyJewel.SetActive(true);
                    readyBtnController.onClick.AddListener(() => {
                        onActionBtnClick?.Invoke(GamePhases.BeforeInitPhase);
                        game01.LockDragUnitCircle();
                        });
                    ToggleBtnGrayscale(false, readyBtn, readyJewel);
                    break;
                }
                case GameHudManager.PlayerUiType.Ready:
                {
                    readyBtn.SetActive(true);
                    readyJewel.SetActive(true);
                    ToggleBtnGrayscale(true, readyBtn, readyJewel);
                    break;
                }
                case GameHudManager.PlayerUiType.StartTurn:
                {
                    endTurnBtn.SetActive(true);
                    endTurnJewel.SetActive(true);
                    endTurnBtnController.onClick.AddListener(() => onActionBtnClick?.Invoke(GamePhases.CommandPhase));
                    ToggleBtnGrayscale(false, endTurnBtn, endTurnJewel);
                    break;
                }
                case GameHudManager.PlayerUiType.EndTurn:
                {
                    endTurnBtn.SetActive(true);
                    endTurnJewel.SetActive(true);
                    ToggleBtnGrayscale(true, endTurnBtn, endTurnJewel);
                    break;
                }
            }
            if(game01.Mode == GameMode.Watcher && endTurnBtn.activeSelf){
            endTurnBtnController.onClick.RemoveAllListeners();
            ToggleBtnGrayscale(true, endTurnBtn, endTurnJewel);
            }
            
        }
        
        public UnitCircle CreateUnitCircle(bool isEnemySide)
        {
            var container = isEnemySide ? _enemyUnitCircleContainer : _allyUnitCircleContainer;
            var unitCircle = Instantiate(_unitCircleTpl, container);
            unitCircle.transform.localScale = Vector3.one * 150;
            unitCircle.SetActive(true);
            return unitCircle.GetComponentInChildren<UnitCircle>();
        }
        
        public void RemoveUnitCircle(UnitCircle unitCircle)
        {
            if(unitCircle != null)
            Destroy(unitCircle.transform.parent.gameObject);
        }

        //if seconds = 0 => set time to infinity icon
        public void StartTimer(int seconds = 0, Action onTimeOut = null)
        {
            // readyBtn.SetActive(isReadyButton);
            //
            // if (isReadyButton)
            // {
            //     endTurnBtn.SetActive(false);
            // }
            // else
            // {
            //     endTurnBtn.SetActive(true);
            //     SetEndTurnGrayscale(false);
            // }


            if (seconds <= 0)
            {
                textTimer.text = "∞";
                return;
            }

            if (_runningTimerSecCoroutine != null)
            {
                StopTimer(false);
            }

            _runningTimerSecCoroutine = StartCoroutine(timerTick(seconds, onTimeOut));
        }

        private IEnumerator timerTick(int seconds, Action onTimeOut = null)
        {
            // timerFlag++;
            // var flag = timerFlag;

            secondRemaining = seconds;
            while (true)
            {
                if (game01 != null && game01.IsGamePaused) yield return game01.CheckGamePaused();

                // if (flag != timerFlag)
                // {
                //     textTimer.text = "";
                //     break;
                // }

                secondRemaining--;
                miliSecondRemaining = 100;
                if (secondRemaining == seconds - 1)
                    // StartCoroutine(miliSecondTick(flag));
                    _runningTimerMsCoroutine = StartCoroutine(miliSecondTick(onTimeOut));

                if (secondRemaining < 0)
                {
                    // if (buttonClick != null) buttonClick(isReadyButton, tru     e);
                    break;
                }

                yield return game01.Helper.DelayRealtime(1);
            }
        }
        
        public void Init()
        {
            _btnSpeedUp.OnChange.AddListener(HandleOnSpeedChange);
            string langCode = GameSettingsController.Instance?.gameSettings?.langCode ?? "vi";

            switch (langCode)
            {
                case "ru":
                case "vi":
                case "es":
                    BtnRedText.fontSize = 8;
                    break;
                default:
                    // Handle other languages or do nothing
                    break;
            }
            return; 
            
        }
        
        private void HandleOnSpeedChange(float newSpeed)
        {
            game01.SetSpeed(newSpeed);
        }
        
        private void HandleOnAutoChange(bool isAuto)
        {
            game01.SetAuto(isAuto);
        }

        private void Awake()
        {
            waveCounter.gameObject.SetActive(false);
            _btnSpeedUp.gameObject.SetActive(false);
            
            var deviceType = Common.GetAspectRatio();
            switch (deviceType)
            {
                case ScreenAspectRatio.StandardRatio16_9:
                {
                    _headerRtf.anchoredPosition = new Vector2(
                        _headerRtf.anchoredPosition.x,
                        _headerRtf.anchoredPosition.y + _headerOffsetTop
                        );
                    return;
                }
                
            }
        }

        private IEnumerator miliSecondTick(Action onTimeOut = null)
        {
            while (true)
            {
                if (game01 != null && game01.IsGamePaused) yield return game01.CheckGamePaused();

                // if (flag != timerFlag)
                // {
                //     textTimer.text = "";
                //     break;
                // }

                var multiplier = 1 / 0.05f;
                var value = 100 / multiplier;

                miliSecondRemaining -= Common.round(value);
                miliSecondRemaining = Math.Max(miliSecondRemaining, 0);
                if (miliSecondRemaining >= 0 && secondRemaining >= 0)
                    textTimer.text = (secondRemaining < 10 ? "0" : "") + secondRemaining +
                                     (miliSecondRemaining < 10 ? ".0" : ".") + miliSecondRemaining;
                else
                {
                    textTimer.text = "00.00";
                    onTimeOut?.Invoke();
                }

                yield return game01.Helper.DelayRealtime(0.05f);
            }
        }

        public void StopTimer(bool shouldHide)
        {
            // timerFlag++;
            if (_runningTimerSecCoroutine != null)
            {
                StopCoroutine(_runningTimerSecCoroutine);
                _runningTimerSecCoroutine = null;
            }

            if (_runningTimerMsCoroutine != null)
            {
                StopCoroutine(_runningTimerMsCoroutine);
                _runningTimerMsCoroutine = null;
            }

            if (shouldHide) textTimer.text = "";
        }


        private bool checkCounter(int number)
        {
            if (resetCounter < number)
            {
                resetCounter++;
                return false;
            }

            resetCounter = 0;
            return true;
        }

        int resetCounter = 0;
        int maxCounter = 5;


        public void cardButtonAction()
        {
            if (!checkCounter(maxCounter)) return;
            maxCounter = 0;
            _onDebugAction?.Invoke();
        }

        // public IEnumerator AutoTest()
        // {
        //     yield return Helper.Delay(1.0f);
        //     buttonAction();
        // }

        public void Restart()
        {
            ModalController.Instance.CloseModal();
            ModalController.Instance.ShowConfirm(LanguageKeys.GameBattleDialogRestartBattleTitle.Text(),
                LanguageKeys.GameBattleDialogRestartBattleMsg.Text(), okText: LanguageKeys.GameBattleSettingsRestartMenu.Text(), cancelText: LanguageKeys.CommonCancelBtn.Text(), onOk:
                () =>
                {
                    Time.timeScale = 1;
                    Common.LoadScene(GameScenes.Game01, Common.LoadSceneData, false);
                }, onCancel: closeDialog, shouldAnimate: false);
        }

        public void OpenSettings()
        {
            isShowingOption = true;
            game01.SetGameState(GameState.UnInteractable, true);
            game01.TogglePause(true);
            ModalController.Instance.OpenModal(SettingsModalPrefab, modal =>
            {
                var controller = modal.GetComponent<GameSettingsModalController>();
                controller.onBeforeQuit = ConfirmQuit;
                controller.onCloseDialog = closeDialog;
                controller.onRestart = Restart;
                optionDialog = controller;
                if (game01.Mode is GameMode.Campaign or GameMode.Demo) optionDialog.ShowRestartButton();
                if (
                    (Common.gameConfig.GameStorage.isGuideView != null && Common.gameConfig.GameStorage.isGuideView.Count != 0)  && 
                    !Common.gameConfig.getGuideView(1))
                {
                    optionDialog.forfeitButton.interactable = false;
                }
                else
                {
                    optionDialog.forfeitButton.interactable = true;
                }
                   if(game01.Mode == GameMode.Watcher){
                        optionDialog.forfeitButton.GetComponentInChildren<TextMeshProUGUI>().text = LanguageKeys.CommonExitBtn.Text();
                }else{
                    optionDialog.forfeitButton.GetComponentInChildren<TextMeshProUGUI>().text = LanguageKeys.GameBattleSettingsForfeitBtn.Text();
                }
            });
        }

        public GameObject GetGameObject()
        {
            return gameObject;
        }

        private void ConfirmQuit()
        {
            UnityThread.executeInLateUpdate(async () =>
            {
                ModalController.Instance.CloseModal();
                // ModalController.Instance.ShowConfirm(LanguageKeys.GameBattleDialogForfeitBattleTitle.Text(),
                //     LanguageKeys.GameBattleDialogForfeitBattleMsg.Text(), async () =>
                //     {
                //         isShowingOption = false;
                //         optionDialog = null;
                //
                //         switch (game01.Mode)
                //         {
                //             case GameMode.Campaign:
                //                 Common.gameConfig.Campaign.CleanUp();
                //                 StartCoroutine(game01.Forfeit());
                //                 ModalController.Instance.CloseModal();
                //                 return;
                //                 break;
                //             case GameMode.Tutorial:
                //                 Common.gameConfig.setGuideView(1,true);
                //                 await GameStorage.Save();
                //                 break;
                //             case GameMode.WaveDefense:
                //             case GameMode.RogueLike:
                //             case GameMode.Tower:
                //                 StartCoroutine(game01.Forfeit());
                //                 ModalController.Instance.CloseModal();
                //                 return;
                //                 break;
                //             case GameMode.Host or GameMode.Client or GameMode.Watcher:
                //                 // Arena mode
                //                 await game01.LeaveBattleProcess();
                //                 await Common.gameConfig.Arena.SummarizeMatch(false, false, true);
                //                 await Common.gameConfig.Arena.CleanUpAfterChallenge();
                //                 StartCoroutine(game01.Forfeit());
                //                 ModalController.Instance.CloseModal();
                //                 return;
                //                 break;
                //         }
                //
                //         UnityThread.executeInLateUpdate(() =>
                //             Common.LoadScene(GameScenes.BaseScene, shouldCleanUpAddressable: true));
                //     }, onCancel: closeDialog, okText: LanguageKeys.GameBattleSettingsForfeitBtn.Text(),
                //     cancelText: LanguageKeys.CommonCancelBtn.Text());
                
                isShowingOption = false;
                optionDialog = null;

                switch (game01.Mode)
                {
                    case GameMode.Campaign:
                        Common.gameConfig.Campaign.CleanUp();
                        StartCoroutine(game01.Forfeit());
                        ModalController.Instance.CloseModal();
                        return;
                        break;
                    case GameMode.Tutorial:
                        Common.gameConfig.setGuideView(1,true);
                        await GameStorage.Save();
                        break;
                    case GameMode.WaveDefense:
                    case GameMode.RogueLike:
                    case GameMode.Tower:
                        StartCoroutine(game01.Forfeit());
                        ModalController.Instance.CloseModal();
                        return;
                        break;
                        case GameMode.Watcher:{
                            await Common.gameConfig.Arena.CleanUpAfterChallenge();
                            break;
                        }
                    case GameMode.Host or GameMode.Client:
                        // Arena mode
                        await game01.LeaveBattleProcess();
                        //23/10/24 Khoa Turn of : case forfeit and gameEndScene -> funt SummarizeMatch run double
                        //await Common.gameConfig.Arena.SummarizeMatch(false, false, true);
                        await Common.gameConfig.Arena.CleanUpAfterChallenge(IsLeaveReal: false);
                        StartCoroutine(game01.Forfeit());
                        ModalController.Instance.CloseModal();
                        return;
                        break;
                }

                UnityThread.executeInLateUpdate(() =>
                    Common.LoadScene(GameScenes.BaseScene, shouldCleanUpAddressable: true));

                Tracker.Instance.TrackActionEvent(EventName.quitBattle.ToString(), new Dictionary<string, object>()
                {
                    { "gameMode", game01.Mode.ToString() },
                    { "quitBattleReason", "abandon match" },
                });
            });
        }

        private void closeDialog()
        {
            game01.ResetGameState();
            game01.TogglePause(false);
            isShowingOption = false;
            optionDialog = null;
            print("OPTION CLOSED");
        }

        public void ToggleWaveDefenseCounter(bool isShown)
        {
            _turnCounter.gameObject.SetActive(!isShown);
            waveCounter.gameObject.SetActive(isShown);
        }
        
        
        public void ToggleSpeedUpButton(bool isShown)
        {
            _btnSpeedUp.gameObject.SetActive(isShown);
        }

        public void SetWave(int currentWave)
        {
            waveCounter.WaveCount = currentWave;
        }

        public string GetCountdownTime()
        {
            if (_runningTimerSecCoroutine == null) return null;
            return textTimer.text;
        }

        public void ToggleActionBtns(bool shouldReadyBtnShown, bool shouldEndTurnBtnShown, bool shouldReadyBtnActive,
            bool shouldEndTurnBtnActive)
        {
            if (!shouldReadyBtnShown || !shouldEndTurnBtnShown)
            {
                textTimer.text = "";
            }

            readyBtn.SetActive(shouldReadyBtnShown);
            readyJewel.SetActive(shouldReadyBtnShown);
            endTurnBtn.SetActive(shouldEndTurnBtnShown);
            endTurnJewel.SetActive(shouldEndTurnBtnShown);
            if (shouldReadyBtnShown) ToggleBtnGrayscale(!shouldReadyBtnActive, readyBtn, readyJewel);
            if (shouldEndTurnBtnShown) ToggleBtnGrayscale(!shouldEndTurnBtnActive, endTurnBtn, endTurnJewel);
        }

        public void SetDebugAction(Action action)
        {
            _onDebugAction = action;
        }


        // public void EscButton()
        // {
        //     if (isShowingOption && optionDialog != null)
        //     {
        //         ModalController.Instance.CloseModal(optionDialog.gameObject);
        //         closeDialog();
        //     }
        //     else
        //     {
        //         OpenSettings();
        //     }
        // }
    }
}
