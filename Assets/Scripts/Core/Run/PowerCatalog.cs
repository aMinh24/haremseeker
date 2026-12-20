using System;
using System.Collections.Generic;

namespace Game.Core.Run
{
    /// <summary>
    /// Immutable metadata definition of a passive Roguelike Power / Relic (DEMO-01 §6).
    /// </summary>
    public sealed class PowerDefinition
    {
        public string PowerId { get; }
        public string Name { get; }
        public string DisplayKey { get; }
        public PowerTriggerType Trigger { get; }
        public string TriggerCondition { get; }
        public string EffectSummary { get; }
        public int ParamValue { get; }

        public PowerDefinition(
            string powerId,
            string name,
            string displayKey,
            PowerTriggerType trigger,
            string triggerCondition,
            string effectSummary,
            int paramValue = 0)
        {
            PowerId = powerId ?? throw new ArgumentNullException(nameof(powerId));
            Name = name ?? string.Empty;
            DisplayKey = displayKey ?? powerId;
            Trigger = trigger;
            TriggerCondition = triggerCondition ?? string.Empty;
            EffectSummary = effectSummary ?? string.Empty;
            ParamValue = paramValue;
        }
    }

    /// <summary>
    /// Static catalog of the 6 Data-Driven Roguelike Powers aligned with DEMO-01 §6.
    /// </summary>
    public static class PowerCatalog
    {
        public static readonly PowerDefinition TerraGuard = new PowerDefinition(
            powerId: "PWR_TERRA_GUARD",
            name: "Terra Guard",
            displayKey: "power.pwr_terra_guard",
            trigger: PowerTriggerType.OnTerrainChanged,
            triggerCondition: "OnTerrainChanged -> Ally adjacent to changed tile",
            effectSummary: "Grant +6 Block to Ally Heroes adjacent to the changed hex tile.",
            paramValue: 6);

        public static readonly PowerDefinition VenomSpark = new PowerDefinition(
            powerId: "PWR_VENOM_SPARK",
            name: "Venom Spark",
            displayKey: "power.pwr_venom_spark",
            trigger: PowerTriggerType.OnStatusApplied,
            triggerCondition: "OnStatusApplied(Poison)",
            effectSummary: "Deal 4 splash damage to enemies adjacent to the newly poisoned target.",
            paramValue: 4);

        public static readonly PowerDefinition QuickDraw = new PowerDefinition(
            powerId: "PWR_QUICK_DRAW",
            name: "Quick Draw",
            displayKey: "power.pwr_quick_draw",
            trigger: PowerTriggerType.OnTurnStart,
            triggerCondition: "OnTurnStart(Turn == 1)",
            effectSummary: "Draw +1 extra card on the first turn of every battle.",
            paramValue: 1);

        public static readonly PowerDefinition DialEcho = new PowerDefinition(
            powerId: "PWR_DIAL_ECHO",
            name: "Dial Echo",
            displayKey: "power.pwr_dial_echo",
            trigger: PowerTriggerType.OnUnitCardPlayed,
            triggerCondition: "OnUnitCardPlayed(StarDial | SunDial)",
            effectSummary: "Heal 8% MaxHP for the Ally Hero activated by Star Dial or Sun Dial.",
            paramValue: 8);

        public static readonly PowerDefinition FirstShield = new PowerDefinition(
            powerId: "PWR_FIRST_SHIELD",
            name: "First Shield",
            displayKey: "power.pwr_first_shield",
            trigger: PowerTriggerType.OnBattleStart,
            triggerCondition: "OnBattleStart",
            effectSummary: "All Ally Heroes begin every battle with +10 temporary Block.",
            paramValue: 10);

        public static readonly PowerDefinition TowerSync = new PowerDefinition(
            powerId: "PWR_TOWER_SYNC",
            name: "Tower Sync",
            displayKey: "power.pwr_tower_sync",
            trigger: PowerTriggerType.OnEnvTowerTriggered,
            triggerCondition: "OnEnvTowerTriggered(AffectsAllySide)",
            effectSummary: "Grant Warcry (+5 ATK) to all living Allies when ENV_TOWER activates on Ally tiles.",
            paramValue: 5);

        private static readonly PowerDefinition[] _all =
        {
            TerraGuard,
            VenomSpark,
            QuickDraw,
            DialEcho,
            FirstShield,
            TowerSync
        };

        private static readonly Dictionary<string, PowerDefinition> _byId = BuildById();

        public static IReadOnlyList<PowerDefinition> All => _all;
        public static IReadOnlyDictionary<string, PowerDefinition> ById => _byId;

        public static bool TryGetById(string powerId, out PowerDefinition power)
        {
            if (string.IsNullOrEmpty(powerId))
            {
                power = null;
                return false;
            }
            return _byId.TryGetValue(powerId, out power);
        }

        public static PowerDefinition GetById(string powerId)
        {
            if (!TryGetById(powerId, out PowerDefinition power))
            {
                throw new KeyNotFoundException($"Unknown power id '{powerId}'.");
            }
            return power;
        }

        private static Dictionary<string, PowerDefinition> BuildById()
        {
            var dict = new Dictionary<string, PowerDefinition>(_all.Length, StringComparer.Ordinal);
            for (int i = 0; i < _all.Length; i++)
            {
                dict.Add(_all[i].PowerId, _all[i]);
            }
            return dict;
        }
    }
}
