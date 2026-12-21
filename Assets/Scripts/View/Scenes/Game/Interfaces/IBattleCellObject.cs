using System.Collections;

namespace Game
{
    public interface IBattleCellObject {

        IEnumerator InitObject(BattleCell cell, BattleCard card, string objectId = "", bool isEnemyProps =false);
        IEnumerator ShowObject(bool isShow, bool shouldDestroyGO);
        IEnumerator DestroyObject();
        public void AddTurn(int amount = 1);
        void ConsumeTurn(int amount = 1);
        void SetTurn(int amount = 1);
    }
}