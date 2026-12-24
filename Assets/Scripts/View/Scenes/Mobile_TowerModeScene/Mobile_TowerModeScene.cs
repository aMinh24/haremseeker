using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using Game;
using Mobile.UI;
using HaremSeeker.Core.UI;
using NaughtyAttributes;
using TMPro;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.Serialization;
using UnityEngine.UI;
using HaremSeeker.Contracts;

namespace DreamFuel.View.Mobile_TowerModeScene
{
    public class Mobile_TowerModeScene : MonoBehaviour
    {
        [SerializeField] private UnitSelector _unitSelector;
        [SerializeField] private Button _btnStart;
        public GameObject Loader;
        [SerializeField] private List<UnitAvatar> _unitAvatars;

        [Header("Player list")]
        [SerializeField] RectTransform _playerTileListRtf;
        [SerializeField] private Mobile_PlayerTowerInfo _playerDataTileTemplate;
        [SerializeField] private Mobile_PlayerTowerInfo _myPlayerDataTile;
        public GameObject ListLoader;

        // >>>>>>>>> 

        private PlayerTowerModeData _selectedPlayer = null;
        private List<UnitConfig> _selectedUnitConfigs = new();
        private List<Mobile_PlayerTowerInfo> _playerTiles = new();
        private readonly Throttle _throttle = new(1);
        public bool HasEnoughUnitSelected => _selectedUnitConfigs.Count >= GameConfig.MAX_UNIT_SELECTION;
        public bool HasPlayerSelected => _selectedPlayer != null;
        [Header("Modals addressable")]// Sử dụng AssetReference
        public AssetReference TowerRewardListModalReference; 
        public AssetReference RankRewardModalReference; 
        // Biến lưu trữ prefab đã tải
        private GameObject _towerRewardListgModal;
        private GameObject _rankRewardModal;
        
        
        [SerializeField] private List<Sprite> FlatRights = new List<Sprite>();
        [SerializeField] private Image imgRightPanel;
        [SerializeField] private TMP_Text nameMyPlayer;
        [SerializeField] private TMP_Text rankMyPlayer;
        [SerializeField] private TextMeshProUGUI _timeRemain;


        private void Awake()
        {
            foreach (var unitAvatar in _unitAvatars)
            {
                var tile = unitAvatar.GetComponent<SelectedUnitTile>();
                tile.OnSelect = HandleOnSelectTile;
                unitAvatar.OnDeselect = (id) => { HandleOnSelectedUnitChanged(id); };
            }
        }

        private async void Start()
        {
            if (Loader != null) Loader.SetActive(true);
            if (Common.gameConfig?.Tower == null)
            {
                if (Loader != null) Loader.SetActive(false);
                return;
            }

            if (Common.gameConfig.Tower.PlayerData == null && !(await Common.gameConfig.Tower.GetPlayerData()))
            {
                if (Loader != null) Loader.SetActive(false);
                ModalController.Instance?.ShowAlert(
                    LanguageKeys.DialogUnknownErrorTitle.Text(),
                    LanguageKeys.DialogUnknownErrorMsg.Text(),
                    onOk: () => { UnityThread.executeInUpdate(Exit); },
                    okText: "Return");
                return;
            }

            RenderPlayers(await Common.gameConfig.Tower.GetClosestTowerPlayers());
            RenderMyData();

            //get all achivement tower reward and checkCanClaim
            await GameStorage.ReloadResourceByCategory(ResourceCategories.Quest);

            StartCoroutine(CheckReward(0));
            if (_unitSelector != null)
            {
                _unitSelector.Render(_selectedUnitConfigs);
                _unitSelector.OnSelectedUnitChanged = HandleOnUnitSelected;
                _unitSelector.CanSelect = !HasEnoughUnitSelected;
            }

            if (Loader != null) Loader.SetActive(false);
            OpenTutorialModal();
            if (_timeRemain != null)
            {
                StartCoroutine(Common.CoutdownTimeRemainToward(_timeRemain, "", () => StartCoroutine(CheckReward(5.0f))));
            }
        }

        private void OnDestroy()
        {
            ReleaseModals();
        }

