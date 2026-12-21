using System;
using System.Collections;
using System.Linq;
using Newtonsoft.Json;

namespace Game
{
    
[Serializable]
public class CellHellFetishRelayData
{
    public CellRelayActionType type;
    public RSPoint? cellLocation = null;
    public int turnLeft = -1;
}

public class CellHellFetish : BattleCellObject
{
    public static string OBJECT_ID = "HELL_FETISH";
    
    public IEnumerator InitObject(BattleCell cell, BattleCard card)
    {
        currentCell = cell;
        cell.HellFetish = this;
        base.ObjectID = OBJECT_ID;
        Validate();
        // Thời hạn tồn tại (pA) lượt, 
        // có thể kéo dài lên (pB) lượt nếu triệu hồi trên một ô địa hình Đất.
        SetTurn(
            cell.Element == ElementType.Earth
            ? card.cardConfig.cardInfo.terrainShard.pB
            : card.cardConfig.cardInfo.terrainShard.pA
        );
        base.CustomDestroyer = DestroyObject();
        yield return base.InitObject(cell, card, OBJECT_ID);
    }
    
    public new IEnumerator DestroyObject()
    {
        Unlink();
        yield return base.DestroyObject();
    }
    
    public IEnumerator Trigger(
        IEnumerator OnOutOfTurn = null,
        bool shouldRelay = true,
        bool forceOutOfTurn = false

    )
    {
        // var randomUnit = AffectedUnits[Common.random.Next(0, AffectedUnits.Count)];
        // yield return randomUnit.damageBegin(AttackDmg, null);
        
        if (forceOutOfTurn)
        {
            yield return base.Trigger(OnOutOfTurn, forceOutOfTurn: forceOutOfTurn);
            yield break;
        }

        if (shouldRelay)
        {
            RelayToClient(new CellHellFetishRelayData
            {
                type = CellRelayActionType.Trigger,
                cellLocation = currentCell.location,
                turnLeft = TurnLeft
            });
        }
        
        yield return base.Trigger(OnOutOfTurn, forceOutOfTurn: forceOutOfTurn);
    }
    public void RelayToClient(CellHellFetishRelayData data, Game01 gameController = null)
    {
        base.RelayToClient(JsonConvert.SerializeObject(data), gameController);
    }

    
    public void Validate()
    {
        Unlink(); 
        
        // Triệu hồi tượng quỷ tại ô Địa hình mục tiêu. 
        // Mọi Unit liền kề của tượng quỷ sẽ bị mất và sẽ không thể nhận bất cứ trạng thái buff hay debuff nào, đồng thời cũng không thể nhận bất cứ hiệu ứng có lợi hay bất lợi nào từ tất cả các ô Địa hình xung quanh. Thời hạn tồn tại (pA) lượt, có thể kéo dài lên (pB) lượt nếu triệu hồi trên một ô địa hình Đất. 
        // Không thể có hai Tượng quỷ cùng phe cùng tồn tại một lúc (không cho sử dụng Rune nếu không hợp lệ).
        // AffectedUnits = currentCell.GetSurroundingUnits().FindAll(u => u.Links.All(cell => cell.HellFetish == null));
        
        // (Update 24/6/10) Hell Fetish đứng ở phần sân bên nào, thì toàn bộ Unit của bên đó nhận effect của Hell Fetish.
        // Nếu triệu hồi vào một trong số 2 ô chính giữa sân đấu, thì hiệu ứng của Hell Fetish sẽ áp dụng cho cả hai phe.
        AffectedUnits.Clear();
        if (currentCell.location.X == 0)
        {
            AffectedUnits.AddRange(currentCell.game01.GetAllyUnits(true));
            AffectedUnits.AddRange(currentCell.game01.GetEnemyUnits(true));
        }else if (currentCell.location.X < 0)
        {
            AffectedUnits.AddRange(currentCell.game01.GetAllyUnits(true));
        }
        else
        {
            AffectedUnits.AddRange(currentCell.game01.GetEnemyUnits(true));
        }
        
        AffectedUnits.ForEach(item =>
        {
            if (!item.ElementProofFactorIdByLocation.ContainsKey(currentCell.location)) {
                item.ElementProofFactorIdByLocation.Add(currentCell.location, OBJECT_ID);
            }
            Link(item);
        });
        currentCell?.game01?.ActionLogger.Info($"[{currentCell.location.ToString()}][{OBJECT_ID}][VALIDATED] Applied to {string.Join(",", AffectedUnits.Select(u => u.UnitConfig.unitInfo.id).ToList())}");

    }
    public new void Unlink() {
        base.Unlink(unit => { unit.CurrentCell.HellFetish = null; unit.ElementProofFactorIdByLocation.ForceRemove(currentCell.location);});
        currentCell?.game01?.ActionLogger.Info($"[{currentCell.location.ToString()}][{OBJECT_ID}][UNLINKED]");
    }
    
    public IEnumerator Replay(
        CellHellFetishRelayData data, 
        Game01 game01,
        IEnumerator OnOutOfTurn = null
    ) {
        switch (data.type) {
            case CellRelayActionType.Trigger: {
                Logger.Info("HellFetish/Replaying", "Trigger"); 
                TurnLeft = data.turnLeft;
                yield return Trigger(OnOutOfTurn, shouldRelay: false);
                yield break;
            }
        }
    }

    
    public new void MoveToCell(BattleCell cell) {
        currentCell.HellFetish = null;
		base.MoveToCell(cell);
        cell.HellFetish = this;
        Validate();
    }

}
}