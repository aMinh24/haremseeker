using System;
using System.Collections.Generic;
using NaughtyAttributes;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using UnityEngine;

public class EndGameRewards : MonoBehaviour
{
        [SerializeField] private EndGameRewardTile _tileTemplate;
        [SerializeField] private RectTransform _listRTF;

        private void Awake()
        {
                if (_listRTF == null) _listRTF = this.transform as RectTransform;
        }

        public void SetRewards(Dictionary<string, int> quantitiesByIds, int maxRewards = -1)
        {
                // Logger.Info("Rendering rewards", JsonConvert.SerializeObject(quantitiesByIds));
                if (quantitiesByIds == null) return;
                
                // Render max rewards possible if maxRewards is larger than -1
                // otherwise rendering all rewards
                if (maxRewards < 0)
                {
                        maxRewards = quantitiesByIds.Count;
                }
                foreach (var (id, quantity) in quantitiesByIds)
                {
                        if (maxRewards-- <= 0) break;
                        var tile = Instantiate(_tileTemplate, _listRTF);
                        tile.gameObject.SetActive(true);
                        tile.SetReward(id, quantity);
                }
        }

        public void Clear()
        {
                foreach (Transform child in _listRTF)
                {
                        if (child.gameObject.activeSelf) Destroy(child.gameObject);
                }
        }
}