        private IEnumerator CheckReward(float timeDelay)
        {
            if (Loader != null) Loader.SetActive(true);
            yield return new WaitForSeconds(timeDelay);

            var questDict = Common.gameConfig?.GameStorage?.QuestDictionary;
            var towerRewardKey = QuestCategories.tower_reward.ToString().ToLower();
            if (questDict != null && questDict.TryGetValue(towerRewardKey, out var questGroup) && questGroup?.Achievements != null)
            {
                var listAchieTowerReward = questGroup.Achievements.ToList();
                for (int i = 0; i < listAchieTowerReward.Count; i++)
                {
                    if (QuestManager.CheckCanClaim(listAchieTowerReward[i]) && !QuestManager.CheckIsClaimed(listAchieTowerReward[i]))
                    {
                        var achievement = listAchieTowerReward[i];
                        var rewardIndex = i;
                        OpenLazyModal(
                            RankRewardModalReference,
                            () => _rankRewardModal,
                            modal => _rankRewardModal = modal,
                            prefab =>
                            {
                                if (ModalController.Instance == null) return;
                                ModalController.Instance.OpenModal(prefab, modal =>
                                {
                                    Debug.Log("CAN CLAIM REWARD TOWER :" + rewardIndex);
                                    modal.GetComponent<RankingRewardController>()?.SetData(achievement, rewardIndex);
                                }, showPopupAnimation: false);
                            });
                        break;
                    }
                }
            }
            if (Loader != null) Loader.SetActive(false);
        }

        private void Update()
        {
            if (_btnStart != null) _btnStart.interactable = HasEnoughUnitSelected && HasPlayerSelected;
        }

        private void HandleOnSelectTile()
        {
            _unitSelector.OpenMenu();
        }

        private void OpenTutorialModal()
        {
            if (!Common.gameConfig.GameStorage.tutorialTowerCompleted)
            {
                ModalController.Instance.OpenGameModeTutorial(
                    "Tower Mode",
                    "The Tower is another PvP mode. Unlike the Arena, Tower matches are not conducted in real-time. Instead, players set up squads to confront opponents with higher ranks on the Tower mode Leaderboard. A victory leads to a rank swap with the defeated opponent. Tower matches are simulated and controlled autonomously by our AI model. \n Your chances of winning in this mode depend on your Unit choices and pre-equipped Runes for your squad before the match.\n \n Daily, you have 5 Tower challenges. Each victory earns you Crystals, and top-ranking players on the Tower Leaderboard will receive additional Crystals as rewards.",
                    1,
                    OnGameModeTutorialClick
                );
            }
        }

        private void OnGameModeTutorialClick()
        {
            Common.gameConfig.GameStorage.tutorialTowerCompleted = true;
            GameStorage.Save();
            ModalController.Instance.CloseModal();

        }

        private void RenderPlayers(List<PlayerTowerModeData> players)
        {
            if (players == null) return;

            for (var i = 0; i < players.Count; i++)
            {
                var record = players[i];
                var tile = Instantiate(_playerDataTileTemplate, _playerTileListRtf);
                tile.gameObject.SetActive(true);
                tile.ShouldShowBg = i % 2 == 0;
                tile.CanSelect = !GameConfig.IsMe(record.id);
                // tile.CanSelect = false;
                tile.PlayerInfo = record;
                tile.OnSelectForBattle = HandleOnSelectPlayer;
                _playerTiles.Add(tile);
         
                tile.toggleButtonFight( tile.CanSelect);
            }

            // ListLoader.SetActive(false);
        }

        private void HandleOnSelectPlayer(PlayerTowerModeData player)
        {
            _selectedPlayer = player;
            foreach (var mobilePlayerTowerInfo in _playerTiles)
            {
                mobilePlayerTowerInfo.IsActive = mobilePlayerTowerInfo.PlayerInfo.id == player.id;
            }

            StartChallenge();
        }

