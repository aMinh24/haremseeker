using System;
using Game.Managers;
using UnityEngine;

namespace Game.Interfaces
{
    public interface IHud
    {

        public void Init();
        
        public GameObject GetGameObject();
        public void SetTurn(int turn);
        
        /// <summary>
        /// Remove a unit circle from the HUD
        /// </summary>
        /// <param name="unitCircle"></param>
        public void RemoveUnitCircle(UnitCircle unitCircle);
        
        /// <summary>
        /// Create a unit circle in the HUD
        /// </summary>
        /// <param name="isEnemySide"></param>
        /// <returns></returns>
        public UnitCircle CreateUnitCircle(bool isEnemySide);
        
        /// <summary>
        /// Render player tiles
        /// </summary>
        /// <param name="mode"></param>
        /// <param name="player1"></param>
        /// <param name="player2">(Optional) If this param is not passed, player 2 tile will be hidden from the game</param>
        public void RenderPlayers(GameMode mode, Challenger player1, Challenger player2 = null);

        /// <param name="count">
        /// -1 -> infinity
        /// </param>
        public void SetCardCounter(int count = -1);

        /// <summary>
        /// Show/Hide GUI
        /// </summary>
        /// <param name="isShown"></param>
        public void Toggle(bool isShown);

        /// <summary>
        /// Setup UI (buttons, timer, ...) for different behavior
        /// </summary>
        /// <param name="type"></param>
        /// <param name="onActionBtnClick"></param>
        /// <param name="onActionTimeOut"></param>
        public void SetPlayerUI(GameHudManager.PlayerUiType type, 
            Action<GamePhases> onActionBtnClick = null);

        public void StartTimer(int seconds, Action onTimeOut = null);

        /// <summary>
        /// Stop the countdown timer
        /// </summary>
        /// <param name="shouldHide">Clear the timer text</param>
        public void StopTimer(bool shouldHide);

        public void ToggleWaveDefenseCounter(bool isShown);
        
        
        public void ToggleSpeedUpButton(bool isShown);

        public void SetWave(int currentWave);

        /// <summary>
        /// Get current countdown time. If the timer is not running, return null
        /// </summary>
        public string GetCountdownTime();

        public void ToggleActionBtns(bool shouldReadyBtnShown, bool shouldEndTurnBtnShown,  bool shouldReadyBtnActive = false,
            bool shouldEndTurnBtnActive = false);

        public void SetDebugAction(Action action);
    }
}