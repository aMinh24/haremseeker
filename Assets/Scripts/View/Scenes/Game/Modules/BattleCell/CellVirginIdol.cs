using System;
using System.Collections;
using Newtonsoft.Json;

namespace Game
{
    
    [Serializable]
    public class CellVirginIdolData {
        public CellRelayActionType type;
        public RSPoint cellLocation = null;
        public int turnLeft = -1;
    }
    public class CellVirginIdol: BattleCellObject 
    {
        public static string OBJECT_ID = "VIRGIN_IDOL";
    
        public IEnumerator InitObject(BattleCell cell, BattleCard card = null, 
            int customTurn = 1, 
            bool isEnemyProps = false) {
            cell.VirginIdol = this;
            SetTurn(card?.cardConfig?.cardInfo?.terrainShard?.pA ?? customTurn);
            base.ObjectID = OBJECT_ID;
            base.CustomDestroyer = DestroyObject();
            yield return base.InitObject(cell, card, OBJECT_ID, isEnemyProps);
        }
    
        public new IEnumerator DestroyObject()
        {
           
            base.Unlink((unit) => { unit.CurrentCell.VirginIdol = null;});
            yield return base.DestroyObject();
        }
        public IEnumerator Trigger(
            IEnumerator OnOutOfTurn = null, 
            bool shouldRelay=  true, 
            bool forceOutOfTurn = false

        ) {
            // var randomUnit = AffectedUnits[Common.random.Next(0, AffectedUnits.Count)];
            // yield return randomUnit.damageBegin(AttackDmg, null);
            if (forceOutOfTurn)
            {
                yield return base.Trigger(OnOutOfTurn, forceOutOfTurn: forceOutOfTurn);
                yield break;
            }

            if (shouldRelay) {
                RelayToClient(new CellVirginIdolData {
                    type = CellRelayActionType.Trigger,
                    cellLocation = currentCell.location,
                    turnLeft = TurnLeft
                });
            }
            yield return base.Trigger(OnOutOfTurn, forceOutOfTurn: forceOutOfTurn);
        }
        public new void MoveToCell(BattleCell cell) {
            currentCell.VirginIdol = null;
            base.MoveToCell(cell);
            cell.VirginIdol = this;
        }
        public void RelayToClient(CellVirginIdolData data, Game01 gameController = null ) {
            base.RelayToClient(JsonConvert.SerializeObject(data), gameController);
        }
        public IEnumerator Replay(
            CellVirginIdolData data, 
            Game01 game01,
            IEnumerator OnOutOfTurn = null
        ) {
            switch (data.type) {
                case CellRelayActionType.Trigger: {
                    Logger.Info("VirginIdol/Replaying", "Trigger"); 
                    TurnLeft = data.turnLeft;
                    yield return Trigger(OnOutOfTurn, shouldRelay: false);
                    yield break;
                }
            }
        }
    }
}