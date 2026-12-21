using System;
using System.Collections;
using System.Collections.Generic;
using Game.Interfaces;
using Game.Managers;
using NaughtyAttributes;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace Game
{
    public class GameReplayHUD : MonoBehaviour, IHud
    {
        [SerializeField, ReadOnly] public Game01 game01;

        [Header("Players")] [SerializeField] private PlayerController _player1;
        [SerializeField] private PlayerController _player2;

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
            return;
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
                           // Time.timeScale = 1;
                            Common.LoadScene(GameScenes.BaseScene, shouldCleanUpAddressable:true, forceClearPersistentAddressable:true);
                        });
                    }, () =>
                    {
                        game01.TogglePause(false);
                        _btnPause.Paused = false;
                    }, okText: LanguageKeys.CommonConfirmBtn.Text(),
                    cancelText: LanguageKeys.CommonCancelBtn.Text());
            });
        }

        public void RenderPlayers(GameMode mode, Challenger player1, Challenger player2 = null)
        {
            this._player1.Render(player1.avatarGame, player1.avatarFrame, player1.name);
            this._player2.gameObject.SetActive(player2 != null);
            if (player2 != null) this._player2.Render(player2.avatarGame, player2.avatarFrame, player2.name);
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
        
        public GameObject GetGameObject()
        {
            return gameObject;
        }
        
        public UnitCircle CreateUnitCircle(bool isEnemySide)
        {
            var unitCircle = Instantiate(_unitCircleTpl, isEnemySide ? _enemyUnitCircleContainer : _allyUnitCircleContainer);
            unitCircle.transform.localScale = Vector3.one * 120;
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
