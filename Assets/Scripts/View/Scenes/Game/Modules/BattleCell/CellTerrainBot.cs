using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using NaughtyAttributes;
using Newtonsoft.Json;

namespace Game
{
    [Serializable]
    public class TerrainBotRelayData
    {
        public CellRelayActionType type;
        public RSPoint cellLocation = null;
        public int turnLeft = -1;
    }
    public class CellTerrainBot :BattleCellObject
    {
        public static string ObjectID = "TERRAINBOT";
        [SerializeField, ReadOnly] private int _maxCountTerrain;
        
        public IEnumerator  InitObject(BattleCell cell, BattleCard card) {
            currentCell = cell; 
            cell.TerrainBot = this;
            base.ObjectID = ObjectID;
            
            SetTurn(card.cardConfig.cardInfo.terrainShard.pA);
            _maxCountTerrain = card.cardConfig.cardInfo.terrainShard.pB;
            base.CustomDestroyer = DestroyObject();
            yield return base.InitObject(cell, card,ObjectID, card.isEnemyCard);
        }

        public new IEnumerator DestroyObject()
        {
            currentCell.TerrainBot = null;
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
            /* 27/11/2024: Triệu hồi Người máy tại ô Địa hình mục tiêu, tồn tại (pA) lượt. Ở cuối giai đoạn Attack trong Action Phase mỗi lượt, Khi Người máy còn tồn tại, biến đổi tối đa (pB) ô Địa hình trái hệ liền kề thành ô Địa hình giống hệt như ô Địa hình của Người máy (hệ & level). Không thể tồn tại hai Người máy cùng phe cùng một lúc trên sân đấu. Nếu có hai Người máy ở hai phe, thì Người máy nào được triệu hồi trước thì Người máy đó thực hiện biến đổi Địa hình trước.*/
            if (shouldRelay)
            {               
                var currentElement = currentCell.Element;
                var currentLevel = currentCell.Info.level;
                var surroundCell = currentCell.GetSurroundingCells().Where(c=>(c.Info.element!=currentElement || c.Info.level!=currentLevel)&& !c.HasValidUnit && !c.HasValidUnitNotSubUnit && !c.HasSpawnedObject);
                // Random số lượng cell tối đa bằng _maxCountTerrain
                var cellsToTransform = surroundCell
                    .OrderBy(x => UnityEngine.Random.value)
                    .Take(_maxCountTerrain)
                    .ToList();

                foreach (var cell in cellsToTransform)
                {
                    cell.Transform(currentElement, currentLevel);
                }
                // ... existing code ...
                RelayToClient(new TerrainBotRelayData()
                {
                    type = CellRelayActionType.Trigger,
                    cellLocation = currentCell.location,
                    turnLeft = TurnLeft
                });
            }
          
            yield return base.Trigger(OnOutOfTurn, forceOutOfTurn: forceOutOfTurn);
        }
        //REPLAY RUNCTION
        public void RelayToClient(TerrainBotRelayData data, Game01 gameController = null)
        {
            base.RelayToClient(JsonConvert.SerializeObject(data), gameController);
        }

        public IEnumerator Replay(
            TerrainBotRelayData data,
            Game01 game01,
            IEnumerator OnOutOfTurn = null
        )
        {
            switch (data.type)
            {
                case CellRelayActionType.Trigger:
                {
                    Logger.Info("TerrainBot/Replaying", "Trigger");
                    TurnLeft = data.turnLeft;
                    yield return Trigger(OnOutOfTurn, shouldRelay: false);
                    yield break;
                }
            }
        }

    }
}