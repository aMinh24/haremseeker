using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using UnityEngine;

namespace Game
{
    
[Serializable]
public class CellWatchTowerRelayData {
    public CellRelayActionType type;
    public List<string> unitIds = null;
    public RSPoint? cellLocation = null;
    // public RSCheckDamageDie dmgData = null;
    public int turnLeft = -1;
}
public class CellWatchTower: BattleCellObject 
{
    public static string OBJECT_ID = "WATCH_TOWER";
    public GameObject AttackFx;

    
    public IEnumerator InitObject(
        BattleCell cell, 
        BattleCard card = null, 
        bool isEnemyProps = false,
        int customTurn = 1,
        int customDmgPerHit = 1)
    {
        yield return InitObject(
            cell, 
            card?.cardConfig?.cardInfo?.terrainShard?.pA ?? customTurn,
            card?.cardConfig?.cardInfo?.terrainShard?.pB ?? customDmgPerHit, 
            card?.isEnemyCard ?? isEnemyProps);
    }
    
    public IEnumerator InitObject(
        BattleCell cell, 
        int turn = 1, 
        int dmgPerHit = 1, 
        bool isEnemyProps = false
        ) {
        cell.WatchTower = this;
        currentCell = cell;
        SetTurn(turn);
        AttackDmg = dmgPerHit;
        base.ObjectID = OBJECT_ID;
        this.Validate();

        base.CustomDestroyer = DestroyObject();
        yield return base.InitObject(cell, null, OBJECT_ID, isEnemyProps);
    }
    
    public new IEnumerator DestroyObject()
    {
        Unlink(unit => { unit.CurrentCell.WatchTower = null; });
        yield return base.DestroyObject();
    }
    public void Validate()  
    {
        Unlink(unit => { unit.CurrentCell.WatchTower = null; });
        AffectedUnits = currentCell.GetSurroundingUnits();
        foreach (var affectedUnit in AffectedUnits)
        {
            Link(affectedUnit);
        }
        currentCell?.game01?.ActionLogger.Info($"[{currentCell.location.ToString()}][{OBJECT_ID}][VALIDATED] Aiming at {string.Join(",", AffectedUnits.Select(u => u.UnitConfig.unitInfo.id).ToList())}");
    }
    
    ///<summary>
    /// Kích hoạt đòn đánh tự động của Watch tower,
    /// cũng như tự động tính lượt cho Object
    /// </para> Tháp canh sẽ ném đá để gây sát thương (pB) DMG lên một Unit ĐỐI THỦ liền kề (ngẫu nhiên nếu có hơn 1 Unit đối thủ). 
    /// </para> *Nếu hết lượt, `OnOutOfTurn()` sẽ được gọi trước khi DestroyInGame object
    ///</summary>
    public IEnumerator Trigger(
        IEnumerator OnOutOfTurn = null,  
        bool shouldRelay = true,
        BattleUnit target = null, 
        RSCheckDamageDie dmgData= null,
        bool forceOutOfTurn = false
    )
    {
        if (forceOutOfTurn)
        {
            yield return base.Trigger(OnOutOfTurn, forceOutOfTurn: forceOutOfTurn);
            yield break;
        }
        
        if (shouldRelay) {
            var validUnits = AffectedUnits.FindAll(item => !item.IsDead && IsEnemyProps != item.isEnemy);
            target = validUnits.ElementAtOrDefault(Common.random.Next(0, validUnits.Count));
        }
        
        Logger.ConditionalInfo("Has target?", isTrue: target != null);
          if (shouldRelay) {
                RelayToClient(new CellWatchTowerRelayData {
                    type = CellRelayActionType.Trigger,
                    unitIds = target != null ? new List<string> {target.UniqueId} : new List<string> (),
                    // dmgData = dmgData,
                    cellLocation = currentCell.location,
                    turnLeft = TurnLeft
                });
            }
        if (target != null)
        {
            dmgData = target?.CalculateDamageToDie(AttackDmg, null);
           

            currentCell?.game01?.ActionLogger.Info($"[{currentCell.location.ToString()}][{OBJECT_ID}][TRIGGER] (target = {target.UnitConfig.unitInfo.id}, location = {target.CurrentCell.location.ToString()}, dmg = {AttackDmg})");
            StartCoroutine(currentCell.game01.ShakeCamera(1f));
            StartCoroutine(currentCell.ShowGameObjectFx(AttackFx));
            yield return new WaitForSeconds(1.7f);
            // Damage already have its own logger so
            // it should only run once on server side
            if (shouldRelay)
            {
                yield return target.Damage(
                    AttackDmg, 
                    null, 
                    customDamageData: dmgData, 
                    damageReason: DamageReason.FireBall);
            }
        }
        yield return base.Trigger(OnOutOfTurn, forceOutOfTurn: forceOutOfTurn);
    }
    
    public void RelayToClient(CellWatchTowerRelayData data, Game01 gameController = null ) {
        base.RelayToClient(JsonConvert.SerializeObject(data), gameController);
    }

    
    public IEnumerator Replay(
        CellWatchTowerRelayData data, 
        Game01 game01,
        IEnumerator OnOutOfTurn = null
    ) {
        Logger.Info("Replay", data.type.ToString());
        switch (data.type) {
            case CellRelayActionType.Trigger: {
                Logger.Info("WatchTower/Replaying", "Trigger"); 
                var targetId = data.unitIds.FirstOrDefault();
                TurnLeft = data.turnLeft;
                var target = game01.units.FirstOrDefault(item => item.UniqueId == targetId);
                yield return Trigger(OnOutOfTurn, shouldRelay: false, target: target);
                yield break;
            }
        }
    }
    public new void MoveToCell(BattleCell cell) {
        currentCell.WatchTower = null;
		base.MoveToCell(cell);
        cell.WatchTower = this;
        this.Validate();
    }
}
}