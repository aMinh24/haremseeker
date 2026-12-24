using UnityEngine;
using System.Collections.Generic;
using TMPro;
using System.Linq;
using System;
using Game;
using NaughtyAttributes;
using UnityEngine.Serialization;
using HaremSeeker.Contracts;

public class TowerModeSceneController : MonoBehaviour
{
    [Button]
    private async void TestAction()
    {
        print("hello");
        Common.LoadScene(GameScenes.BaseScene);
    }
    
    [Header("Leaderboard config (MUSTN'T CHANGE)")]
    public static string LEADERBOARD_ID = "tower-mode";
    public int MAX_NEAR_PLAYER = 30;

    [Header("Challenger list")]
    public Transform list;
    public GameObject playerDataPrefab;
    [FormerlySerializedAs("myData")] public PlayerTowerInfo myDataTile;
    public GameObject ListLoader;
    // [Header("My data")]
    // public GameObject Wrapper;
    // public TextMeshProUGUI rank;
    // public TextMeshProUGUI power;
    // public ArenaSpineList spineListRenderer;
    // [Header("Modal prefabs")]
    public GameObject TowerModeRankingModal;
    // public GameObject SelectTowerModeUnitsModal;
    // [Header("Other UI")]
    public GameObject Loader;

    // >>>>>>>>> 

    private List<UnitConfig> _units;
    [HideInInspector] public List<PlayerTowerInfo> playerComponents;
    private readonly Throttle _throttle = new Throttle(1);

    private async void Start()
    {
        ListLoader.SetActive(true);
        Loader.SetActive(true);

        if (Common.gameConfig.Tower.PlayerData == null && !(await Common.gameConfig.Tower.GetPlayerData()))
        {
            ModalController.Instance.ShowAlert(
                LanguageKeys.DialogUnknownErrorTitle.Text(), 
                LanguageKeys.DialogUnknownErrorMsg.Text(), 
                onOk: () => {
                    UnityThread.executeInUpdate(Exit);
                },
                okText: "Return");
            return;
        }
        
        RenderPlayers(await Common.gameConfig.Tower.GetClosestTowerPlayers());
        //RenderMyData();
        Loader.SetActive(false);
        
        OpenTutorialModal();
    }

    public void OpenTowerModeRankingModal()
    {
        TowerModeRankingModal.SetActive(true);
    }
    public void CloseTowerModeRankingModal()
    {
        TowerModeRankingModal.SetActive(false);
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
        foreach(var record in players)
        {
            var playerDataGO = Instantiate(playerDataPrefab, list);
            var renderer = playerDataGO.GetComponent<PlayerTowerInfo>();

            renderer.playerInfo = record;
            renderer.isActive = GameConfig.IsMe(record.id);
            if (!GameConfig.IsMe(record.id)) {
                renderer.OnSelectForBattle = StartChallenge;
            }
            playerComponents.Add(renderer);
        }
        ListLoader.SetActive(false);
    }

    private void StartChallenge(PlayerTowerModeData player) {
        ModalController.Instance.ShowConfirm(LanguageKeys.ArenaDialogExitRoomTitle.Text(), $"{LanguageKeys.TowerModeDialogChallengeMsg.Text()} {player.name}?", 
        okText: LanguageKeys.CommonYesBtn.Text(), cancelText: LanguageKeys.CommonNoBtn.Text(), onOk: () => {
            Tracker.Instance.TrackActionEvent(EventName.pvpTowerChallengePlayer.ToString(), new Dictionary<string, object>()
            {
                {
                    "opponentPower",player.power
                },
                {
                    "opponentRank",player.rank
                },
                {
                    "opponentUnitIds",string.Join(",",player.unitIds)
                },
                {
                    "opponentUnitResourceIds",string.Join(",",player.unitResourceIds)
                }
            });
            GoToBattle(player);
            ModalController.Instance.CloseModal();
            
        });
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

        Common.LoadScene(GameScenes.Game01, new RSLoadSceneData {
            initGameData = new RSInitGameData {
                gameMode = GameMode.Tower,
                map = Common.PickFromEnum<InGameMap>(typeof(InGameMap)),
                towerData = new RSInitGameDataTower {
                    myUnits = _units,
                    enemyUnits = enemyUnits,
                    myTowerData= Common.gameConfig.Tower.PlayerData,
                    enemyTowerData = opponent,
                    enemyCards = enemyCardList,
                    enemySpecs = enemyStats
                }
            }
        }, forceClearPersistentAddressable: true);
    }

    // private async  void RenderMyData()
    // {
    //     
    //     myDataTile.playerInfo = Common.gameConfig.Tower.PlayerData;
    //     
    //     Wrapper.SetActive(true);
    //     rank.text = myDataTile.playerInfo.rank.ToString();
    //     power.text = myDataTile.playerInfo.power.ToString();
    //
    //     RenderUnitSpines();
    // }
    //
    // private void RenderUnitSpines() 
    // {
    //     try
    //     {
    //         var myUnits = new List<UnitConfig>();
    //         if (Common.gameConfig.Tower.PlayerData.unitIds.Any())
    //         {
    //             myUnits.AddRange(
    //                 Common.gameConfig.Tower.PlayerData.unitIds
    //                     .Select(unitId => Common.gameConfig.AccountUnits
    //                         .First(x => x.unitInfo.id == unitId)));
    //         }
    //         _units = myUnits;
    //     }
    //     catch (Exception e)
    //     {
    //         Logger.Exception(e);
    //         _units = new List<UnitConfig>();
    //     }
    //     spineListRenderer.RenderUnits(_units);
    // }
    
    public void Exit()
    {
        _throttle.Run(() =>
        {
            Common.LoadScene(GameScenes.BaseScene);    
        });
    }
    
    // public void OpenUnitSelector() {
    //     _throttle.Run(() =>
    //     {
    //         ModalController.Instance.OpenModal(SelectTowerModeUnitsModal, onBeforeModalSpawn: (modal) => {
    //             var controller = modal.GetComponent<SelectTowerModeUnitsModal>();
    //             controller.RenderUnits(_units);
    //             controller.OnSave = SaveUnits;
    //         });    
    //     });
    // }

    private async void SaveUnits(List<UnitConfig> units)
    {
        Loader.SetActive(true);

        try
        {
            await Common.gameConfig.Tower.SavePlayerData(units);
            var myTileOnLeaderboard = playerComponents.FirstOrDefault(item => item.playerInfo.id == Common.gameConfig.Tower.PlayerData.id);
            myTileOnLeaderboard.playerInfo = Common.gameConfig.Tower.PlayerData;
            myDataTile.playerInfo = Common.gameConfig.Tower.PlayerData;
          //  RenderUnitSpines();
        } catch(Exception e) {
            Logger.Exception(e);
        }
        Loader.SetActive(false);
    }

}