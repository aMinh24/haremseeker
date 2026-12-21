using System;
using System.Collections;
using System.Collections.Generic;
using Game.Rougelike.Entities;
using NaughtyAttributes;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Rougelike.UI
{
    public class RarityTag : MonoBehaviour
    {
        [Button()]
        private void TestAction()
        {
            
            
            print("hello");
            
        }
        
        [SerializeField] private TextMeshProUGUI _label;
        
        [Header("Color by rarities")]
        [SerializeField] private Color _colorCommon;
        [SerializeField] private Color _colorRare;
        [SerializeField] private Color _colorEpic;
        [SerializeField] private ContentFitterRefresh _refresher;
        

        public void SetRarity(RelicRarity rarity)
        {
            // StartCoroutine(FixUI());
            
            var colorByRarities = new Dictionary<RelicRarity, Color>()
            {
                { RelicRarity.Common, _colorCommon },
                { RelicRarity.Rare, _colorRare },
                { RelicRarity.Epic, _colorEpic },
            };
            _label.text = rarity.ToString();
            _label.color = colorByRarities.GetValueOrDefault(rarity);
            _refresher.RefreshContentFitters();
        }
        
        public void SetRarity(PotionRarity rarity)
        {
            // StartCoroutine(FixUI());
            
            var colorByRarities = new Dictionary<PotionRarity, Color>()
            {
                { PotionRarity.Common, _colorCommon },
                { PotionRarity.Rare, _colorRare },
                { PotionRarity.Epic, _colorEpic },
            };
            _label.text = rarity.ToString();
            _label.color = colorByRarities.GetValueOrDefault(rarity);
            _refresher.RefreshContentFitters();
        }

        private IEnumerator FixUI()
        {
            var image = GetComponent<Image>();
            image.enabled = true;
            
            var horizontalLayoutGroup = GetComponent<HorizontalLayoutGroup>();
            horizontalLayoutGroup.enabled = true;
            
            var contentSizeFitter = GetComponent<ContentSizeFitter>();
            contentSizeFitter.enabled = true;

            _label.enabled = true;
            var contentSizeFitter1 = _label.GetComponent<ContentSizeFitter>();
            contentSizeFitter1.enabled = true;
            
            yield return new WaitForSeconds(0.1f);
            
            contentSizeFitter1.enabled = false;
        }

    }
}