        public void StartChallenge()
        {
            if (!HasPlayerSelected)
            {
                ModalController.Instance?.ShowAlert("Error", "No player selected!");
                return;
            }
            if (!HasEnoughUnitSelected)
            {
                ModalController.Instance?.ShowAlert(LanguageKeys.CommonAlert.Text(), "Not enought unit!");
                return;
            }
            /*ModalController.Instance.ShowConfirm(LanguageKeys.ArenaDialogExitRoomTitle.Text(),
                $"{LanguageKeys.TowerModeDialogChallengeMsg.Text()} {_selectedPlayer.name}?",
                okText: LanguageKeys.CommonYesBtn.Text(), cancelText: LanguageKeys.CommonNoBtn.Text(), onOk: () =>
                {
                    Tracker.Instance.TrackActionEvent(EventName.pvpTowerChallengePlayer.ToString(), new Dictionary<string, object>()
                    {
                        {
                            "opponentPower",_selectedPlayer.power
                        },
                        {
                            "opponentRank",_selectedPlayer.rank
                        },
                        {
                            "opponentUnitIds",string.Join(",",_selectedPlayer.unitIds)
                        },
                        {
                            "opponentUnitResourceIds",string.Join(",",_selectedPlayer.unitResourceIds)
                        }
                    });
                    GoToBattle(_selectedPlayer);
                    ModalController.Instance.CloseModal();
                });*/
            Tracker.Instance?.TrackActionEvent(EventName.pvpTowerChallengePlayer.ToString(), new Dictionary<string, object>()
            {
                {
                    "opponentPower",_selectedPlayer.power
                },
                {
                    "opponentRank",_selectedPlayer.rank
                },
                {
                    "opponentUnitIds",string.Join(",",_selectedPlayer.unitIds ?? new List<string>())
                },
                {
                    "opponentUnitResourceIds",string.Join(",",_selectedPlayer.unitResourceIds ?? new List<string>())
                }
            });
            GoToBattle(_selectedPlayer);
            // ModalController.Instance.CloseModal();
        }

        private async void GoToBattle(PlayerTowerModeData opponent)
        {
            if (opponent == null) return;
            if (Loader != null) Loader.SetActive(true);

            RpcResponseOpponentData opponentData = null;
            if (ServerController.Instance?.RpcClient != null && Common.gameConfig?.Session != null)
            {
                opponentData = await ServerController.Instance.RpcClient.GetOpponentData2(Common.gameConfig.Session, opponent.id);
            }
            if (opponentData == null)
            {
                if (Loader != null) Loader.SetActive(false);
                ModalController.Instance?.ShowAlert("Error", "Invalid player data!");
                return;
            }
            var enemyUnits = new List<UnitConfig>();
            var enemyStats = new PublicStorage() { unitLiveStats = new List<UnitLiveStat>() };
            var oppUnitCount = Game.TowerMode.TowerController.GetAvatarUnitCount(opponent);
            var gearLevels = opponentData.GearLevels != null ? opponentData.GearLevels.ToList() : new List<RpcGearLevel>();
            var oppUnitsList = opponentData.Units != null ? opponentData.Units.ToList() : new List<RpcResource>();

            for (var index = 0; index < oppUnitCount; index++)
            {
                var unitId = Game.TowerMode.TowerController.ResolveCatalogUnitId(opponent, index);
                var userResourceId = Game.TowerMode.TowerController.ResolveUnitInstanceId(opponent, index, unitId);
                var item = Common.gameConfig.Units.FirstOrDefault(x => x?.unitInfo?.id == unitId);
                if (item == null) continue;
                enemyUnits.Add(new UnitConfig(new RpcResource()
                {
                    Id = userResourceId,
                    ResourceId = unitId
                }, item.unitInfo));

                //gen unit live stat
                var liveStat = item.unitInfo.liveStat3(userResourceId, gearLevels);
                var unitResource = oppUnitsList.FirstOrDefault(x => x.Id == userResourceId);
                var unitLiveStat = new UnitLiveStat()
                {
                    hp = liveStat["hp"],
                    atk = liveStat["atk"],
                    spd = liveStat["spd"],
                    eql = liveStat["eql"],
                    id = unitId,
                    star = unitResource?.Star ?? 1,
                    userResourceId = userResourceId,
                };
                enemyStats.unitLiveStats.Add(unitLiveStat);
            }

            //get list card of unit
            var enemyCardList = opponentData.Cards != null
                ? opponentData.Cards.Select(x => x.ResourceId).ToList()
                : new List<string>();

            if (Loader != null) Loader.SetActive(false);

            Common.LoadScene(GameScenes.Game01, new RSLoadSceneData
            {
                initGameData = new RSInitGameData
                {
                    gameMode = GameMode.Tower,
                    map = Common.PickFromEnum<InGameMap>(typeof(InGameMap)),
                    towerData = new RSInitGameDataTower
                    {
                        myUnits = _selectedUnitConfigs,
                        enemyUnits = enemyUnits,
                        myTowerData = Common.gameConfig.Tower.PlayerData,
                        enemyTowerData = opponent,
                        enemyCards = enemyCardList,
                        enemySpecs = enemyStats
                    }
                }
            }, forceClearPersistentAddressable: true);
        }

