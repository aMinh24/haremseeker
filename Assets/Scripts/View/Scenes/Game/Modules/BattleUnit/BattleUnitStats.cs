using System.Collections.Generic;
using NaughtyAttributes;
using UnityEngine;

namespace Game
{
    public partial

    class BattleUnit : MonoBehaviour
    {
        public enum UnitDeathType
        {
            Half,
            Full
        }

        [SerializeField, ReadOnly] private UnitDeathType? _deathType = null;
        private Dictionary<BattleUnit, RSCheckDamageDie> _lastAttack = null;
        private Dictionary<BattleUnit, RSCheckDamageDie> _lastAttackInTurn = null;
        private Dictionary<BattleUnit, RSCheckDamageDie> _firstAttack = null;
        private Dictionary<BattleUnit, RSCheckDamageDie> _firstAttackInTurn = null;
        private RSCheckDamageDie _firstHit = null;
        private RSCheckDamageDie _firstHitInTurn = null;
        private RSCheckDamageDie _lastHitInTurn = null;
        private RSCheckDamageDie _lastHit = null;
        private RSCheckDamageDie _firstDamage;
        private RSCheckDamageDie _firstDamageInTurn;
        private RSCheckDamageDie _lastDamage;
        private RSCheckDamageDie _lastDamageInTurn;

        public Dictionary<BattleUnit, RSCheckDamageDie> LastAttack => _lastAttack;
        public Dictionary<BattleUnit, RSCheckDamageDie> LastAttackInTurn => _lastAttackInTurn;
        public Dictionary<BattleUnit, RSCheckDamageDie> FirstAttack => _firstAttack;
        public Dictionary<BattleUnit, RSCheckDamageDie> FirstAttackInTurn => _firstAttackInTurn;
        public RSCheckDamageDie FirstHit => _firstHit;
        public RSCheckDamageDie FirstHitInTurn => _firstHitInTurn;
        public RSCheckDamageDie LastHit => _lastHit;
        public RSCheckDamageDie LastHitInTurn => _lastHitInTurn;
        public RSCheckDamageDie FirstDamage => _firstDamage;
        public RSCheckDamageDie FirstDamageInTurn => _firstDamageInTurn;
        public RSCheckDamageDie LastDamage => _lastDamage;
        public RSCheckDamageDie LastDamageInTurn => _lastDamageInTurn;
        public bool IsDead => _deathType != null || LiveHP <=0 ;
        public bool IsFullyDead => _deathType == UnitDeathType.Full;

        private void CleanUpStatsOnEndTurn()
        {
            _firstHitInTurn = null;
            _lastHitInTurn = null;
            _firstAttackInTurn = null;
            _lastAttackInTurn = null;
            _firstDamageInTurn = null;
            _lastDamageInTurn = null;
        }
    }
}
