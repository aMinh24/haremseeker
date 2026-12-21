using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Game.Managers;
using NaughtyAttributes;
using Spine.Unity;
using UnityEngine;
using UnityEngine.Serialization;

namespace Game
{
    /// <summary>
    /// For handling unit dialogue box display actions
    /// </summary>
    public partial
        class Game01 : MonoBehaviour
    {
        private DemoChat _currentDialog;

        public bool SkipActiveDialogueForTest()
        {
            if (_currentDialog == null) return false;
            _currentDialog.SkipForTest();
            return true;
        }
        private IEnumerator ShowDialogue(List<BattleUnit> actors, List<List<string>> chatlines)
        {
            if(_currentDialog != null){
                yield return new WaitUntil(() => _currentDialog == null);
            } 
            var chat = Instantiate(demoChat, new Vector3(0, 0), Quaternion.identity);
           _currentDialog = chat;    
            yield return GameOverlay.ToggleBackdrop(true, 0.8f, 0.4f);
            yield return chat.PlayChatlines(actors, chatlines);
            yield return GameOverlay.ToggleBackdrop(false, 0.8f, 0.4f);
        }

        private IEnumerator ShowCampaignPostChat(bool isVictory)
        {
            if (Mode != GameMode.Campaign) yield break;

            var scriptUnits = new List<BattleUnit>();
            var scriptContents = new List<List<string>>();

            var campaignScript = Common.gameConfig.Campaign?.PlayingStage?.script;
            if (campaignScript is null) yield break;

            var stagePostScript = campaignScript?.postBattle;
            if (stagePostScript == null) yield break;
            var stageScript = isVictory ? stagePostScript.victory : stagePostScript.defeated;
            var enemyData = units.Skip(3).ToList();
            var unitData = units.Take(3).ToList();

            stageScript.ForEach(item =>
            {
                var hasUnit = false;
                // Get/validate enemy script
                if (item.enemyIndex != -1 && enemyData.Count > item.enemyIndex)
                {
                    scriptUnits.Add(enemyData[item.enemyIndex]);
                    hasUnit = true;
                }

                // Get/validate unit script
                if (item.unitIndex != -1)
                {
                    scriptUnits.Add(unitData[item.unitIndex]);
                    hasUnit = true;
                }

                if (!hasUnit) return;
                scriptContents.Add(new List<string> { item.GetScripByLang()});
            });

            yield return ShowDialogue(scriptUnits, scriptContents);
        }

        private IEnumerator ShowCampaignChat(bool isBossScript)
        {
            if (Mode != GameMode.Campaign) yield break;
           
            var scriptUnits = new List<BattleUnit>();
            var scriptContents = new List<List<string>>();

            var script = Common.gameConfig.Campaign?.PlayingStage?.script;
            if (script == null) yield break;

            var stageScript = isBossScript ? script.preBossBattle : script.preBattle;
            if (stageScript == null || stageScript.Count == 0) yield break;
            var enemies = GetEnemyUnits(true, true, includeSubUnits: false);
            var allies = GetAllyUnits(true, true, includeSubUnits: false);
            stageScript.ForEach(item =>
            {
                var hasUnit = false;
                // Get/validate enemy script
                if (item.enemyIndex != -1 && enemies.Count > item.enemyIndex)
                {
                    scriptUnits.Add(enemies[item.enemyIndex]);
                    hasUnit = true;
                }

                // Get/validate unit script
                if (item.unitIndex != -1)
                {
                    scriptUnits.Add(allies[item.unitIndex]);
                    hasUnit = true;
                }

                if (!hasUnit) return;
                scriptContents.Add(new List<string> { item.GetScripByLang() });
            });

            yield return ShowDialogue(scriptUnits, scriptContents);
        }
        public bool HasDyingDialogue(BattleUnit unit){
              var unitScript = Common.GetValueOrDefault(
                Common.gameConfig.ScriptsByUnitId,
                unit.UnitConfig.unitInfo.id);
            return unitScript != null && unitScript.LocaleDisplayData.dieScripts.Count >= 1;
        }
        public IEnumerator ShowDyingDialogue(BattleUnit unit)
        {
            if (Mode != GameMode.Campaign) yield break;
         
            if (CurrentTurn >= Helper.config.MAX_TURN_DRAW) yield break; //KHOA UPDATE: tránh bug khi turn 12 tất cả unit chết dẫn đến show hộp thoại đè lên và gây stuck game
         
            // Get unit die script
            var scriptContents = new List<List<string>>();

            var unitScript = Common.GetValueOrDefault(
                Common.gameConfig.ScriptsByUnitId,
                unit.UnitConfig.unitInfo.id);
            if (unitScript == null || unitScript.LocaleDisplayData.dieScripts.Count < 1) yield break;

            // Get random chatline
            scriptContents.Add(Common.GetSampleFromList(unitScript.LocaleDisplayData.dieScripts, 1));

            yield return ShowDialogue(new List<BattleUnit> { unit }, scriptContents);
        }
    }
}