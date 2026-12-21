using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using NaughtyAttributes;
using Newtonsoft.Json;
using System.Collections.Generic;

namespace Game
{
    [Serializable]
    public class DarkEffigyRelayData
    {
        public CellRelayActionType type;
        public RSPoint cellLocation = null;
        public int turnLeft = -1;
        public Dictionary<string, object> datarelay;
    }
    public class CellDarkEffigy :BattleCellObject
    {
        public bool Died = false;
        public TextAnimatorMgr textAnim;
        public static string ObjectID = "DARKEFFIGY";
        
        public IEnumerator  InitObject(BattleCell cell, BattleCard card) {
            currentCell = cell;
            if (card.isEnemyCard) 
            {
                var currentScale = textAnim.GetComponent<RectTransform>().localScale;
                textAnim.GetComponent<RectTransform>().localScale = new Vector3(-currentScale.x, currentScale.y, currentScale.z);
            }
            cell.DarkEffigy = this;
            base.ObjectID = ObjectID;
            int turn = cell.Element != ElementType.Wind ?
                card.cardConfig.cardInfo.terrainShard.pA :
                card.cardConfig.cardInfo.terrainShard.pB;
            SetTurn(turn);
            base.CustomDestroyer = DestroyObject();
            Validate();
            yield return base.InitObject(cell, card,ObjectID, card.isEnemyCard);
        }

        public new IEnumerator DestroyObject()
        {
            Unlink();
            currentCell.DarkEffigy = null;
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
            /* 29/11/2024 Triệu hồi hình nhân thế mạng tại ô Địa hình mục tiêu, tồn tại (pA) lượt ((pB) lượt nếu 
             * ô Địa hình là Gió). Khi có một Unit liền kề nhận sát thương khiến HP của Unit đó ≤ 0, thì thay vì 
             * chết, Unit đó sẽ được đặt HP = 1, và hình nhân thế mạng sẽ biến mất. Trong trường hợp có nhiều Unit 
             * liền kề cùng có HP ≤ 0, thì chọn cứu ngẫu nhiên một Unit.*/
            Validate();
            if (shouldRelay)
            {
               
                var currentElement = currentCell.Element;
                var unitCanInteract = AffectedUnits.Where(unit =>!unit.IsDead);

                
                RelayToClient(new DarkEffigyRelayData()
                {
                    type = CellRelayActionType.Trigger,
                    cellLocation = currentCell.location,
                    turnLeft = TurnLeft
                });
            }
          
            yield return base.Trigger(OnOutOfTurn, forceOutOfTurn: forceOutOfTurn);
        }
        
        public IEnumerator CoverUnitFromDeath(int damage, BattleUnit targetUnit, BattleUnit attackUnit, bool shouldRelay = true)
        {
            yield return DamageBegin(damage, targetUnit);

            if (shouldRelay)
            {
                RelayToClient(new DarkEffigyRelayData
                {
                    type = CellRelayActionType.Action,
                    cellLocation = currentCell.location,
                    turnLeft = TurnLeft,
                    datarelay = new Dictionary<string, object>()
                    {
                        { "dmg",damage },
                        {"target", targetUnit == null ? "" : targetUnit.UniqueId},
                        {"attacker", attackUnit == null ? "" : attackUnit.UniqueId}
                    }
                });

            }
            yield return DestroyObject();
        }

        public void Validate()
        {
            Unlink();
            AffectedUnits = currentCell.GetSurroundingUnits();
            AffectedUnits.ForEach(item =>
            {
                Link(item);
            });
            currentCell?.game01?.ActionLogger.Info($"[{currentCell.location.ToString()}][{ObjectID}][VALIDATED] Applied to {string.Join(",", AffectedUnits.Select(u => u.UnitConfig.unitInfo.id).ToList())}");
        }
        public IEnumerator DamageBegin(int damage, BattleUnit targetUnit)
        {
            var damageHP = Math.Abs(damage);
            StartCoroutine(ShowInfoText("-" + damageHP, isShaking: true, isNum: true, randomPosition: true));
            yield return currentCell.game01.Helper.Delay(1f);
        }
        [Button]
        public void TestShowText()
        {
            StartCoroutine(ShowInfoText("-" + 100, isShaking: true, isNum: true, randomPosition: true));
        }
        private IEnumerator ShowInfoText(string text, Color? color = null, bool randomPosition = false,
            float fontSize = 50, bool isShaking = true, bool isNum = false)
        {
            var offset = Vector3.zero;
            if (randomPosition)
            {
                offset = new Vector3(Common.random.Next(50) - Common.random.Next(50),
                    Common.random.Next(50) - Common.random.Next(50));
            }

            if (color.Equals(Color.green)) color = Common.hexColor("0AAB00");

            yield return textAnim.ShowText(text, fontSize, positionOffset: offset, isShaking: isShaking, isNum: isNum,
                color: color ?? Color.red);
        }
        //REPLAY RUNCTION
        public void RelayToClient(DarkEffigyRelayData data, Game01 gameController = null)
        {
            base.RelayToClient(JsonConvert.SerializeObject(data), gameController);
        }

        public IEnumerator Replay(
            DarkEffigyRelayData data,
            Game01 game01,
            IEnumerator OnOutOfTurn = null
        )
        {
            switch (data.type)
            {
                case CellRelayActionType.Trigger:
                {
                    Logger.Info("DarkEffigy/Replaying", "Trigger");
                    TurnLeft = data.turnLeft;
                    yield return Trigger(OnOutOfTurn, shouldRelay: false);
                    yield break;
                }
                case CellRelayActionType.Action:
                {
                    Logger.Info("DarkEffigy/Replaying", "Trigger actions");
                    TurnLeft = data.turnLeft;
                    Dictionary<string,object> dataRelay = (Dictionary<string, object>)data.datarelay;
                    int damage = 0;
                        if (dataRelay.TryGetValue("dmg", out object dmgObj))
                        {
                            if (dmgObj is int dmgInt)
                            {
                                damage = dmgInt;
                            }
                            else if (dmgObj is float dmgFloat)
                            {
                                damage = (int)dmgFloat;
                            }
                            else if (dmgObj is long dmgLong)
                            {
                                damage = (int)dmgLong; // Ép kiểu từ long sang int.  Lưu ý về khả năng mất dữ liệu nếu giá trị vượt quá giới hạn của int!
                            }
                            else if (dmgObj is string dmgString && int.TryParse(dmgString, out int dmgParsed))
                            {
                                damage = dmgParsed;
                            }
                            else
                            {
                                Debug.LogError($"Unexpected data type for 'dmg': {dmgObj.GetType()}");
                                damage = 0; // Giá trị mặc định
                            }
                        }

                    string idTarget = (string)dataRelay["target"];
                        BattleUnit target = AffectedUnits.AsEnumerable().Where(u => u.UniqueId == idTarget && !u.IsDead).FirstOrDefault();
                    string idAttacker = (string)dataRelay["attacker"];
                        BattleUnit attacker = game01.units.AsEnumerable().Where(u => u.UniqueId == idAttacker && !u.IsDead).FirstOrDefault();
                        yield return CoverUnitFromDeath(damage, target,attacker,false);
                    yield break;
                }
            }
        }

    }
}