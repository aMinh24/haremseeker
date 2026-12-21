using System.Collections.Generic;

namespace Game.WaveDefense.Entities
{
    public class WaveDefenseCondition
    {
        public string id;
        public string desc;
    }
    
    public class WaveDefenseJsonData
    {
        public List<WaveDefenseEnemyGenerateData> enemiesByWaves = new();
    }
    public class EnemiesType
    {
        public const string Standard = "STANDARD";
        public const string Custom = "CUSTOM";
    }

    public class WaveDefenseEnemyGenerateData
    {
        public int wave = 1;
        public bool isLast = false;
        public string enemiesType = null;
        public List<string> unitIds;
        public bool canUseCard = false;
        public float powerModifier = 1;
    }

    public class PlayerWaveDefenseData : UserInfoData
    {
        public int rank = -1;
        public int maxWaveReached = 0;
    }
}