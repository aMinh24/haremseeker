using System;
using System.Collections;

namespace Game
{
    public interface IBattleUnitStatusFx<T>
    {
        
        /// <summary>
        /// Init fx with animation, spine, prefab ...
        /// </summary>
        /// <param name="turn"></param>
        /// <param name="value"></param>
        /// <param name="shouldRelay"></param>
        /// <returns></returns>
        public IEnumerator Init(BattleUnit holder, int turn = -1, T value = default, bool shouldRelay = true);
        
        /// <summary>
        /// Trigger fx once or each turn
        /// </summary>
        /// <param name="shouldRelay"></param>
        /// <returns></returns>
        public IEnumerator Trigger(bool shouldRelay = true);
        
        public void ConsumeTurn(int turn = 1);
        public void AddTurn(int turn = 1);
        public void SetTurn(int turn = -1, bool force = false);
        public void SetValue(T value, bool force = false);
        public void AddValue(int value, bool force = false);
        
        /// <summary>
        /// Run animation, spine... based on current stacking point
        /// </summary>
        /// <returns></returns>
        public IEnumerator Validate();
        
        
        /// <summary>
        /// Clean up spine, animation...
        /// </summary>
        /// <returns></returns>
        public IEnumerator Remove(Action onRemoved = null);
    }
}