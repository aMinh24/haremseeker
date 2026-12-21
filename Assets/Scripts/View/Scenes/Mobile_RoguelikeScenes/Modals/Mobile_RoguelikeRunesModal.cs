using System.Collections.Generic;
using System.Linq;
using Game.Rougelike.Modals;
using Game.Rougelike.Subscenes;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Mobile.UI.Roguelike.Modals
{
    public class Mobile_RoguelikeRunesModal : MonoBehaviour
    {
        [SerializeField] private ContentFitterRefresh _refreshTerrain;
        [SerializeField] private ContentFitterRefresh _refreshUnit;
        [SerializeField] private Transform _listTF;
        [SerializeField] private RuneTile _tileTemplate;

        [Header("Rune detail UI")] [SerializeField]
        private Transform _wrapperTF;

        [Header("Shard 1")] [SerializeField] private Image _shard1Img;
        [SerializeField] private TextMeshProUGUI _shard1Name;
        [SerializeField] private TextMeshProUGUI _shard1Desc;
        [SerializeField] private RuneSkullCounter _shard1SkullCounter;

        [Header("Shard 2")] [SerializeField] private Image _shard2Img;
        [SerializeField] private TextMeshProUGUI _shard2Name;
        [SerializeField] private TextMeshProUGUI _shard2Desc;
        [SerializeField] private RuneSkullCounter _shard2SkullCounter;

        [Header("Other")] [SerializeField] private GameObject Loader;

        private List<RuneTile> _tiles = new List<RuneTile>();
        private CardInfo _selectedRune = null;

        private void Awake()
        {
            _wrapperTF.gameObject.SetActive(false);
        }

        private void Start()
        {
            Loader.SetActive(true);

            var runes = Common.gameConfig.Rougelike.PlayerData.runes.Select(r => CardInfo.init(r.id)).ToList();
            RenderTiles(runes);
            Loader.SetActive(false);
        }

        private void RenderTiles(List<CardInfo> runes)
        {
            runes.ForEach(r =>
            {
                var tile = Instantiate(_tileTemplate, _listTF);
                tile.gameObject.SetActive(true);
                tile.Data = r;
                tile.OnSelect += HandleOnSelect;
                _tiles.Add(tile);
            });
        }

        public void HandleOnSelect(RuneTile selectedTile)
        {
            _selectedRune = selectedTile.Data;
            ShowDetail();
            _refreshTerrain.RefreshContentFitters();
            _refreshUnit.RefreshContentFitters();
        }

        private void ShowDetail()
        {
            _wrapperTF.gameObject.SetActive(true);
            StartCoroutine(Common.RenderRuneAvatar(_selectedRune.unitShard.icon, _shard1Img));
            StartCoroutine(Common.RenderRuneAvatar(_selectedRune.terrainShard.icon, _shard2Img));
            _shard1Name.text = _selectedRune.unitShard.LocaleDisplayData.name;
            _shard2Name.text = _selectedRune.terrainShard.LocaleDisplayData.name;
            _shard1Desc.text = _selectedRune.unitShard.LocaleDisplayData.desc;
            _shard2Desc.text = _selectedRune.terrainShard.LocaleDisplayData.desc;
            _shard1SkullCounter.Count = _selectedRune.unitShard.star;
            _shard2SkullCounter.Count = _selectedRune.terrainShard.star;
        }


        public void Exit()
        {
            ModalController.Instance?.CloseModal();
        }
    }
}