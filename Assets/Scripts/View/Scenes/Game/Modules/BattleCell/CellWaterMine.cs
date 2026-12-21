using System;
using System.Collections;
using NaughtyAttributes;
using Newtonsoft.Json;
using UnityEngine;

namespace Game
{
    [Serializable]
    public class WaterMineRelayData
    {
        public CellRelayActionType type;
        public RSPoint cellLocation = null;
        public int turnLeft = -1;
    }

    public class CellWaterMine : BattleCellObject
    {
         public static string ObjectID = "WATER_MINE";
        [SerializeField, ReadOnly] private int _damageDefault;
        public GameObject FXwaterMine;

            

        public IEnumerator InitObject(BattleCell cell, BattleCard card)
        {
            currentCell = cell;
            cell.WaterMine = this;
            base.ObjectID = ObjectID;

            SetTurn(card.cardConfig.cardInfo.terrainShard.pA);
            base.CustomDestroyer = DestroyObject();
            if (cell.Element == ElementType.Water) _damageDefault = card.cardConfig.cardInfo.terrainShard.pC;
            else _damageDefault = card.cardConfig.cardInfo.terrainShard.pB;

            yield return base.InitObject(cell, card, ObjectID, card.isEnemyCard);
        }

        public new IEnumerator DestroyObject()
        {
            currentCell.WaterMine = null;
            yield return base.DestroyObject();
        }

        public IEnumerator Trigger(
            IEnumerator OnOutOfTurn = null,
            bool shouldRelay = true,
            bool forceOutOfTurn = false
        )
        {
            if (forceOutOfTurn)
            {
                yield return base.Trigger(OnOutOfTurn, forceOutOfTurn: forceOutOfTurn);
                yield break;
            }
            //29/02/2024  Đặt Bom nổ chậm lên ô Địa hình. Ở lượt thứ (pA) tính từ lượt hiện tại
            //     (lượt hiện tại ngay khi thả được tính là 1), bom nổ và gây (pB) DMG 
            //     cho tất cả các Unit liền kề xung quanh Bom. Nếu ô Địa hình là Nước,
            //     sát thương gây ra là (pC). Bom nổ vào giai đoạn Effect của Action Phase.
            //Instantiate(FXwaterMine, this.transform);
            if (TurnLeft <= 1)
            {
                StartCoroutine(Common.initEffectObject(FXwaterMine,this.transform,layerName:currentCell.LayerName,sortingOrder:"1"));
            }
            if (shouldRelay)
            {
               
                if (TurnLeft <= 1) //Guaranteed that turn of host and client < 1 
                {
                    var aroundUnits = currentCell.GetSurroundingUnits();
                    aroundUnits.ForEach(unit => { StartCoroutine(unit.Damage(_damageDefault, null)); });
                }
                
                RelayToClient(new WaterMineRelayData
                {
                    type = CellRelayActionType.Trigger,
                    cellLocation = currentCell.location,
                    turnLeft = TurnLeft
                }); 
            }

            yield return base.Trigger(OnOutOfTurn, forceOutOfTurn: forceOutOfTurn);
        }

        public void RelayToClient(WaterMineRelayData data, Game01 gameController = null)
        {
            base.RelayToClient(JsonConvert.SerializeObject(data), gameController);
        }

        public IEnumerator Replay(
            WaterMineRelayData data,
            Game01 game01,
            IEnumerator OnOutOfTurn = null
        )
        {
            switch (data.type)
            {
                case CellRelayActionType.Trigger:
                {
                    Logger.Info("WaterMine/Replaying", "Trigger");
                    TurnLeft = data.turnLeft;
                    yield return Trigger(OnOutOfTurn, shouldRelay: false);
                    yield break;
                }
                
            }
        }
    }
}