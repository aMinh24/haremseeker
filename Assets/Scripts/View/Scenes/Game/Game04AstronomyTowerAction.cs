using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

using UnityEngine;

namespace Game
{
    public partial

    class Game01
    {
        
        private List<RSPoint> _astronomyExcludedLocation = new List<RSPoint>();

        private void ShowAstronomyLightUpFx(bool shouldRelay = true)
        {
            if (shouldRelay) LogAstronomyLightUp();
            if (astronomyTowerEffect2 == null || astronomyTower == null) return;

            var obj = Common.duplicateObject(astronomyTowerEffect2);
            SoundManager.Instance?.PlaySfx(SfxClips.AstronomyLightUp);
            obj.transform.position = astronomyTower.transform.position;
            Common.SetSortingLayer(obj, "Popup");

            StartCoroutine(Helper.DelayCoroutine(3, () => { Destroy(obj); }));
        }


        private IEnumerator ProcessAstronomyTower()
        {
            ShowAstronomyLightUpFx();

            yield return Helper.Delay(0.25f);

            var freeCells = battleCells.FindAll(x => x.HasValidUnit || x.IsAvailable);
            var availableCells = freeCells.Where(x => !_astronomyExcludedLocation.Contains(x.location)).ToList();
            foreach (var cell in Common.GetSampleFromList(availableCells, 2))
            {

                StartCoroutine(ProcessAstronomyTowerOnCell(cell));
                yield return Helper.Delay(0.6f);

            }

            yield return Helper.Delay(0.25f);
        }


        private void ShowAstronomyLightDownFx(BattleCell cell, bool shouldRelay = true)
        {
            if (shouldRelay) LogAstronomyLightDown(cell);

            StartCoroutine(Common.initEffectObject(
                astronomyTowerEffect3,
                cell.transform,
                layerName: cell.LayerName.Replace("Cell", "Unit"),
                sortingOrder: "100", fadeInDuration: 0));
            SoundManager.Instance?.PlaySfx(SfxClips.AstronomyLightDown);
        }



        /// <summary>
        /// Trigger 1 trong các hành động của tháp thiên văn
        /// </para> - Gây sát thương cho 1 unit trên cell được chọn
        /// </para> - Hồi máu cho 1 unit trên cell được chọn
        /// </para> - Xoá buff/debuff cho 1 unit trên cell được chọn
        /// </para> - Biến đổi địa hình được chọn
        /// </summary>
        public IEnumerator ProcessAstronomyTowerOnCell(BattleCell cell, float delay = 0)
        {
            if (delay > 0) yield return Helper.Delay(delay);

            ShowAstronomyLightDownFx(cell);

            Logger.ConditionalInfo("ProcessAstronomyTowerOnCell", cell.Unit?.UnitConfig.unitInfo.id, cell.HasValidUnit);
            if (cell.HasValidUnit)
            {
                var action = Common.random.Next(3);
                var liveData = cell.Unit.LiveData();

                switch (action)
                {
                    case 0:
                    {
                        var value = Common.round(0.1f * liveData.MaxHP);
                        const DamageReason damageReason = DamageReason.Astronomy;
                        yield return Helper.Delay(0.3f);

                        yield return cell.Unit.Damage(value, null, damageReason);
                    }
                        break;
                    case 1:
                    {
                        var value = Common.round(0.2f * liveData.MaxHP);
                        yield return cell.Unit.Recover(value);
                    }
                        break;
                    case 2:
                        // yield return Helper.Delay(0.3f);
                        yield return cell.Unit.ClearDebuffs();
                        break;
                }
            }
            else
            {
                yield return Helper.Delay(0.4f);

                var availableCellInfos = Common.cellInfoData.cells.Where(x => x.id != cell.Info.id).ToList();
                var nextCellInfo = availableCellInfos[Common.random.Next(availableCellInfos.Count)];
                yield return TransformCell(cell, nextCellInfo.id);
            }
        }
    }
}