using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using NaughtyAttributes;
using Newtonsoft.Json;

namespace Game
{
    [Serializable]
    public class AntennaRelayData
    {
        public CellRelayActionType type;
        public RSPoint cellLocation = null;
        public int turnLeft = -1;
    }
    public class CellAntenna :BattleCellObject
    {
        public static string ObjectID = "ANTENNA";
        [SerializeField, ReadOnly] private int _valueRecover;
        
        public IEnumerator  InitObject(BattleCell cell, BattleCard card) {
            currentCell = cell; 
            cell.Antenna = this;
            base.ObjectID = ObjectID;
            
            SetTurn(card.cardConfig.cardInfo.terrainShard.pA);
            _valueRecover = card.cardConfig.cardInfo.terrainShard.pB;
            base.CustomDestroyer = DestroyObject();
            yield return base.InitObject(cell, card,ObjectID, card.isEnemyCard);
        }

        public new IEnumerator DestroyObject()
        {
            Unlink();
            currentCell.Antenna = null;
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
            /* 24/02/2024 Triệu hồi Cột Ăng-ten tại ô Địa hình mục tiêu, tồn tại (pA) lượt.
            Ở cuối giai đoạn Attack trong Action Phase mỗi lượt, Khi Cột còn tồn tại,
            TẤT CẢ Unit trên sân (không cần sát cạnh) mà có CÙNG hệ với ô Địa hình mà
            Cột cắm trên sẽ được hồi phục (pB) HP. Nếu có hai Ăng-ten cùng hệ cùng tồn tại,
            thì các Unit thuộc hệ đó chỉ được hồi máu từ Ăng-ten xuất hiện trước.*/
            Validate();
            if (shouldRelay)
            {
                var currentElement = currentCell.Element;
                var unitCanInteract = AffectedUnits.Where(unit =>!unit.IsDead);
                foreach (var unit in unitCanInteract)
                {
                    StartCoroutine(unit.Recover(_valueRecover));
                }
                
                RelayToClient(new AntennaRelayData()
                {
                    type = CellRelayActionType.Trigger,
                    cellLocation = currentCell.location,
                    turnLeft = TurnLeft
                });
            }
          
            yield return base.Trigger(OnOutOfTurn, forceOutOfTurn: forceOutOfTurn);
        }
        
        public void Validate()
        {
            Unlink(); 
            AffectedUnits = currentCell.game01.units.FindAll(u => u.Links.All(cell => cell.Antenna == null)&& u.Element == currentCell.Element);
            Debug.Log("khoa count AffectedUnits "+AffectedUnits.Count());
            AffectedUnits.ForEach(item =>
            {
                Link(item);
            });
            currentCell?.game01?.ActionLogger.Info($"[{currentCell.location.ToString()}][{ObjectID}][VALIDATED] Applied to {string.Join(",", AffectedUnits.Select(u => u.UnitConfig.unitInfo.id).ToList())}");
        }
        //REPLAY RUNCTION
        public void RelayToClient(AntennaRelayData data, Game01 gameController = null)
        {
            base.RelayToClient(JsonConvert.SerializeObject(data), gameController);
        }

        public IEnumerator Replay(
            AntennaRelayData data,
            Game01 game01,
            IEnumerator OnOutOfTurn = null
        )
        {
            switch (data.type)
            {
                case CellRelayActionType.Trigger:
                {
                    Logger.Info("Antenna/Replaying", "Trigger");
                    TurnLeft = data.turnLeft;
                    yield return Trigger(OnOutOfTurn, shouldRelay: false);
                    yield break;
                }
            }
        }

    }
}