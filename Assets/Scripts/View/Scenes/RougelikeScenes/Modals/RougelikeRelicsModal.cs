using System;
using System.Collections.Generic;
using System.Linq;
using Game.Rougelike.Entities;
using Game.Rougelike.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Rougelike.Modals
{
    public class RougelikeRelicsModal : MonoBehaviour
    {
        [SerializeField] private Transform _listTF;
        [SerializeField] private RelicTile _relicTileTemplate;


        [Header("Relic detail UI")] 
        [SerializeField]
        private Transform _wrapperTF;
        [SerializeField] private Image _relicImg;
        [SerializeField] private TextMeshProUGUI _relicName;
        [SerializeField] private Transform _tagListTF;
        [SerializeField] private RarityTag _tagTemplate;
        [SerializeField] private TextMeshProUGUI _desc;

        [Header("Other")] [SerializeField] private GameObject Loader;

        private string _relicId = null;

        private RelicData ViewingRelicData
        {
            set
            {
                ShowDetail(value);
            }
        }
        private List<RelicTile> _tiles = new List<RelicTile>();

        public void HandleOnSelect(RelicData relic)
        {
            ViewingRelicData = relic;
            _tiles.ForEach(tile =>
            {
                tile.IsActive = tile.Data.id == relic.id;
            });
        }

        private void ShowDetail(RelicData relic)
        {
            _wrapperTF.gameObject.SetActive(true);

            _relicName.text = relic.LocaleDisplayData.name;
            _desc.text = relic.LocaleDisplayData.desc;
            RenderTags(relic);
            // show relic img
            StartCoroutine(Common.RenderRelic(relic.id, _relicImg));
        }

        private void RenderTags(RelicData relic)
        {
            // Clean up old tags
            foreach (Transform child in _tagListTF)
            {
                if (!child.gameObject.activeSelf) continue;
                Destroy(child.gameObject);
            }

            var rarityTag = Instantiate(_tagTemplate, _tagListTF);
            rarityTag.gameObject.SetActive(true);
            rarityTag.SetRarity(relic.rarity);
        }

        private void Awake()
        {
            _wrapperTF.gameObject.SetActive(false);
        }

        private void Start()
        {
            Loader.SetActive(true);

            var relics = Common.gameConfig.Rougelike.PlayerData.applyingRelics
                .Select(relic => Common.RougelikeItemsData.Relics
                    .First(r => r.id == relic.Key)).ToList();
            RenderTiles(relics);
            Loader.SetActive(false);
        }

        private void RenderTiles(List<RelicData> relics)
        {
            relics.ForEach(r =>
            {
                var tile = Instantiate(_relicTileTemplate, _listTF);
                tile.gameObject.SetActive(true);
                tile.Data = r;
                tile.OnSelect += HandleOnSelect;
                _tiles.Add(tile);
            });
        }

        public void Exit()
        {
            ModalController.Instance?.CloseModal();
        }
    }
}