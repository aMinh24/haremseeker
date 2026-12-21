using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NaughtyAttributes;
using UnityEngine;

namespace Game
{
    public class UnitStackingFuryFX : UnitStackableStatusFx
    {
        private const string OBJECT_ID = "Fury";
        [SerializeField] private GameObject _prefab;
        [SerializeField, ReadOnly] private GameObject _initializedGO;
        private List<GameObject> _orbs = null;
        private const float FADE_DURATION = 0.25f;
        public const int MAX_ORB = 3;
        
        public override IEnumerator Init(BattleUnit holder, int turn = -1, StackableStatusData value = null, bool shouldRelay = true)
        {
            value ??= new StackableStatusData();
            yield return base.Init(holder, turn, value, shouldRelay);
            base.objectId = OBJECT_ID;
            base.stackableStatus = UnitStackableStatus.Fury;
            _initializedGO = Instantiate(_prefab, this.transform);
            Common.SetSortingLayer(_initializedGO, this.holder.layerName);
            yield return ToggleOrbs(GetOrbs(), false, false);
        }
        
        public override IEnumerator Trigger(bool shouldRelay = true)
        {
            yield return base.Trigger(shouldRelay);
            yield return ToggleOrbs(GetOrbs(), false);
        }

        /// <summary>
        /// Toggle orbs fade in/out animation
        /// </summary>
        /// <param name="orbs"></param>
        /// <param name="isShown"></param>
        /// <returns></returns>
        private IEnumerator ToggleOrbs(List<GameObject> orbs, bool isShown, bool shouldAnimate = true)
        {
            if (shouldAnimate)
            {
                foreach (var orb in orbs)
                {
                    StartCoroutine(Common.AnimateOpacityObject(orb,
                        isShown ? 0 : 1,
                        isShown ? 1 : 0, FADE_DURATION));
                }
                yield return new WaitForSeconds(0.5f);
            }
                
            foreach (var orb in orbs)
            {
                orb.SetActive(isShown);
            }
        }
        
        private List<GameObject> GetOrbs(bool isActive = true)
        {
            if (_orbs != null) return _orbs.FindAll(o => o.activeSelf == isActive);
            if (_initializedGO != null)
            {
                _orbs = new List<GameObject>();
                foreach (Transform child in _initializedGO.transform)
                {
                    _orbs.Add(child.gameObject);
                }

                return _orbs;
            }
            return null;
        }
        
        public override IEnumerator Validate()
        {
            yield return new WaitForEndOfFrame();
            _initializedGO.SetActive(true);
            var activeOrbs = GetOrbs();
            var inactiveOrbs = GetOrbs(false);
            var shouldToggleOn = StackingData.currentCount - activeOrbs.Count >= 0;
            if (shouldToggleOn)
                yield return ToggleOrbs(inactiveOrbs.GetRange(
                        0,
                        StackingData.currentCount - activeOrbs.Count)
                    .ToList(), true);
            else
                yield return ToggleOrbs(activeOrbs.GetRange(
                        0, 
                        Math.Abs(StackingData.currentCount - activeOrbs.Count))
                    .ToList(),false);
                
        }

        public override IEnumerator Remove(Action onRemoved = null)
        {
            if (_initializedGO == null) yield break;
            if (GetOrbs().Count > 0) yield return Common.AnimateOpacityObject(_initializedGO, 1, 0, FADE_DURATION);
            yield return base.Remove();

        }
    }
}