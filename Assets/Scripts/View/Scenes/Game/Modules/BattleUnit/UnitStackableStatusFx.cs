using System;
using System.Collections;
using NaughtyAttributes;
using UnityEngine;

namespace Game
{
    public class UnitStackableStatusFx : MonoBehaviour, IBattleUnitStatusFx<StackableStatusData>
    {
        [SerializeField, ReadOnly] protected string objectId;
        protected UnitStackableStatus stackableStatus;
        public StackableStatusData StackingData;
        protected BattleUnit holder;
        
        public virtual IEnumerator Init(
            BattleUnit holder,
            int turn = -1, 
            StackableStatusData value = null, 
            bool shouldRelay = true)
        {
            this.holder = holder;
            StackingData = value ?? new StackableStatusData();
            yield break;
        }

        public void SetMaxStack(int count = 1, bool shouldRelay = true)
        {
            StackingData.maxCount = count;
            if (shouldRelay)
            {
                holder.game01.LogStackingStatus(
                    this.holder, 
                    StackableStatusActionType.Set, 
                    UnitStackableStatus.HealingOrb,
                    StackingData); 
            }
        }
    
        public virtual IEnumerator Trigger(bool shouldRelay = true)
        {
            StackingData.Pop();
            Logger.Info($"{objectId} (TRIGGERED)");
            
            // Relay
            if (shouldRelay)
            {
                holder.game01.LogStackingStatus(
                    holder, 
                    StackableStatusActionType.Pop, 
                    stackableStatus,
                    StackingData);
            }
            yield break;
        }
    
        public void ConsumeTurn(int turn = 1)
        {
            throw new System.NotImplementedException();
        }
    
        public void AddTurn(int turn = 1)
        {
            throw new System.NotImplementedException();
        }
    
        public void SetTurn(int turn = -1, bool force = false)
        {
            throw new System.NotImplementedException();
        }
    
        public void SetValue(StackableStatusData value, bool force = false)
        {
            throw new System.NotImplementedException();

        }
    
        public void AddValue(int value, bool force = false)
        {
            throw new System.NotImplementedException();

        }

        public void SetStackingValue(StackableStatusData value, bool force = false)
        {
            Logger.Info($"{objectId} (SET current) ({StackingData.currentCount} -> {value.currentCount})");
            Logger.Info($"{objectId} (SET max) ({StackingData.maxCount} -> {value.maxCount})");
            StackingData = value;
        }

        public bool AddStackingValue(int value = 1, bool shouldRelay = true)
        {
            if (!StackingData.CanAddMore) return false;
            Logger.Info($"{objectId} (ADD) ({StackingData.currentCount} -> {StackingData.currentCount+value})");
            StackingData.Add(value);
            
            if (shouldRelay)
            {
                holder.game01.LogStackingStatus(
                    holder, 
                    StackableStatusActionType.Set, 
                    stackableStatus,
                    StackingData);
            }
            return true;
        }
    
        public virtual IEnumerator Validate()
        {
            yield return null; 
        }
    
        public virtual IEnumerator Remove(Action onRemoved = null)
        {
            onRemoved?.Invoke();
            yield return null;
        }
    }
}