        public void Exit()
        {
            _throttle.Run(() => { ModalController.Instance?.CloseModal(); });
        }
          public  void HandleOnSelectedUnitChanged(string unitID){
             var index = _selectedUnitConfigs.FindIndex(u => u.unitInfo.id == unitID);
                    if (index > -1)
                    {
                        _selectedUnitConfigs.RemoveAt(index);
                    }
                  _unitSelector.SelectUnits(_selectedUnitConfigs);
                  _unitSelector.EnableSelect();
                  _unitSelector.CanSelect = !HasEnoughUnitSelected;
        }
        private async void HandleOnUnitSelected(UnitConfig config, bool isSelected)
        {
            var hasChanged = false;
            Logger.Info("HandleCardSelect",
                $"{config.unitInfo.id} | {isSelected.ToString()} | {_selectedUnitConfigs.Count}");
            switch (isSelected)
            {
                case true when _selectedUnitConfigs.Count < GameConfig.MAX_UNIT_SELECTION:
                    Logger.Info("HandleCardSelect", $"Adding {config.unitInfo.LocaleDisplayData.name}");
                    _selectedUnitConfigs.Add(config);
                    hasChanged = true;
                    break;
                case false:
                    Logger.Info("HandleCardSelect", $"Removing {config.unitInfo.LocaleDisplayData.name}");
                    var index = _selectedUnitConfigs.FindIndex(u => u.unitInfo.id == config.unitInfo.id);
                    if (index > -1)
                    {
                        _selectedUnitConfigs.RemoveAt(index);
                    }
                    hasChanged = true;
                    break;
                    // default:
                    //     Logger.InvalidInfo("HandleCardSelect", "Cannot add more card!");
                    //     break;
            }

            _unitSelector.CanSelect = _selectedUnitConfigs.Count < GameConfig.MAX_UNIT_SELECTION;

            if (hasChanged)
            {
                _unitSelector.SelectUnits(_selectedUnitConfigs);
                RefreshSelectedUnits();
            if(!_unitSelector.CanSelect)
            {
                _unitSelector.CloseMenu();
              //  _unitSelector.DisableSelect();
            }
                if (HasEnoughUnitSelected) await SaveUnits();
            }
        }

        private void RefreshSelectedUnits()
        {
            for (var index = 0; index < _selectedUnitConfigs.Count; index++)
            {
                var avatar = _unitAvatars.ElementAtOrDefault(index);
                if (avatar == null) continue;
                avatar.unitId = _selectedUnitConfigs.ElementAt(index).unitInfo.id;
            }

            for (var index = _selectedUnitConfigs.Count; index < GameConfig.MAX_UNIT_SELECTION; index++)
            {
                var avatar = _unitAvatars.ElementAtOrDefault(index);
                if (avatar == null) continue;
                avatar.Reset();
            }
        }

