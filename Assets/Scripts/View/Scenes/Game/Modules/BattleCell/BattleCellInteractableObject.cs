using System.Collections;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Serialization;

namespace Game
{
public abstract class BattleCellObject: MonoBehaviour, IBattleCellObject  {
    public string ObjectID { get; protected set; }
    [FormerlySerializedAs("IsEnemy")] public bool IsEnemyProps = false;
    public GameObject ObjectPrefab;
    private GameObject _initGameObject = null;
    protected BattleCell currentCell = null;
    protected List<BattleUnit> AffectedUnits = new List<BattleUnit>();
    protected int TurnLeft = -1;
    protected IEnumerator CustomDestroyer = null;
    public bool HasEnoughTurn => TurnLeft > 0;
    protected int AttackDmg = 1;

    public GameObject ReturnInitObject()
    {
        return _initGameObject;
    }
    public void AddTurn(int amount = 1)
    {
        if (amount == 0) return;
        currentCell?.game01?.ActionLogger.Info($"[{currentCell.location.ToString()}][{ObjectID}][AddTurn] (turn = {TurnLeft} -> {TurnLeft + amount})");
        TurnLeft+=amount;
    }
    public void ConsumeTurn(int amount = 1)
    {
        if (amount == 0) return;
        currentCell?.game01?.ActionLogger.Info($"[{currentCell.location.ToString()}][{ObjectID}][ConsumeTurn] (turn = {TurnLeft} -> {TurnLeft - amount})");
        TurnLeft-=amount;
    }
    
    public IEnumerator DestroyObject()
    {
        yield return ShowObject(false);
        currentCell = null;
        Destroy(_initGameObject);
        currentCell?.game01?.ActionLogger.Info($"[{currentCell.location.ToString()}][{ObjectID}][DestroyObject]");
    }
    
    public IEnumerator InitObject(BattleCell cell, BattleCard card, string objectId, bool isEnemyProps = false)
    {
        IsEnemyProps = (card?.isEnemyCard ?? false) || isEnemyProps;
        ObjectID = objectId;
        currentCell = cell;
        if (!IsEnemyProps) {
            // Flip
            transform.localScale = transform.localScale * new Vector2(-1, 1);
        }
        transform.SetParent(currentCell.transform);
        transform.localPosition = Vector3.zero;

        var additionalTurn = (int) currentCell.game01.GetBuffFloatValue(WaveDefenseBuff.AddAllTotem1TurnAlive);
        currentCell?.game01?.ActionLogger.Info($"[{currentCell.location.ToString()}][{ObjectID}][InitObject] (turn = {TurnLeft}, additionalTurn = {additionalTurn})");
        AddTurn(additionalTurn);

        yield return ShowObject(true);
    }

    public void SetTurn(int amount = 1)
    {
        TurnLeft=amount;
    }

    public IEnumerator ShowObject(bool isShow, bool shouldDestroyGO = true)
    {
        if (!isShow && _initGameObject != null)
        {
            yield return Common.AnimateOpacityObject(_initGameObject, 1, 0, 0.5f, 0.2f);
            if (shouldDestroyGO) Destroy(_initGameObject);
            yield break;
        }
        var obj = _initGameObject ?? Common.duplicateObject(ObjectPrefab, null, currentCell.transform);
        _initGameObject = obj;
        _initGameObject.name = this.ObjectID;
        _initGameObject.transform.Rotate(new Vector3(
            0, IsEnemyProps ? 0 : 180, 0));
        Common.setSortingLayerOffset(_initGameObject, currentCell.LayerName, 3);
        yield return Common.AnimateOpacityObject(_initGameObject, 0, 1, 0.5f, 0.2f);

    }
    
    public IEnumerator Trigger(IEnumerator OnOutOfTurn = null, bool forceOutOfTurn = false) {
        // Trigger only if turn count is set!
        // (Some runes have unlimited turns (-1))
        if (CanContinueAfterConsumeTurn() && !forceOutOfTurn ) yield break;
 
        yield return OnOutOfTurn;
        currentCell?.game01?.ActionLogger.Info($"[{currentCell.location.ToString()}][{ObjectID}][OUT_OF_TURN] (turn = {TurnLeft}, forced = {forceOutOfTurn})");

        if (CustomDestroyer != null) yield return CustomDestroyer;
        else
        {
            Unlink();
          
            yield return DestroyObject();
        }
    }
    ///<summary>
    /// Tính toán trả về kết quả sau khi consume turn
    /// </para> - true nếu số turn còn lại có thể sử dụng về sau 
    /// </para> - false nếu hết turn
    ///</summary>
    private bool CanContinueAfterConsumeTurn () {   
        if (TurnLeft == -1) return true;
        
        ConsumeTurn();
        return TurnLeft > 0;
    }

    protected void RelayToClient(string data, Game01 gameController = null) {
        if (gameController == null) {
            gameController = currentCell.game01;
        } 
        currentCell.game01.LogCellObjectAction(ObjectID, data);
    }
    

    protected void MoveToCell(BattleCell cell) {
        currentCell?.game01?.ActionLogger.Info($"[{currentCell.location.ToString()}][{ObjectID}][MoveToCell] -> {cell.location.ToString()}");

        currentCell = cell;
        if (_initGameObject == null) return;
        _initGameObject.transform.position = currentCell.transform.position;
    }

    protected void Link(BattleUnit unit)
    {
        if (unit.Links.Any(linkedCell => currentCell.location == linkedCell.location)) return;
        unit.Links.Add(currentCell);
        currentCell.game01?.ActionLogger.Info($"[{currentCell.location.ToString()}][{ObjectID}][LINKED] ~ {unit.UnitConfig.unitInfo.id}");
    }
    
    protected void Unlink(Action<BattleUnit> onBeforeUnlink = null) {
        AffectedUnits.ForEach(item =>
        {
            if (item == null || item.IsDead) return;
            var removableIndex = item.Links.FindIndex(cell => cell.location == currentCell.location);
            if (removableIndex < 0) return; 
            onBeforeUnlink?.Invoke(item);
            item.Links.RemoveAt(removableIndex);
        });
        AffectedUnits.Clear();
    }
}
}

