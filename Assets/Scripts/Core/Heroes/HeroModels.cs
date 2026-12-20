namespace Game.Core
{
    /// <summary>
    /// Default unit battle action role (CORE-02).
    /// </summary>
    public enum ActionType
    {
        BasicAtk = 0,
        Idle = 1,
        Heal = 2,
        Special = 3,
        CounterAttack = 4,
        Protector = 5
    }

    /// <summary>
    /// Attack reach classification (CORE-02).
    /// </summary>
    public enum AttackType
    {
        Single = 0,
        Aoe = 1,
        Mixed = 2
    }

    /// <summary>
    /// Classification of a hero's 3 signature abilities.
    /// </summary>
    public enum HeroSkillKind
    {
        Passive = 0,
        StarSkill = 1,
        SunSkill = 2
    }

    /// <summary>
    /// Target side for hero skills and card unit halves.
    /// </summary>
    public enum CombatTargetSide
    {
        Ally = 0,
        Enemy = 1
    }

    /// <summary>
    /// Definition of a hero Passive, Star Skill, or Sun Skill.
    /// </summary>
    public sealed class HeroSkillDefinition
    {
        public string SkillId { get; }
        public string Name { get; }
        public string Description { get; }
        public HeroSkillKind Kind { get; }
        public CombatTargetSide TargetSide { get; }
        public AttackType AttackType { get; }
        public int BaseDamage { get; }
        public int BlockAmount { get; }
        public int HealAmount { get; }
        public int HealPercentMaxHp { get; }
        public string StatusId { get; }
        public int StatusTurns { get; }
        public int StatusValue { get; }
        public int HitCount { get; }
        public int SecondaryParam { get; }

        public HeroSkillDefinition(
            string skillId,
            string name,
            string description,
            HeroSkillKind kind,
            CombatTargetSide targetSide,
            AttackType attackType,
            int baseDamage = 0,
            int blockAmount = 0,
            int healAmount = 0,
            string statusId = null,
            int statusTurns = 0,
            int healPercentMaxHp = 0,
            int statusValue = 0,
            int hitCount = 1,
            int secondaryParam = 0)
        {
            SkillId = skillId ?? string.Empty;
            Name = name ?? string.Empty;
            Description = description ?? string.Empty;
            Kind = kind;
            TargetSide = targetSide;
            AttackType = attackType;
            BaseDamage = baseDamage;
            BlockAmount = blockAmount;
            HealAmount = healAmount;
            HealPercentMaxHp = healPercentMaxHp;
            StatusId = statusId ?? string.Empty;
            StatusTurns = statusTurns;
            StatusValue = statusValue;
            HitCount = hitCount < 1 ? 1 : hitCount;
            SecondaryParam = secondaryParam;
        }
    }

    /// <summary>
    /// Immutable definition of one of the 6 playable Heroines (HERO_01..HERO_06).
    /// </summary>
    public sealed class HeroDefinition
    {
        public string Id { get; }
        public string Name { get; }
        public string Role { get; }
        public ElementType Element { get; }
        public int Stars { get; }
        public int MaxHp { get; }
        public int Atk { get; }
        public int Spd { get; }
        public int Eql { get; }
        public int StartingBlock { get; }
        public ActionType DefaultAction { get; }
        public AttackType AttackType { get; }
        public HeroSkillDefinition PassiveSkill { get; }
        public HeroSkillDefinition StarSkill { get; }
        public HeroSkillDefinition SunSkill { get; }
        public string Lore { get; }

        public HeroDefinition(
            string id,
            string name,
            string role,
            ElementType element,
            int stars,
            int maxHp,
            int atk,
            int spd,
            int eql,
            int startingBlock,
            ActionType defaultAction,
            AttackType attackType,
            HeroSkillDefinition passiveSkill,
            HeroSkillDefinition starSkill,
            HeroSkillDefinition sunSkill,
            string lore = "")
        {
            Id = id ?? string.Empty;
            Name = name ?? string.Empty;
            Role = role ?? string.Empty;
            Element = element;
            Stars = stars;
            MaxHp = maxHp;
            Atk = atk;
            Spd = spd;
            Eql = eql;
            StartingBlock = startingBlock;
            DefaultAction = defaultAction;
            AttackType = attackType;
            PassiveSkill = passiveSkill;
            StarSkill = starSkill;
            SunSkill = sunSkill;
            Lore = lore ?? string.Empty;
        }
    }
}