        private void RenderMyData()
        {
            var playerData = Common.gameConfig?.Tower?.PlayerData;
            if (playerData == null) return;
            if (_myPlayerDataTile != null)
            {
                _myPlayerDataTile.IsMyTile = true;
                _myPlayerDataTile.PlayerInfo = playerData;
            }

            int myRanking = playerData.rank;
            var accountUnits = Common.gameConfig.AccountUnits ?? new List<UnitConfig>();
            _selectedUnitConfigs = new List<UnitConfig>();
            var myUnitCount = Game.TowerMode.TowerController.GetAvatarUnitCount(playerData);
            for (var i = 0; i < myUnitCount; i++)
            {
                var catalogId = Game.TowerMode.TowerController.ResolveCatalogUnitId(playerData, i);
                var instId = Game.TowerMode.TowerController.ResolveUnitInstanceId(playerData, i, catalogId);
                var match = accountUnits.FirstOrDefault(u => u?.resource?.Id == instId)
                            ?? accountUnits.FirstOrDefault(u => u?.unitInfo?.id == catalogId);
                if (match != null && !_selectedUnitConfigs.Contains(match))
                {
                    _selectedUnitConfigs.Add(match);
                }
            }
            if (rankMyPlayer != null && myRanking > 0)
            {
                rankMyPlayer.text = "#" + myRanking.ToString();
            }

            if (nameMyPlayer != null) nameMyPlayer.text = playerData.name;
            ValidateFlagUI(myRanking);
            _unitSelector?.SelectUnits(_selectedUnitConfigs);
            RefreshSelectedUnits();
        }
        private void ValidateFlagUI(int rank)
        {
            if (imgRightPanel == null || FlatRights == null || FlatRights.Count == 0) return;
            try
            {
                int index = rank switch
                {
                    1 => 0,
                    2 => 1,
                    >= 3 and <= 5 => 2,
                    >= 6 and <= 10 => 3,
                    >= 11 and <= 20 => 4,
                    >= 21 and <= 50 => 5,
                    >= 51 => 6,
                    _ => 6, // Default case
                };
                index = Math.Clamp(index, 0, FlatRights.Count - 1);
                imgRightPanel.gameObject.SetActive(true);
                imgRightPanel.sprite = FlatRights[index];
            }
            catch (Exception e)
            {
                imgRightPanel.gameObject.SetActive(true);
                imgRightPanel.sprite = FlatRights[0];
                UnityEngine.Debug.LogException(e);
            }
        }
        private async Task SaveUnits()
        {
            Loader.SetActive(true);
            try
            {
                await Common.gameConfig.Tower.SavePlayerData(_selectedUnitConfigs);
                var myTileOnLeaderboard =
                    _playerTiles.FirstOrDefault(item =>
                        item.PlayerInfo.id == Common.gameConfig.Tower.PlayerData.id);
                if (myTileOnLeaderboard != null) myTileOnLeaderboard.PlayerInfo = Common.gameConfig.Tower.PlayerData;
                RenderMyData();
                //  RenderUnitSpines();
            }
            catch (Exception e)
            {
                Logger.Exception(e);
            }
            Loader.SetActive(false);
        }

        public void OpenModalTowerRewardList()
        {
            if (ModalController.Instance == null) return;
            OpenLazyModal(
                TowerRewardListModalReference,
                () => _towerRewardListgModal,
                modal => _towerRewardListgModal = modal,
                prefab => ModalController.Instance?.OpenModal(prefab, showPopupAnimation: false));
        }

        #region Lazy load prefabs via UIManager

        private void OpenLazyModal(
            AssetReference modalReference,
            Func<GameObject> getCached,
            Action<GameObject> setCached,
            Action<GameObject> onReady)
        {
            var key = UIManager.ResolveKey(modalReference);
            if (string.IsNullOrEmpty(key))
            {
                var fallback = getCached?.Invoke();
                if (fallback != null) onReady?.Invoke(fallback);
                return;
            }

            var cached = getCached?.Invoke();
            if (cached != null && UIManager.Instance.TryGetCachedPrefab(key, out var activePrefab))
            {
                setCached?.Invoke(activePrefab);
                onReady?.Invoke(activePrefab);
                return;
            }

            if (!UIManager.Instance.TryBeginOpen(key))
            {
                return;
            }

            OpenLazyModalAsync(key, setCached, onReady).Forget();
        }

        private async UniTaskVoid OpenLazyModalAsync(
            string key,
            Action<GameObject> setCached,
            Action<GameObject> onReady)
        {
            GameObject prefab = null;
            try
            {
                prefab = await UIManager.Instance.AcquirePrefabAsync(key);
            }
            finally
            {
                UIManager.Instance.EndOpen(key);
            }

            if (this == null || prefab == null) return;
            setCached?.Invoke(prefab);
            onReady?.Invoke(prefab);
        }

        #endregion

        #region Release Modals
        private void ReleaseModals()
        {
            UIManager.Instance.ReleasePrefab(TowerRewardListModalReference);
            UIManager.Instance.ReleasePrefab(RankRewardModalReference);
            _towerRewardListgModal = null;
            _rankRewardModal = null;
        }

        #endregion
        
        #region DEBUG

        [Button]
        public void FakeModalRewardRanking()
        {
            OpenLazyModal(
                RankRewardModalReference,
                () => _rankRewardModal,
                modal => _rankRewardModal = modal,
                prefab => ModalController.Instance?.OpenModal(prefab, modal =>
                {
                    Debug.Log("CAN CLAIM REWARD TOWER :");
                }, showPopupAnimation: false));
        }


        #endregion 
    }
}