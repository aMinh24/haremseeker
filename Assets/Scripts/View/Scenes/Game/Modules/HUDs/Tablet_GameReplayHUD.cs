using System;
using System.Collections;
using System.Collections.Generic;
using Game.Interfaces;
using Game.Managers;
using NaughtyAttributes;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace Game
{
    public class Tablet_GameReplayHUD : MonoBehaviour, IHud
    {
        [SerializeField, ReadOnly] public Game01 game01;
        [SerializeField] private GameObject _turnCounter;
        [SerializeField] private TextMeshProUGUI _turnCounterValue;

        [Header("Players")] 
        [SerializeField] private TextMeshProUGUI player1Name;
        [SerializeField] private TextMeshProUGUI player2Name;
        // [SerializeField] private PlayerController _player1;
        // [SerializeField] private PlayerController _player2;

        [Header("Actions")] [SerializeField] private Button _btnExit;
        [SerializeField] private PauseButton _btnPause;
        [SerializeField] private SpeedUpButton _btnSpeedUp;
        
        [Header("Unit circles")] [SerializeField]
        private GameObject _unitCircleTpl;
        [SerializeField]
        private Transform _allyUnitCircleContainer;
        [SerializeField] private Transform _enemyUnitCircleContainer;

        //======================================
        
        public void SetTurn(int turn)
        {
            _turnCounterValue.text = game01.CurrentTurn.ToString();
        }

        public void Init()
        {
            _btnPause.OnChange = HandleOnTogglePause;
            _btnSpeedUp.OnChange.AddListener(HandleOnSpeedChange);

        }
        
        public void ToggleAutoButton(bool isShown)
        {
            return;
        }
        
        public void ToggleSpeedUpButton(bool isShown)
        {
            return;
        }

        private void HandleOnTogglePause(bool paused)
        {
            game01.TogglePause(paused);
        }

        private void HandleOnSpeedChange(float newSpeed)
        {
            game01.SetSpeed(newSpeed);
        }

        public void Quit()
        {
            game01.TogglePause(true);
            UnityThread.executeInLateUpdate(() =>
            {
                ModalController.Instance.ShowConfirm(LanguageKeys.CommonConfirmBtn.Text(),
                    LanguageKeys.NoticeExitReplay.Text(),
                    async () =>
                    {
                        UnityThread.executeInLateUpdate(() =>
                        {
                            Time.timeScale = 1;
                            Common.LoadScene(GameScenes.BaseScene, shouldCleanUpAddressable:true, forceClearPersistentAddressable:true);
                        });
                    }, () => { game01.TogglePause(false);  _btnPause.Paused = false; }, okText: LanguageKeys.CommonConfirmBtn.Text(),
                    cancelText: LanguageKeys.CommonCancelBtn.Text());
            });
        }
        
        public GameObject GetGameObject()
        {
            return gameObject;
        }

        public void RenderPlayers(GameMode mode, Challenger player1, Challenger player2 = null)
        {
            player1Name.text = player1.name;
            player2Name.text = player2?.name ?? "";
        }

        public void SetCardCounter(int count = -1)
        {
            return;
        }

        public void Toggle(bool isShown)
        {
            return;
        }

        public void SetPlayerUI(GameHudManager.PlayerUiType type, Action<GamePhases> onActionBtnClick = null)
        {
            return;
        }

        public void StartTimer(int seconds, Action onTimeOut = null)
        {
            return;
        }

        public void StopTimer(bool shouldHide)
        {
            return;
        }

        public void ToggleWaveDefenseCounter(bool isShown)
        {
            return;
        }

        public void SetWave(int currentWave)
        {
            return;
        }

        public string GetCountdownTime()
        {
            return null;
        }

        public void ToggleActionBtns(bool shouldReadyBtnShown, bool shouldEndTurnBtnShown,
            bool shouldReadyBtnActive = false,
            bool shouldEndTurnBtnActive = false)
        {
            return;
        }

        public void SetDebugAction(Action action)
        {
            return;
        }
        
        public UnitCircle CreateUnitCircle(bool isEnemySide)
        {
            var unitCircle = Instantiate(_unitCircleTpl, isEnemySide ? _enemyUnitCircleContainer : _allyUnitCircleContainer);
            unitCircle.transform.localScale = Vector3.one * 150;
            unitCircle.gameObject.SetActive(true);
            return unitCircle.GetComponentInChildren<UnitCircle>();
        }
        
        public void RemoveUnitCircle(UnitCircle unitCircle)
        {
            if (unitCircle == null) return;
            Destroy(unitCircle.transform.parent.gameObject);
        }
    }
}
