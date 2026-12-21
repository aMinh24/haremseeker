namespace Game
{
    public static class WaveDefenseBuff
    {
        public const string AddFireUnit30P_ATK = "G-01";
        public const string AddWaterUnit30P_MaxHp = "G-02";
        public const string AddWindUnit30P_Spd = "G-03"; 
        public const string TriggerEarthUnit30BlockEachTurn = "G-04";
        public const string TriggerAllUnit15P_HpEachWave = "G-05";
        public const string AddAllUnit15P_CritChance = "G-06";
        public const string AddAllSubUnit30MaxHp = "G-07";
        public const string AddAllTotem1TurnAlive = "G-08";
        public const string None = "None";
    }

    public static class WaveDefenseDebuff
    {
        public const string AddAllEnemy15P_ATK= "B-01";
        public const string AddAllEnemy15P_MaxHp= "B-02";
        public const string AddAllEnemy15P_Spd= "B-03";
        public const string AddAllEnemy20BlockEachTurn = "B-04";
        public const string None = "None";
    }
}