using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Game
{
    public class CellWolfTotem : MonoBehaviour
    {
        public GameObject wolfTotemPrefab;
        [HideInInspector] public bool IsEnemyProps;
        private GameObject _initGameObject = null;
        public string ObjectID = "WOLF_TOTEM";
        private TerrainShard _data;

        public BattleCell currentCell { get; private set; }
        public int block { get; private set; }
        private List<BattleUnit> _targets = new List<BattleUnit>();

        [Obsolete]
        public IEnumerator InitWolfTotem(BattleCell cell, BattleCard card)
        {

            currentCell = cell;
            currentCell?.game01?.ActionLogger.Info($"[{currentCell.location.ToString()}][WOLF TOTEM][INIT]");
            IsEnemyProps = card.isEnemyCard;
            currentCell.WolfTotem = this;
            transform.SetParent(currentCell.transform);
            transform.localPosition = Vector3.zero;
            _data = card.cardConfig.cardInfo.terrainShard;

            this.Validate();
            yield return ShowObject(true);
        }

        [Obsolete]
        public IEnumerator ShowObject(bool isShow, bool shouldDestroyGO = true)
        {
            if (!isShow && _initGameObject != null)
            {
                yield return Common.AnimateOpacityObject(_initGameObject, 1, 0, 0.5f, 0.2f);
                if (shouldDestroyGO) Destroy(_initGameObject);
                yield break;
            }

            var obj = _initGameObject ?? Common.duplicateObject(wolfTotemPrefab, null, currentCell.transform);
            _initGameObject = obj;
            _initGameObject.name = this.ObjectID;
            Common.setSortingLayerOffset(_initGameObject, currentCell.LayerName, 3);
            yield return Common.AnimateOpacityObject(_initGameObject, 0, 1, 0.5f, 0.2f);

        }

        [Obsolete]
        public IEnumerator DestroyWolfTotem()
        {
            Unlink();
            yield return ShowObject(false);
            currentCell.WolfTotem = null;
            currentCell = null;
            Destroy(_initGameObject);
            currentCell?.game01?.ActionLogger.Info($"[{currentCell.location.ToString()}][WOLF TOTEM][DESTROYED]");
        }

        public void Unlink()
        {
            _targets.ForEach(item =>
            {
                if (item == null || item.IsDead) return;
                var removableIndex = item.Links.FindIndex(cell => cell.location == currentCell.location);
                if (removableIndex < 0) return;
                item.Links.RemoveAt(removableIndex);
            });
            _targets.Clear();
        }

        public void Link(BattleUnit unit)
        {
            if (unit.Links.Any(linkedCell => currentCell.location == linkedCell.location)) return;
            unit.Links.Add(currentCell);
            currentCell.game01?.ActionLogger.Info(
                $"[{currentCell.location.ToString()}][{ObjectID}][LINKED] ~ {unit.UnitConfig.unitInfo.id}");

        }

        public void Validate()
        {
            Unlink();

            _targets = currentCell.GetSurroundingUnits().FindAll(u => u.Links.All(cell => cell.WolfTotem == null));
            _targets.ForEach(item => { Link(item); });
            var unitCount = _targets.Count;
            var oneBlock = currentCell.Element == ElementType.Earth ? _data.pB : _data.pA;

            block = unitCount * oneBlock;
            currentCell?.game01?.ActionLogger.Info(
                $"[{currentCell.location.ToString()}][WOLF TOTEM][VALIDATED] (block = {block})");

        }

        public void MoveToCell(BattleCell cell)
        {
            currentCell?.game01?.ActionLogger.Info(
                $"[{currentCell.location.ToString()}][WOLF TOTEM][MOVE] {currentCell?.location.ToString()} -> {cell.location.ToString()}");
            cell.WolfTotem = this;
            this.Validate();
            currentCell = cell;
            if (currentCell == null) return;
            if (_initGameObject == null) return;
            _initGameObject.transform.position = currentCell.transform.position;
        }
    }
}