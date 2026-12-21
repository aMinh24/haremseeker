using System;
using System.Collections;
using System.Linq;
using NaughtyAttributes;
using Newtonsoft.Json;
using UnityEngine;
namespace Game
{
    [Serializable]
    public class DevaStatueRelayData
    {
        public CellRelayActionType type;
        public RSPoint cellLocation = null;
        public int turnLeft = -1;
    }
    public class CellDevaStatue:BattleCellObject
    {
        public static string ObjectID = "DEVA_STATUE";
        
        
        public IEnumerator InitObject(BattleCell cell, BattleCard card) {
            currentCell = cell; 
            cell.DevaStatue = this;
            base.ObjectID = ObjectID;
            
            base.CustomDestroyer = DestroyObject();
            Validate();
            SetTurn(card.cardConfig.cardInfo.terrainShard.pA);
            yield return base.InitObject(cell, card,ObjectID, card.isEnemyCard);
        }
        
        public new IEnumerator DestroyObject()
        {
            Unlink();
            currentCell.DevaStatue = null;
            yield return base.DestroyObject();
        }

        public void Validate()
        {
            Unlink(); 
            AffectedUnits = currentCell.GetSurroundingUnits().FindAll(u => u.Links.All(cell => cell.DevaStatue == null));
            AffectedUnits.ForEach(item =>
            {
                Link(item);
            });
            currentCell?.game01?.ActionLogger.Info($"[{currentCell.location.ToString()}][{ObjectID}][VALIDATED] Applied to {string.Join(",", AffectedUnits.Select(u => u.UnitConfig.unitInfo.id).ToList())}");
        }

        public IEnumerator Trigger(
            IEnumerator OnOutOfTurn = null, 
            bool shouldRelay=  true, 
            bool forceOutOfTurn = false , int damageTake=0
        ) {
            if (forceOutOfTurn)
            {
                yield return base.Trigger(OnOutOfTurn, forceOutOfTurn: forceOutOfTurn);
                yield break;
            }
            if (shouldRelay)
            {
              
                RelayToClient(new DevaStatueRelayData()
                {
                    type = CellRelayActionType.Trigger,
                    cellLocation = currentCell.location,
                    turnLeft = TurnLeft
                }); 
            }

            Validate();
            
            yield return base.Trigger(OnOutOfTurn, forceOutOfTurn: forceOutOfTurn);
        }

        public IEnumerator Action_SkillCard(BattleUnit unitSkill,UnitAttackAction actionType, UnitSkill skill = null)
        {
            yield return unitSkill.TriggerSkillAction(actionType,skill,true);
            yield return unitSkill.TriggerSkillAction(actionType,skill,true);
        }
        
        public void RelayToClient(DevaStatueRelayData data, Game01 gameController = null)
        {
            base.RelayToClient(JsonConvert.SerializeObject(data), gameController);
        }

        public IEnumerator Replay(
            DevaStatueRelayData data,
            Game01 game01,
            IEnumerator OnOutOfTurn = null
        )
        {
            switch (data.type)
            {
                case CellRelayActionType.Trigger:
                {
                    Logger.Info("DevaStatue/Replaying", "Trigger");
                    TurnLeft = data.turnLeft;
                    yield return Trigger(OnOutOfTurn, shouldRelay: false);
                    yield break;
                }
            }
        }
    }
}