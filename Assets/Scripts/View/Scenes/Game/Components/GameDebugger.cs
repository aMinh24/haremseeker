using System;
using System.Collections.Generic;
using System.Linq;
using NaughtyAttributes;
using Newtonsoft.Json;
using UnityEngine;

namespace Game.Components
{
    
    
    public class GameDebugger : MonoBehaviour
    {
        [SerializeField, ReadOnly] public Game01 GameController;
        [Range(0.5f, 2.5f)] [SerializeField] private float _speed = 1f;
        [SerializeField] private bool _isHandlingEx = false;

        private void Awake()
        {
            if (GameController == null)
            {
                GameController = GetComponentInChildren<Game01>();
            }
        }

        private void Start()
        {
            Application.logMessageReceivedThreaded += HandleOnException;
        }
        
        private void OnDisable()
        {
            Application.logMessageReceivedThreaded -= HandleOnException;
        }
        
        public bool ContainKeyword(string condition, List<string> keywords)
        {
            return keywords.Any(keyword => condition.Contains(keyword));
        }

        public void HandleOnException(string condition, string stackTrace, LogType type)
        {
            // Only handle exceptions in simulation mode
            if (GameController.Mode != GameMode.Simulation) return;
            if (!GameConfig.GeneratorPipelines.Contains("debug")) return;
            
            if (type == LogType.Exception || type == LogType.Error) // Only handle exceptions
            {
                if (ContainKeyword(condition, new ()
                    {
                        "_GrabTexture",
                        "Shader",
                    })) return;
                if (_isHandlingEx) return;
                _isHandlingEx = true;
                
                Logger.InvalidInfo("Exception found during match, writing...");
                WriteExceptionToFile(condition, stackTrace);
                Logger.ConditionalInfo("Match error, existing...");
                GameController.TogglePause(true);
                StartCoroutine(GameController.ShowEnding(GameController.Helper.config.LOSE));
            }
        }

        private void WriteExceptionToFile(string condition, string stackTrace)
        {
            string timestamp = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
            string filePath =  "GameExceptions/" + timestamp + ".log";

            try
            {
                Common.WriteLog(filePath,
                    $"Exception found during Match!" +
                    "----MATCH INFO-------------------------------------------\n" + 
                    $"ID: {GameController.gameId}\n " +
                    $"Turn: {GameController.CurrentTurn}\n " +
                    $"Phase: {GameController.CurrentPhase}\n " +
                    $"State: {GameController.GameState}\n" +
                    "\n" + 
                    $"Simulation data = {JsonConvert.SerializeObject(Common.LoadSceneData?.initGameData?.simulationData)}\n" + 
                    $"Current Ally = {Common.GetListOfStringInString(GameController.units.Where(i => !i.isEnemy).Select(i => i.UnitConfig.unitInfo.id).ToList())}\n" +
                    $"Current Enemy = {Common.GetListOfStringInString(GameController.units.Where(i => i.isEnemy).Select(i => i.UnitConfig.unitInfo.id).ToList())}\n" +
                    "----EXCEPTION DETAIL-------------------------------------------\n" + 
                    $"{condition}\n" +
                    $"Stack Trace:\n{stackTrace}\n"+
                    "----MATCH LOG-------------------------------------------\n" + 
                    GameController.ActionLogger.LogText);
            }
            catch (Exception ex)
            {
                // Handle potential exception during file writing (optional)
                Debug.LogError("Failed to write exception to file: " + ex.Message);
            }
        }

        private void Update()
        {
            _speed = GameController.Speed;
            if (GameController.IsSettingSpeed) return;
            GameController.SetSpeed(_speed);
        }

        [Button]
        private void SetTurn(int turn)
        {
            GameController.CurrentTurn = Math.Max(GameController.CurrentTurn, turn - 1);
            ModalController.Instance?.ShowAlert("Success", "The selected turn will be applied after the current turn is ended");
        }
        
        [Button] 
        private void KillAllEnemies()
        {
            StartCoroutine(GameController.CleanUpEnemies());
        }
    }
}