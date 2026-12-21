using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using NaughtyAttributes;
using Newtonsoft.Json;

namespace Game
{
    [Serializable]
    public class BlackIronReplayData
    {
        public CellRelayActionType type;
        public RSPoint cellLocation = null;
        public int turnLeft = -1;
    }

    public class CellBlackIron:BattleCellObject
    {
        public static string ObjectID = "BLACK_IRON";
        public IEnumerator InitObject(BattleCell cell, BattleCard card) {
            currentCell = cell; 
            cell.BlackIron = this;
            base.ObjectID = ObjectID;
            
            SetTurn(card.cardConfig.cardInfo.terrainShard.pA);
           
            base.CustomDestroyer = DestroyObject();
            yield return base.InitObject(cell, card,ObjectID, card.isEnemyCard);
        }
        public new IEnumerator DestroyObject()
        {
            currentCell.BlackIron = null;
            yield return base.DestroyObject();
        }
        public IEnumerator Trigger(
            IEnumerator OnOutOfTurn = null, 
            bool shouldRelay=  true, 
            bool forceOutOfTurn = false
        ) {
            if (forceOutOfTurn)
            {
                yield return base.Trigger(OnOutOfTurn, forceOutOfTurn: forceOutOfTurn);
                yield break;
            }
            /* 24/02/2024 Prevents the targeted Terrain tile from merging
             into Great Terrain for (pA) turns. The targeted Terrain can still 
             be altered by other Runes while Black Iron's effect is active.*/
            if (shouldRelay)
            {
                RelayToClient(new BlackIronReplayData
                {
                    type = CellRelayActionType.Trigger,
                    cellLocation = currentCell.location,
                    turnLeft = TurnLeft
                });
            }
            
            yield return base.Trigger(OnOutOfTurn, forceOutOfTurn: forceOutOfTurn);
        }
        
        //REPLAY RUNCTION
        public void RelayToClient(BlackIronReplayData data, Game01 gameController = null)
        {
            base.RelayToClient(JsonConvert.SerializeObject(data), gameController);
        }

        public IEnumerator Replay(
            BlackIronReplayData data,
            Game01 game01,
            IEnumerator OnOutOfTurn = null
        )
        {
            switch (data.type)
            {
                case CellRelayActionType.Trigger:
                {
                    Logger.Info("BlackIron/Replaying", "Trigger");
                    TurnLeft = data.turnLeft;
                    yield return Trigger(OnOutOfTurn, shouldRelay: false);
                    yield break;
                }
            }
        }
    }
}