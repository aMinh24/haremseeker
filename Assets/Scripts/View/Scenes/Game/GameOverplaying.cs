using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Game.Managers;
using NaughtyAttributes;
using Spine.Unity;
using UnityEditor;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngineInternal;

namespace Game
{
    /// <summary>
    /// For handling game overplaying behaviors
    /// </summary>
    public partial

    class Game01
    {
        private IEnumerator TryTriggerOverplayingBehaviour(
            bool shouldRelay = true, bool force = false)
        {
            // Từ turn 12 nêu trên trở đi, cứ vào cuối turn (đến lượt tháp thiên văn) thì thực hiện task nổ tung sân đấu nêu trên
            if (!IsOverplaying && !force) yield break;
            
            if (shouldRelay) LogGameOverplayingBehaviuor();
            StartCoroutine(ShakeCamera(4));
            yield return new WaitForSeconds(1);

            if (!shouldRelay) yield break;
            
            // thực hiện task cho animation nổ tung toàn bộ sân đấu, gây sát thương cố định 999DMG lên toàn bộ Unit trên sân (cả Unit cả Troop)
            for (var i =0 ; i < units.Count; i++)
            {
                var unit = units[i];
                if (i != units.Count -1)
                {
                    StartCoroutine(unit.Damage(999, null, DamageReason.FireBall));
                    yield return Helper.Delay(0.2f);
                }
                else yield return unit.Damage(999, null, DamageReason.FireBall);
            }
            yield return null;
        }
        
        private IEnumerator TryToggleOverplayingAlert(
            int turnLeft = -1,
            bool shouldRelay = true,
            bool force = false
        )
        {
            if (!ShouldAlertOverplaying && !force) yield break;
            if (shouldRelay) LogGameOverplayingAlert(turnLeft);
            yield return GameOverlay.ToggleOverplayingAlert(turnLeft);
        }
    }
}
