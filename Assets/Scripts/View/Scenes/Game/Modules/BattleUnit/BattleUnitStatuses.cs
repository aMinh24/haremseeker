using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NaughtyAttributes;
using UnityEngine;

namespace Game
{
    public partial

    class BattleUnit : MonoBehaviour
    {
        // public readonly Dictionary<StackableStatusType, StackableStatusData> StackableStatuses = new Dictionary<StackableStatusType, StackableStatusData>();
        public readonly Dictionary<UnitStackableStatus, UnitStackableStatusFx> StackableStatuses =
            new Dictionary<UnitStackableStatus, UnitStackableStatusFx>();

        public IEnumerator ApplyStackingFx2(
            UnitStackableStatus stackableStatus,
            StackableStatusData value = null)
        {
            if (StackableStatuses.ContainsKey(stackableStatus)) yield break;
            var fx = _stackableFxAssetGetter.GetPrefab((int)stackableStatus);
            if (fx == null) yield break;

            var fxGO = Instantiate(fx, this.transform);
            var controller = fxGO.GetComponent<UnitStackableStatusFx>();
            yield return controller.Init(this, value: value);
            StackableStatuses.Add(stackableStatus, controller);

            yield return null;
        }

        [Button()]
        public void AddToStackingFx2()
        {
            if (!StackableStatuses.Any()) return;
            StackableStatuses.First().Value.AddStackingValue();
            StartCoroutine(StackableStatuses.First().Value.Validate());
        }

        [Button]
        public void TriggerStackingFx2()
        {
            if (!StackableStatuses.Any()) return;
            StartCoroutine(StackableStatuses.First().Value.Trigger());
        }

        [Button()]
        public IEnumerator ClearStackingFx()
        {
            foreach (var unitStackableStatusFx in StackableStatuses)
            {
                StartCoroutine(unitStackableStatusFx.Value.Remove(() => Destroy(unitStackableStatusFx.Value)));
            }

            StackableStatuses.Clear();
            yield return null;
        }

        public IEnumerator ClearActionFx()
        {
            var actionFxObjects = _hangingActionFxObject.Values.ToList();
            foreach (var fxObject in actionFxObjects)
            {
                StartCoroutine(Common.AnimateOpacityObject(fxObject, 1, 0, 0.2f));
            }

            yield return new WaitForSeconds(0.2f);
            foreach (var fxObject in actionFxObjects)
            {
                Destroy(fxObject);
            }

            _hangingActionFxObject.Clear();
        }
    }
}