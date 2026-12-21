using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using UnityEngine;

namespace Game
{
    
[Serializable]
public class CellVoodooDollRelayData {
    public CellRelayActionType type;
    public RSPoint? cellLocation = null;
    public int turnLeft = -1;
}

public class CellVoodooDoll: BattleCellObject 
{
    public static string OBJECT_ID = "VOODOO_DOLL";

    
    public IEnumerator InitObject(BattleCell cell, BattleCard card) {
        
        currentCell = cell;
        cell.VoodooDoll = this;
        base.ObjectID = OBJECT_ID;
        Validate();
        // Thời hạn tồn tại (pA) lượt, 
        // có thể kéo dài lên (pB) lượt nếu triệu hồi trên một ô địa hình Nước.
        SetTurn(
            cell.Element == ElementType.Water
            ? card.cardConfig.cardInfo.terrainShard.pB
            : card.cardConfig.cardInfo.terrainShard.pA
        );
        base.CustomDestroyer = DestroyObject();
        yield return base.InitObject(cell, card, OBJECT_ID);
    }
    
    public new IEnumerator DestroyObject()
    {
        Unlink();
        currentCell.VoodooDoll = null;
        yield return base.DestroyObject();
    }
    
    public void Validate() {
        Unlink();
        AffectedUnits = currentCell.GetSurroundingUnits();
        AffectedUnits.ForEach(item => {
            Link(item);
        });
        currentCell?.game01?.ActionLogger.Info($"[{currentCell.location.ToString()}][{OBJECT_ID}][VALIDATED] Applied to {string.Join(",", AffectedUnits.Select(u => u.UnitConfig.unitInfo.id).ToList())}");
    }
    ///<summary>
    /// Mọi sát thương hay hồi máu gây lên bất cứ Unit nào trong số các Unit này đều sẽ gây lên tương tự cho tất cả các Unit còn lại. 
    /// Mọi hiệu ứng (Buff hay Debuff) gây lên bất cứ Unit nào cũng sẽ gây lên mọi Unit còn lại.
    ///</summary>
    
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
            RelayToClient(new CellVoodooDollRelayData {
                type = CellRelayActionType.Trigger,
                cellLocation = currentCell.location,
                turnLeft = TurnLeft
            });
        }
        yield return base.Trigger(OnOutOfTurn, forceOutOfTurn: forceOutOfTurn);
    }
    
      public void Unlink() {
          base.Unlink(unit =>{unit.CurrentCell.VoodooDoll = null;});
          currentCell?.game01?.ActionLogger.Info($"[{currentCell.location.ToString()}][{OBJECT_ID}][UNLINKED]");
      }
      
    public void RelayToClient(CellVoodooDollRelayData data, Game01 gameController = null ) {
        base.RelayToClient(JsonConvert.SerializeObject(data), gameController);
    }
    
    ///<summary>
    /// <para/> Rải action cho tất cả các unit nằm trong phạm vi vật nguyền, 
    /// <para/> Giá trị rải sẽ được chia đều theo số lượng vật chủ (totalSpreadValue / AffectedUnits.Count)
    ///</summary>
    public IEnumerator Spread(
        BattleUnit mainUnit, 
        float totalSpreadingValue = 0f,
        Func<BattleUnit, float, IEnumerator> spreadingAction = null,
        bool skipMainUnit = false, 
        float delay = 0.2f
    ) {
        if (spreadingAction == null) yield break;
        ProcessFx();
        var unitById = new Dictionary<string, BattleUnit>();
        var validUnits = AffectedUnits.FindAll(u => !u.IsDead);
        var spreadingValue = GetSpreadValue(mainUnit, totalSpreadingValue);
        validUnits.ForEach(u =>
        {
            if (u.UniqueId == mainUnit.UniqueId) return;
            unitById.ForceAdd(u.UniqueId, u);
        });

        currentCell?.game01?.ActionLogger.Info($"[{currentCell.location.ToString()}][{OBJECT_ID}][SPREAD]  {totalSpreadingValue} / {validUnits.Count} = {spreadingValue} | From {mainUnit.UnitConfig.unitInfo.id} to {string.Join(",", unitById.Values.Select(u => u.UnitConfig.unitInfo.id).ToList())}");
        // Always trigger main unit first
        if (!skipMainUnit) {
            yield return spreadingAction(mainUnit, spreadingValue);
        }
        yield return new WaitForSeconds(delay);
        foreach (var u in unitById.Values.ToList())
        {
            yield return spreadingAction(u, spreadingValue);
            yield return new WaitForSeconds(delay);
        }
    }
    
    private void ProcessFx(bool shouldRelay = true)
    {
        GameObject prefabFX = GameResources.Instance.GetFxPrefab(GameResourceFx.Voodoo);
        StartCoroutine(currentCell.ShowGameObjectFx(prefabFX));
        if (shouldRelay)
        { 
            RelayToClient(new CellVoodooDollRelayData()
            {
                type = CellRelayActionType.Action,
                cellLocation = currentCell.location,
                turnLeft = TurnLeft
            });
        }
    }
    public int GetSpreadValue(BattleUnit unit, float totalSpreadingValue = 0f) {
        var validUnits = AffectedUnits.FindAll(u => !u.IsDead);
        return Common.round(totalSpreadingValue * 1f/ validUnits.Count);
    }
    
    public IEnumerator Replay(
        CellVoodooDollRelayData data, 
        Game01 game01,
        IEnumerator OnOutOfTurn = null
    ) {
        switch (data.type) {
            case CellRelayActionType.Trigger: {
                Logger.Info("VoodooDoll/Replaying", "Trigger"); 
                TurnLeft = data.turnLeft;
                yield return Trigger(OnOutOfTurn, shouldRelay: false);
                yield break;
            }
            case CellRelayActionType.Action:
            {
                Logger.Info("Voodooo Doll/Replaying", "Trigger actions");
                TurnLeft = data.turnLeft;
                ProcessFx(false);
                yield break;
            }
        }
    }

    
    public new void MoveToCell(BattleCell cell)
    {
        currentCell.VoodooDoll = null;
		base.MoveToCell(cell);
        cell.VoodooDoll = this;
        Validate();

    }

}
}