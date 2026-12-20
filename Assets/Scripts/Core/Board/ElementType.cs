namespace Game.Core
{
    /// <summary>
    /// Elemental affinities used by Heroes, Terrain hexes, and combat counter rules.
    /// Counter loop: Fire &gt; Wind &gt; Earth &gt; Water &gt; Fire.
    /// </summary>
    public enum ElementType
    {
        None = 0,
        Earth = 1,
        Water = 2,
        Fire = 3,
        Wind = 4
    }

    /// <summary>
    /// Mechanical effect types provided by elemental terrain cells (CORE-01 / DEMO-01).
    /// </summary>
    public enum CellEffectType
    {
        None = 0,
        Attack = 1,
        Speed = 2,
        MaxHp = 3,
        HpEarnAtActionPhase = 4,
        BlockAddDefenceAtActionPhase = 5,
        DamageWhileBeingAttacked = 6,
        HpLoseAtActionPhase = 7
    }

    /// <summary>
    /// Pure helper for elemental advantage/disadvantage queries (Fire &gt; Wind &gt; Earth &gt; Water &gt; Fire).
    /// </summary>
    public static class ElementCounterRules
    {
        public const float AdvantageMultiplier = 1.2f;
        public const float DisadvantageMultiplier = 0.8f;
        public const float NeutralMultiplier = 1.0f;

        /// <summary>
        /// Returns true when <paramref name="attacker"/> has elemental advantage over <paramref name="defender"/>.
        /// </summary>
        public static bool HasAdvantage(ElementType attacker, ElementType defender)
        {
            switch (attacker)
            {
                case ElementType.Fire:
                    return defender == ElementType.Wind;
                case ElementType.Wind:
                    return defender == ElementType.Earth;
                case ElementType.Earth:
                    return defender == ElementType.Water;
                case ElementType.Water:
                    return defender == ElementType.Fire;
                default:
                    return false;
            }
        }

        /// <summary>
        /// Returns the damage multiplier between <paramref name="attacker"/> and <paramref name="defender"/>.
        /// </summary>
        public static float GetDamageMultiplier(ElementType attacker, ElementType defender)
        {
            if (attacker == ElementType.None || defender == ElementType.None || attacker == defender)
            {
                return NeutralMultiplier;
            }

            if (HasAdvantage(attacker, defender))
            {
                return AdvantageMultiplier;
            }

            if (HasAdvantage(defender, attacker))
            {
                return DisadvantageMultiplier;
            }

            return NeutralMultiplier;
        }

        /// <summary>
        /// Returns the element that conflicts with (is countered by or counters) the given support element.
        /// Matches DEMO-01 / CORE-02 cycle: Fire &gt; Wind &gt; Earth &gt; Water &gt; Fire.
        /// </summary>
        public static ElementType GetConflictElement(ElementType supportElement)
        {
            switch (supportElement)
            {
                case ElementType.Earth:
                    return ElementType.Wind;
                case ElementType.Water:
                    return ElementType.Earth;
                case ElementType.Fire:
                    return ElementType.Water;
                case ElementType.Wind:
                    return ElementType.Fire;
                default:
                    return ElementType.None;
            }
        }
    }
}
