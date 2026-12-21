using System;
using System.Collections;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;

[Serializable]
public class MatchHistoryEntity 
{
  
        [JsonProperty("units")]
        public IEnumerable<InforUnitHistory> units;
        [JsonProperty("enemy_units")]
        public IEnumerable<InforUnitHistory> enemy_units;

        [Serializable]
        public class InforUnitHistory
        {
                [JsonProperty("resource_id")]
                public string resource_id;
                [JsonProperty("user_resource_id")]
                public string user_resource_id;
                [JsonProperty("hp_percentage_left")]
                public float hp_percentage_left;
        }
}
