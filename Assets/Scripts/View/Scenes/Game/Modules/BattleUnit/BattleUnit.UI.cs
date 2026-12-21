using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Game.Rougelike.Constants;
using NaughtyAttributes;
using Newtonsoft.Json;
using Spine.Unity;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using Color = UnityEngine.Color;

namespace Game
{
    

    public partial class BattleUnit : MonoBehaviour
    {
        /// <summary>
        /// Toggle trạng thái hành động cho unit (khi đến lượt/khi kết thúc lượt)
        /// </summary>
        public void ToggleForAction(bool isAttacker, bool isStart)
        {
            if (CurrentCell == null) return;
            CurrentCell.ToggleForAction(isAttacker, isStart);
        }

        public IEnumerator ShowText(
            string text,
            Color? color = null,
            bool randomPosition = false,
            float fontSize = 50,
            bool isShaking = true,
            bool isNum = false,
            bool shouldRelay = false)
        {
            if (shouldRelay)
            {
                game01.LogUnitActionText(this.UniqueId, text, color,
                    randomPosition, fontSize, isShaking, isNum);
            }

            var offset = Vector3.zero;
            if (randomPosition)
            {
                offset = new Vector3(
                    Common.random.Next(50) - Common.random.Next(50),
                    Common.random.Next(50) - Common.random.Next(50));
            }

            if (color.Equals(Color.green)) color = Common.hexColor("0AAB00");

            yield return textAnim.ShowText(
                text, fontSize,
                positionOffset: offset,
                isShaking: isShaking,
                isNum: isNum,
                color: color ?? Color.red);
        }

        public IEnumerator ShowCriticalText(
            string text,
            Color? color = null,
            float fontSize = 80,
            bool isShaking = true)
        {
            yield return textAnimCritical.ShowText(text, fontSize: fontSize, isShaking: isShaking, color: color);
        }

        /// <summary>
        /// Set các tham số hiện UI unit tấn công và bị tấn công ở cell
        /// </summary>
        /// <param name="targets"></param>
        /// <returns></returns>
        private IEnumerator PreProcess(List<BattleUnit> targets)
        {
            Logger.Info("HandleExceptionSkillBuff :", "Pre Process");

            game01._currentGameBattleUnits = new Dictionary<string, object>
            {
                { "attackUnit", this },
                { "targetUnits", targets ?? new List<BattleUnit>() }
            };

            yield return game01.processBattleUnit(true);
        }
        /// <summary>
        /// Reset UI unit tấn công và bị tấn công ở cell
        /// </summary>
        /// <returns></returns>
        private IEnumerator PostProcess()
        {
            Logger.Info("HandleExceptionSkillBuff :", "Post Process");
            game01.PostVideoBattle();
            yield return null;
        }

        public void RefreshHpCircleBar()
        {
            Logger.Info("Refreshing hp circle bar");
           
            try
            {
                UnitCircle.SetHp(LiveData());
            }
            catch (Exception e)
            { 
                Debug.LogWarning("Excepttion UnitCircle "+e.Message);
            }
        }
    }
}
