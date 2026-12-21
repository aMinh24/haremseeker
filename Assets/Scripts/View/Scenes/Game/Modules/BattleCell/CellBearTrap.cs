using System;
using System.Collections;
using System.Linq;
using NaughtyAttributes;
using Newtonsoft.Json;
using Spine.Unity;
using UnityEngine;

namespace Game
{
    [Serializable]
    public class BearTrapReplayData
    {
        public CellRelayActionType type;
        public RSPoint cellLocation = null;
         public int turnLeft = -1;
    }
    public class CellBearTrap:BattleCellObject
    {
        public static string ObjectID = "BEAR_TRAP";
        [SerializeField, ReadOnly] private int _damageDefault;
        public bool IsUsing;
        public IEnumerator InitObject(BattleCell cell, BattleCard card) {
            currentCell = cell; 
            cell.BearTrap = this;
            base.ObjectID = ObjectID;

            base.CustomDestroyer = DestroyObject();
            SetTurn(card.cardConfig.cardInfo.terrainShard.pB);
  
            _damageDefault = card.cardConfig.cardInfo.terrainShard.pA;
            yield return base.InitObject(cell, card,ObjectID, card.isEnemyCard);
        }
        public new IEnumerator DestroyObject()
        {
            currentCell.BearTrap = null;
            yield return base.DestroyObject();
        }
        public IEnumerator Trigger(
            IEnumerator OnOutOfTurn = null, 
            bool shouldRelay=  true, 
            bool forceOutOfTurn = false
           
        ) {
           
            if (forceOutOfTurn )
            {
                yield return base.Trigger(OnOutOfTurn, forceOutOfTurn: forceOutOfTurn);
                yield break;
            }
            /* 24/02/2024 Position the Trap on a Terrain tile.
                When a Hero adjacent to the Trap is healed or buffed,
            the Trap activates, dealing *(pA)* damage to nearby Heroes.*/
            
            /* 07/05/2024 Place a trap lasting *(pB)* turns, that during which stays unactive until
             a nearby Hero is healed or buffed. Once triggered, it deals *(pA)* DMG to nearby Heroes.*/
            
            //switch animation -> attack of totem
            /*ReturnInitObject().GetComponentInChildren<SkeletonAnimation>().state.SetAnimation(0,"attack", false);
            yield return new WaitForSeconds(0.8f);*/
 
            if (shouldRelay)
            {
                /*foreach (var unit in currentCell.GetSurroundingUnits())
                {
                    StartCoroutine(unit.Damage(_damageDefault, null));
                }*/
                RelayToClient(new BearTrapReplayData
                {
                    type = CellRelayActionType.Trigger,
                    cellLocation = currentCell.location,
                    turnLeft = TurnLeft
                });
            }
          //  yield return DestroyObject();
          yield return base.Trigger(OnOutOfTurn, forceOutOfTurn: forceOutOfTurn);
        }

       
        public IEnumerator ActionTrap(bool shouldRelay=true)
        {
            
            if(IsUsing) yield break;
            IsUsing = true;
            ReturnInitObject().GetComponentInChildren<SkeletonAnimation>().state.SetAnimation(0,"attack", false);
            yield return new WaitForSeconds(0.5f);
            foreach (var unit in currentCell.GetSurroundingUnits())
            {
                if(shouldRelay){StartCoroutine(unit.Damage(_damageDefault, null));}
                
            }
            
            if (shouldRelay)
            { 
                RelayToClient(new BearTrapReplayData
                {
                    type = CellRelayActionType.Action,
                    cellLocation = currentCell.location,
                    turnLeft = TurnLeft
                });
                
            }
           
            
            
            yield return DestroyObject();
        }
        
        //REPLAY FUNCTION
        public void RelayToClient(BearTrapReplayData data, Game01 gameController = null)
        {
            base.RelayToClient(JsonConvert.SerializeObject(data), gameController);
        }

        public IEnumerator Replay(//replay - turn
            BearTrapReplayData data,
            Game01 game01,
            IEnumerator OnOutOfTurn = null
        )
        {
            switch (data.type)
            {
                case CellRelayActionType.Trigger:
                {
                    Logger.Info("BearTrap/Replaying", "Trigger turn");
                    TurnLeft = data.turnLeft;
                    yield return Trigger(OnOutOfTurn, shouldRelay: false);
                    yield break;
                }
                case CellRelayActionType.Action:
                {
                    Logger.Info("BearTrap/Replaying", "Trigger actions");
                    TurnLeft = data.turnLeft;
                    yield return ActionTrap(false);
                    yield break;
                }
            }
        }
        
   
    }
}
