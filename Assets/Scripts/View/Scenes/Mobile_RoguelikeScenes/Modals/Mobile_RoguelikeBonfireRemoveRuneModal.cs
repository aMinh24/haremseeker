using System.Collections.Generic;
using System.Linq;
using Game.Rougelike.Modals;
using Game.Rougelike.Subscenes;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Mobile.UI.Roguelike.Modals
{
    public class Mobile_RoguelikeBonfireRemoveRuneModal : MonoBehaviour
    {
        [SerializeField] private Transform _listTF;
        [SerializeField] private RuneTile _tileTemplate;

        [Header("Rune detail UI")] 
        [SerializeField]
        private Transform _wrapperTF;
        [Header("Shard 1")] 
        [SerializeField] private Image _shard1Img;
        [SerializeField] private TextMeshProUGUI _shard1Name;
        [SerializeField] private RuneSkullCounter _shard1SkullCounter;
        [SerializeField] private TextMeshProUGUI _shard1Desc;
        
        [Header("Shard 2")] 
        [SerializeField] private Image _shard2Img;
        [SerializeField] private TextMeshProUGUI _shard2Name;
        [SerializeField] private RuneSkullCounter _shard2SkullCounter;
        [SerializeField] private TextMeshProUGUI _shard2Desc;

        [Header("Other")] 
        [SerializeField] private GameObject Loader;
        [SerializeField] private SelectionButton _btnRemove;
        [SerializeField] private ContentFitterRefresh _refresher;

        private List<RuneTile> _tiles = new List<RuneTile>();
        private CardInfo _selectedRune = null;
        private int _removePrice;
        private Throttle _throttle = new(1);

        private void Awake()
        {
            _wrapperTF.gameObject.SetActive(false);
        }

        private async void Start()
        {
            Loader.SetActive(true);
            RenderTiles();
            Common.gameConfig.Rougelike.OnRuneChanged += HandleOnRuneChanged;
            Loader.SetActive(false);
        }

        private void OnDestroy()
        {
            Common.gameConfig.Rougelike.OnRuneChanged -= HandleOnRuneChanged;
        }

        public void HandleOnRuneChanged()
        {
            Logger.Info("Rune changed, re-rendering");
            ClearTiles();
            RenderTiles(false);
        }

        private void ClearTiles()
        {
            foreach (Transform child in _listTF)
            {
                if (!child.gameObject.activeSelf) continue;
                Destroy(child.gameObject);
                
            }
            _tiles.Clear();
        }

        private void RenderTiles(bool shouldRemoveUnused = false)
        {
            var runes = Common.gameConfig.Rougelike.PlayerData.runes.Select(
                r => CardInfo.init(r.id)).ToList();
            var oldTiles = _tiles.ToList();
            runes.ForEach(r =>
            {
                var tile = _tiles.FirstOrDefault(t => t.Data.id == r.id);
                if (tile == null)
                {
                    tile = Instantiate(_tileTemplate, _listTF);
                    tile.gameObject.SetActive(true);
                    tile.OnSelect += HandleOnSelect;
                    _tiles.Add(tile);
                }
                tile.Data = r;
            });

            if (!shouldRemoveUnused) return;
            foreach (var tile in oldTiles.FindDifference(_tiles, (tile1, tile2) => tile1.Data.id == tile2.Data.id))
            {
                Logger.Info("Remove",tile.Data.id);
                Destroy(tile.gameObject);
            }
            
        }
        
        public void HandleOnSelect(RuneTile selectedTile)
        {
            _selectedRune = selectedTile.Data;
            ShowDetail();
        }
        
        private async void ShowDetail()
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
            _refresher.RefreshContentFitters();
        }

        public void Remove()
        {
            _throttle.Run(() =>
            {
                ModalController.Instance?.ShowConfirm(LanguageKeys.RoguelikeDialogLeaveWarningTitle.Text(), LanguageKeys.RougelikeRemoveRune.Text(),
                    okText: LanguageKeys.CommonYesBtn.Text(),
                    cancelText: LanguageKeys.CommonNoBtn.Text(),
                    onOk: async () =>
                    {
                        Loader.SetActive(true);
                        if (!await Common.gameConfig.Rougelike.RemoveRuneInBonfire(_selectedRune.id))
                        {
                            ModalController.Instance?.ShowAlert("Error", "Action failed!");
                        }
                        else
                        {
                            var deletableTileIndex = _tiles.FindIndex(t => t.Data.id == _selectedRune.id);
                            if (deletableTileIndex > -1)
                            {
                                Destroy(_tiles[deletableTileIndex]);
                                _tiles.RemoveAt(deletableTileIndex);
                            } 
                
                            // Hide detail if currently opened
                            _wrapperTF.gameObject.SetActive(false);
                            await Common.gameConfig.Rougelike.LeaveNode();
                            ModalController.Instance?.ShowAlert(LanguageKeys.BattlepassDialogPremiumPassPlusSuccessTitle.Text(), "Rune removed!", okText: LanguageKeys.CommonExitBtn.Text(), onOk: () =>
                            {
                                ModalController.Instance?.CloseModal();
                                ModalController.Instance?.CloseModal();
                            });
                        }
                        Loader.SetActive(false);
                    }, shouldCloseAfterOk: true);
            });

        }


        public void Exit()
        {
            ModalController.Instance?.CloseModal();
        }
    }
}