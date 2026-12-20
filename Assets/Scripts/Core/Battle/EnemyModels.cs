using System;
using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>
    /// Single step in an enemy's deterministic intent cycle.
    /// </summary>
    public sealed class EnemyIntentStep
    {
        public EnemyIntentKind Kind { get; }
        public int Damage { get; }
        public int Block { get; }
        public BattleStatusType? StatusType { get; }
        public int StatusValue { get; }
        public int StatusTurns { get; }
        public bool IsAoe { get; }

        public EnemyIntentStep(
            EnemyIntentKind kind,
            int damage = 0,
            int block = 0,
            BattleStatusType? statusType = null,
            int statusValue = 0,
            int statusTurns = 0,
            bool isAoe = false)
        {
            Kind = kind;
            Damage = damage;
            Block = block;
            StatusType = statusType;
            StatusValue = statusValue;
            StatusTurns = statusTurns;
            IsAoe = isAoe;
        }
    }

    /// <summary>
    /// Immutable definition of a Quick Match / Roguelike enemy archetype.
    /// </summary>
    public sealed class EnemyDefinition
    {
        public string Id { get; }
        public string Name { get; }
        public string Role { get; }
        public ElementType Element { get; }
        public int Stars { get; }
        public int MaxHp { get; }
        public int Atk { get; }
        public int Spd { get; }
        public int StartingBlock { get; }
        public bool IsBoss { get; }
        public IReadOnlyList<EnemyIntentStep> IntentPattern { get; }

        public EnemyDefinition(
            string id,
            string name,
            string role,
            ElementType element,
            int stars,
            int maxHp,
            int atk,
            int spd,
            int startingBlock,
            bool isBoss,
            IReadOnlyList<EnemyIntentStep> intentPattern)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            Name = name ?? string.Empty;
            Role = role ?? string.Empty;
            Element = element;
            Stars = Math.Max(1, stars);
            MaxHp = Math.Max(1, maxHp);
            Atk = Math.Max(1, atk);
            Spd = Math.Max(0, spd);
            StartingBlock = Math.Max(0, startingBlock);
            IsBoss = isBoss;
            if (intentPattern == null || intentPattern.Count == 0)
            {
                throw new ArgumentException("EnemyDefinition must have at least one intent step.", nameof(intentPattern));
            }
            IntentPattern = intentPattern;
        }
    }

    /// <summary>
    /// Enemy placement slot on the Enemy side of the 20-hex board (X > 0).
    /// </summary>
    public readonly struct EnemyDeploymentSlot
    {
        public string EnemyId { get; }
        public HexCoord Coord { get; }

        public EnemyDeploymentSlot(string enemyId, HexCoord coord)
        {
            EnemyId = enemyId ?? string.Empty;
            Coord = coord;
        }
    }

    /// <summary>
    /// Built-in Quick Match 3v3 enemy archetypes aligned with DEMO-01 and DemoUIDataCatalog.
    /// </summary>
    public static class EnemyCatalog
    {
        public static readonly EnemyDefinition Golem = new EnemyDefinition(
            id: "ENM_GOLEM",
            name: "Rune Golem",
            role: "Tank",
            element: ElementType.Earth,
            stars: 2,
            maxHp: 68,
            atk: 10,
            spd: 14,
            startingBlock: 0,
            isBoss: false,
            intentPattern: new[]
            {
                new EnemyIntentStep(EnemyIntentKind.AttackAndBlock, damage: 8, block: 6),
                new EnemyIntentStep(EnemyIntentKind.Attack, damage: 12),
                new EnemyIntentStep(EnemyIntentKind.Defend, block: 14)
            });

        public static readonly EnemyDefinition DarkKnight = new EnemyDefinition(
            id: "ENM_KNIGHT",
            name: "Shadow Knight",
            role: "Boss",
            element: ElementType.Fire,
            stars: 3,
            maxHp: 86,
            atk: 13,
            spd: 22,
            startingBlock: 0,
            isBoss: true,
            intentPattern: new[]
            {
                new EnemyIntentStep(EnemyIntentKind.Attack, damage: 11),
                new EnemyIntentStep(EnemyIntentKind.AttackAndBlock, damage: 15, block: 8),
                new EnemyIntentStep(
                    EnemyIntentKind.AttackAndDebuff,
                    damage: 9,
                    block: 6,
                    statusType: BattleStatusType.Weak,
                    statusValue: 25,
                    statusTurns: 2)
            });

        public static readonly EnemyDefinition Wisp = new EnemyDefinition(
            id: "ENM_WISP",
            name: "Void Wisp",
            role: "Caster",
            element: ElementType.Wind,
            stars: 2,
            maxHp: 52,
            atk: 11,
            spd: 26,
            startingBlock: 0,
            isBoss: false,
            intentPattern: new[]
            {
                new EnemyIntentStep(EnemyIntentKind.Attack, damage: 9),
                new EnemyIntentStep(EnemyIntentKind.AttackAndBlock, damage: 7, block: 8),
                new EnemyIntentStep(
                    EnemyIntentKind.AttackAndDebuff,
                    damage: 13,
                    statusType: BattleStatusType.Poison,
                    statusValue: 3,
                    statusTurns: 2)
            });

        private static readonly EnemyDefinition[] _all = { Golem, DarkKnight, Wisp };
        private static readonly Dictionary<string, EnemyDefinition> _byId = BuildById();

        public static IReadOnlyList<EnemyDefinition> All => _all;
        public static IReadOnlyDictionary<string, EnemyDefinition> ById => _byId;

        public static bool TryGetById(string enemyId, out EnemyDefinition enemy)
        {
            if (string.IsNullOrEmpty(enemyId))
            {
                enemy = null;
                return false;
            }
            return _byId.TryGetValue(enemyId, out enemy);
        }

        public static EnemyDefinition GetById(string enemyId)
        {
            if (!TryGetById(enemyId, out EnemyDefinition enemy))
            {
                throw new KeyNotFoundException($"Unknown enemy id '{enemyId}'.");
            }
            return enemy;
        }

        /// <summary>
        /// Canonical 3v3 Quick Match enemy formation on Enemy hexes (X > 0).
        /// </summary>
        public static EnemyDeploymentSlot[] CreateQuickMatchSlots()
        {
            return new[]
            {
                new EnemyDeploymentSlot(Golem.Id, new HexCoord(1, 0)),
                new EnemyDeploymentSlot(DarkKnight.Id, new HexCoord(2, 0)),
                new EnemyDeploymentSlot(Wisp.Id, new HexCoord(3, -1))
            };
        }

        private static Dictionary<string, EnemyDefinition> BuildById()
        {
            var dict = new Dictionary<string, EnemyDefinition>(_all.Length, StringComparer.Ordinal);
            for (int i = 0; i < _all.Length; i++)
            {
                dict.Add(_all[i].Id, _all[i]);
            }
            return dict;
        }
    }
}
