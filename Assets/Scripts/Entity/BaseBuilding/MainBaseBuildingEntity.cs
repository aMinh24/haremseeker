using System;
using System.Collections.Generic;
using Newtonsoft.Json;

[Serializable]
public class MainBaseBuildingData
{
        public List<MainBaseBuilding> data;
}
[Serializable]
public class MainBaseBuilding
{
        public int hero_level;
        public int item_per_hour;
        public int level;
        public List<string> locations;
        public List<string> slots;
}
// public class MainBaseBuilding
// {
//         [JsonProperty("hero_level")]
//         public int heroLevel;
//         [JsonProperty("item_per_hour")]
//         public int itemPerHour;
//         [JsonProperty("level")]
//         public int level;
//         [JsonProperty("locations")]
//         public List<string> locations;
//         [JsonProperty("slot")]
//         public List<string> buildingSlots;
// }

