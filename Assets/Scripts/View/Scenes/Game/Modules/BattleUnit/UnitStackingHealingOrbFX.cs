using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NaughtyAttributes;
using Spine.Unity;
using UnityEngine;

namespace Game
{
    public class UnitStackingHealingOrbFX : UnitStackableStatusFx
    {
        private const string OBJECT_ID = "HealingOrb";
        [SerializeField] private SkeletonDataAsset _spine;
        private readonly List<SpineAnimator> _showingSAs = new List<SpineAnimator>();
        public const int MAX_ORB = 3;
        private const float FADE_DURATION = 0.3f;

        public override IEnumerator Init(BattleUnit holder, int turn = -1, StackableStatusData value = null, bool shouldRelay = true)
        {
            base.objectId = OBJECT_ID;
            base.stackableStatus = UnitStackableStatus.HealingOrb;
            value ??= new StackableStatusData();
            value.maxCount = MAX_ORB;
            yield return base.Init(holder, turn, value, shouldRelay);
        }
        
        public override IEnumerator Trigger(bool shouldRelay = true)
        {
            yield return base.Trigger(shouldRelay);
            var currentOrbCount = StackingData.currentCount;
            
            InitSpine(animationName: $"light ball heal", shouldLoop: false);
            for (var i = 0; i < currentOrbCount; i++)
            {
                SetSpineAnimation(
                    orbIndex: i,
                    animationName: $"{(i + 1)} ball heal", shouldLoop: false);
            }

            yield return new WaitForSeconds(1f);
            CleanUpSpines();
        }

        private void CleanUpSpines()
        {
            foreach (var sa in _showingSAs)
            {
                Destroy(sa.skeletonAnimation.gameObject);
            }
            _showingSAs.Clear();
        }

        private void InitSpine(
            string animationName = null,
            bool shouldLoop = true)
        {
            var skeletonDA = _spine;
            var animator = new SpineAnimator(skeletonDA, this.transform);
            animator.setupDefault(shouldLoop, animationName);
            StartCoroutine(Common.AnimateOpacityObject(animator.skeletonAnimation.gameObject, 0, 1, 0.3f));
            animator.SetLayerSortingOrder(holder.layerName.Replace("Unit", "Rune"), 2);

            _showingSAs.Add(animator);
        }
        
        private void SetSpineAnimation( 
            int orbIndex = 0,
            string animationName = null,
            bool shouldLoop = true)
        {

            var showingSA = _showingSAs.ElementAtOrDefault(orbIndex);
            if (showingSA == null) return;

            if (string.IsNullOrEmpty(animationName)) return;
            showingSA.SetAnimation(animationName, shouldLoop);
        }

        public override IEnumerator Validate()
        {
            var spineInitilized = false;
            for (var i = 0; i < StackingData.currentCount - _showingSAs.Count; i++)
            {
                spineInitilized = true;
                InitSpine($"{StackingData.currentCount + i} idle");
            }

            if (!spineInitilized) yield break;
            yield return new WaitForSeconds(0.5f);
        }

        public override IEnumerator Remove(Action onRemoved = null)
        {
            if (_showingSAs.Count < 1) yield break;
            foreach (var showingSA in _showingSAs)
            {
                StartCoroutine(Common.AnimateOpacityObject(showingSA.skeletonAnimation.gameObject, 1, 0, FADE_DURATION));
            }

            yield return new WaitForSeconds(FADE_DURATION);
            yield return base.Remove();
        }
    }
}