using System;
using System.Collections;
using System.Linq;
using Newtonsoft.Json;

namespace Game
{
    [Serializable]
public class CellFireDjinnRelayData {
    public CellRelayActionType type;
    public RSPoint? cellLocation = null;
    public int turnLeft = -1;
}

public class CellFireDjinn: BattleCellObject 
{
    public static string OBJECT_ID = "FIRE_DJINN";

    
    public IEnumerator InitObject(BattleCell cell, BattleCard card) {
        cell.FireDjinn = this;
        // Trong số những Unit sát cạnh ô triệu hồi này, Unit nào có chỉ số Base ATK cao nhất, 
        // thì tất cả những Unit còn lại cũng sẽ có được chỉ số Base ATK đó)
        currentCell = cell;
        base.ObjectID = OBJECT_ID;
        Validate();
        

        // Thời hạn tồn tại (pA) lượt, 
        // có thể kéo dài lên (pB) lượt nếu như đặt trên địa hình Lửa.
        SetTurn(
            cell.Element == ElementType.Fire
            ? card.cardConfig.cardInfo.terrainShard.pB
            : card.cardConfig.cardInfo.terrainShard.pA
        );
        base.CustomDestroyer = DestroyObject();
        yield return base.InitObject(cell, card, OBJECT_ID);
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
            RelayToClient(new CellFireDjinnRelayData {
                type = CellRelayActionType.Trigger,
                cellLocation = currentCell.location,
                turnLeft = TurnLeft
            });
        }
        yield return base.Trigger(OnOutOfTurn, forceOutOfTurn: forceOutOfTurn);
    }
    public void RelayToClient(CellFireDjinnRelayData data, Game01 gameController = null ) {
        base.RelayToClient(JsonConvert.SerializeObject(data), gameController);
    }
    
    public new IEnumerator DestroyObject()
    {
        Unlink();
        AffectedUnits.ForEach(item => {
            item.Links.Remove(currentCell);
            // Reset stat
            item.BonusStat.ForceRemove(BonusReason.FireDjinn);
        });
        currentCell.FireDjinn = null;
        yield return base.DestroyObject();
    }
    
    public void Validate() {
        Unlink();
        // Nếu một Unit đứng sát cạnh hai tượng thần Lửa, thì Unit đó chỉ được tính là gắn với tượng xuất hiện trước,
        // chứ không gắn với tượng xuất hiện sau.
        AffectedUnits = currentCell.GetSurroundingUnits()
            .FindAll(u => u.Links.All(cell => cell.FireDjinn == null));
        if (!AffectedUnits.Any()) return;
        var highestATK = AffectedUnits.Max(item => item.ATK);
        AffectedUnits.ForEach(item =>
        {
            Link(item);
            item.BonusStat.ForceAdd(BonusReason.FireDjinn, new UnitBonusStatData {
                type = BonusType.Set,
                Atk = highestATK,
                MaxHP = item.MaxHp,
                Spd = item.SPD
            });
            currentCell?.game01?.ActionLogger.Info($"[{currentCell.location.ToString()}][{OBJECT_ID}][VALIDATED] New stat: {item.UnitConfig.unitInfo.id} (ATK = {item.ATK} -> {highestATK}, MAX_HP = {item.HP} -> {item.MaxHp}, SPD = {item.SPD} -> {item.SPD})");
        });

    }
    
    public new void Unlink() {
        base.Unlink(unit =>
        {
            unit.CurrentCell.FireDjinn = null;
            unit.BonusStat.ForceRemove(BonusReason.FireDjinn);
        });
        currentCell?.game01?.ActionLogger.Info($"[{currentCell.location.ToString()}][{OBJECT_ID}][UNLINKED]");
    }
    
    public IEnumerator Replay(
        CellFireDjinnRelayData data, 
        Game01 game01,
        IEnumerator OnOutOfTurn = null
    ) {
        switch (data.type) {
            case CellRelayActionType.Trigger: {
                Logger.Info("FireDjinn/Replaying", "Trigger"); 
                TurnLeft = data.turnLeft;
                yield return Trigger(OnOutOfTurn, shouldRelay: false);
                yield break;
            }
        }
    }
    
    public new void MoveToCell(BattleCell cell)
    {
        currentCell.FireDjinn = null;
        
		base.MoveToCell(cell);
        cell.FireDjinn = this;
        Validate();
    }
}
}