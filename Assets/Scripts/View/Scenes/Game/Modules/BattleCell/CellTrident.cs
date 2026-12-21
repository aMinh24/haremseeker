using System;
using System.Collections;
using System.Linq;
using NaughtyAttributes;
using Newtonsoft.Json;
using UnityEngine;
namespace Game
{
    [Serializable]
    public class TridentReplayData
    {
        public CellRelayActionType type;
        public RSPoint cellLocation = null;
        public int turnLeft = -1;
    }
    public class CellTrident:BattleCellObject
    {
        public static string ObjectID = "TRIDENT";
        public GameObject FX_1;
        public IEnumerator InitObject(BattleCell cell, BattleCard card) {
            currentCell = cell; 
            cell.Trident = this;
            base.ObjectID = ObjectID;
            //if current cell is type water -> use turn pB, else turn by pA
            // if(currentCell.Element == ElementType.Water) SetTurn(card.cardConfig.cardInfo.terrainShard.pB);
            // (Update 24/06/10) Triệu hồi Đinh ba tại ô Địa hình mục tiêu, có thời hạn tồn tại là (pA) lượt ((pB) lượt
            // nếu ô Địa hình là Đất).
            if(currentCell.Element == ElementType.Earth) SetTurn(card.cardConfig.cardInfo.terrainShard.pB);
            else  SetTurn(card.cardConfig.cardInfo.terrainShard.pA);
            base.CustomDestroyer = DestroyObject();
            Validate();
            
           StartCoroutine(Common.initEffectObject(FX_1,currentCell.transform,scale:card.isEnemyCard?null :new Vector3(-1f,1f,0f),fadeOutDuration:0.1f,delayDestroy:0.9f,layerName:currentCell.LayerName,sortingOrder:"4"));
 ;
            yield return new WaitForSeconds(0.8f);
           yield return base.InitObject(cell, card,ObjectID, card.isEnemyCard);
            
            
        }
        
        public new IEnumerator DestroyObject()
        {
            currentCell.Trident = null;
            yield return base.DestroyObject();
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
                RelayToClient(new TridentReplayData
                {
                    type = CellRelayActionType.Trigger,
                    cellLocation = currentCell.location,
                    turnLeft = TurnLeft
                });
            }

            Validate();
           
            yield return base.Trigger(OnOutOfTurn, forceOutOfTurn: forceOutOfTurn);
        }
        public void Validate()
        {
            Unlink(); 
            AffectedUnits = currentCell.GetSurroundingUnits().FindAll(u => u.Links.All(cell => cell.Trident == null));
            AffectedUnits.ForEach(item =>
            {
                Link(item);
            });
            currentCell?.game01?.ActionLogger.Info($"[{currentCell.location.ToString()}][{ObjectID}][VALIDATED] Applied to {string.Join(",", AffectedUnits.Select(u => u.UnitConfig.unitInfo.id).ToList())}");
        }
        //REPLAY RUNCTION
        public void RelayToClient(TridentReplayData data, Game01 gameController = null)
        {
            base.RelayToClient(JsonConvert.SerializeObject(data), gameController);
        }

        public IEnumerator Replay(
            TridentReplayData data,
            Game01 game01,
            IEnumerator OnOutOfTurn = null
        )
        {
            switch (data.type)
            {
                case CellRelayActionType.Trigger:
                {
                    Logger.Info("Trident/Replaying", "Trigger");
                    TurnLeft = data.turnLeft;
                    yield return Trigger(OnOutOfTurn, shouldRelay: false);
                    yield break;
                }
            }
        }
    }
}
/*Deploys a Trident on a Terrain tile, lasting *(pA)* turns (or *(pB)* turns on Water Terrain).
    Any healing received by a Hero adjacent to the Trident transforms into an equal amount of damage.
    Only one Trident can be summoned. If a Hero is near two Tridents, only the first one takes effect.*/