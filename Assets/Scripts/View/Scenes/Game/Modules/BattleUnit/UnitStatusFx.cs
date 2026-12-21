using System;
using System.Collections;
using NaughtyAttributes;
using UnityEngine;
using UnityEngine.Serialization;

namespace Game
{
    public class UnitStatusFx : MonoBehaviour, IBattleUnitStatusFx<int>
    {
        [SerializeField, ReadOnly] public string ObjectID;
        [SerializeField] protected GameObject prefab;
        [SerializeField, ReadOnly] private GameObject _initializedGO; 
        [SerializeField, ReadOnly] protected BattleUnit owner;
        [SerializeField] private int _turnLeft = -1;
        [SerializeField] protected bool canStack = true;
        [SerializeField] private int _fxValue = 0;
        protected BattleUnit holder;
        [SerializeField, ReadOnly] private bool _hasInitialized = false;
        public int TurnLeft => _turnLeft;
        protected IEnumerator customDestroyer;
        public bool HasEnoughTurn => TurnLeft > 0;

        public virtual IEnumerator Init(BattleUnit holder, int turn = -1, int value = 0, bool shouldRelay = true)
        {
            if (_hasInitialized)
            {
                SetTurn(turn);
                SetValue(value);
                yield break;
            }

            this.holder = holder;
            Logger.Info($"{ObjectID} applied!");
            _hasInitialized = true;
        }

        public void SetValue(int value = 0, bool force = false)
        {
            if (force || !canStack)
            {
                _fxValue = value;
                return;
            }
            _fxValue += value;
        }

        public void AddValue(int value, bool force = false)
        {
            throw new System.NotImplementedException();
        }

        public IEnumerator Validate()
        {
            if (!HasEnoughTurn)
            {
                yield return Remove();
                yield break;
            }
        }

        public void SetTurn(int turn = -1, bool force = false)
        {
            if (turn < 0 || force || !canStack)
            {
                _turnLeft = turn;
                return;
            }
            AddTurn(turn);
        }
        
        public virtual IEnumerator Trigger(bool shouldRelay = true)
        {
            Logger.Info($"{ObjectID} triggered!");
            yield return null;
        }

        public void ConsumeTurn(int turn = 1)
        {
            _turnLeft--;
        }

        public void AddTurn(int turn = 1)
        {
            if (_turnLeft < 0) return;
            _turnLeft+=turn;
        }

        public virtual IEnumerator Remove(Action onRemoved = null)
        {
            Destroy(_initializedGO);
            onRemoved?.Invoke();
            yield return null;
        }
    }
}