using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using NaughtyAttributes;
using UnityEngine;
using System.Linq;
using dnntung.Tutorial;
using Game;
using HaremSeeker.Offline;
using UnityEngine.Rendering;

public class BaseBuildingController : MonoBehaviour
{
    [Button]
    private void UpgradeLevel()
    {
        addCustomXp(UpdateXPKeys.Demo50XP);
    }
    
    private static async void addCustomXp(string action)
    {
        if (!ServerController.IsDevServer) return;
        await ServerController.Instance.Rpc.UpdateXp(Common.gameConfig.Session, action, new Dictionary<string, object>());
        await GQLController.Instance.GetOwner();
        print(Common.gameConfig.Owner.wallet.level);
    }
    
    [Button]
    private void RestartScene()
    {
        Common.LoadScene(GameScenes.BaseScene);
    }
    
    [Header("Filters")]
    public Volume BlurringFilter;

    [Header("Controllers")]
    public BuildingSlotsController buildingSlotsController;
    public GameLoading gameLoading;
    public ColorAnimate blackBG;
    public MainScreenControllers mainScreenControllers;
    [SerializeField] private BattleGuide battleGuide;

    public const string MAINHALLSLOTID = "0,0";
    private DateTime _lastReloadTime = DateTime.Now;
    private const int MaxDelayReload = 30;
    public GameObject PopUpLevelUp;

    [Header("GameLoading")] 
    public GameLoadingController gameLoadingController;
    
    [Header("Tutorial")] 
    public ModalCurrentMissionTutorial modalCurrentMissionTutorial;

    public event Action<bool> ValidateGameReadinessEvent;
    
    private bool _initLoad = true;

    private bool _gameLoaded;
    
    private void SetTutorialComponentActive(bool isActive)
    {
        if (mainScreenControllers != null)
        {
            mainScreenControllers.TryGetComponent<TutorialSignalHandler>(out var tutorialSignalHandler);
            if (tutorialSignalHandler != null)
                tutorialSignalHandler.enabled = isActive;
        }
        
        if(modalCurrentMissionTutorial!= null)
            modalCurrentMissionTutorial.gameObject.SetActive(isActive);
    }
    
    public void Awake()
    {
        //Tutorial
        SetTutorialComponentActive(false);
        
        if (gameLoadingController != null)
        {
            gameLoadingController.OnGameLoaded = () =>
            {
                if (mainScreenControllers != null) mainScreenControllers.CheckHeroLevel();
                // Tutorial
                SetTutorialComponentActive(true);
            };
        }
        
        print("base building controller awake!");
        GameStorage.AddRefreshEvent(RefreshDataEvent);
        
        // Common.gameConfig.flag_baseSceneFirstLoad = true;
    }

    // TODO: handle re-fetch data if exception occur
    public async void Start()
    {
        if (SoundManager.Instance != null) SoundManager.Instance.PlayBgMusic(BgAudios.Main);
        
        StartCoroutine(AutoReload());
        if (gameLoading != null) gameLoading.gameObject.SetActive(true);
        
        if (
            gameLoadingController != null &&
            gameLoadingController.gameLoading != null &&
            !Common.gameConfig.isGameLoaded
        )
        {
            SetGameLoading();
        }
        
        await Reload();

        CloseGameLoadingAfterTimeout();
    }
    
    private const float GameLoadingWaitingTimeout = 3f;
    private const float OfflineLoadingDismissRealtimeSec = 2.5f;
    
    public void CloseGameLoadingAfterTimeout()
    {
        StartCoroutine(IE_CloseGameLoading());
    }

    private IEnumerator IE_CloseGameLoading()
    {
        var loadingGo = gameLoading != null ? gameLoading.gameObject : null;
        var blackBgGo = gameLoadingController != null && gameLoadingController.blackBG != null
            ? gameLoadingController.blackBG.gameObject
            : null;

        yield return new WaitForSecondsRealtime(OfflineLoadingDismissRealtimeSec);

        if (!_gameLoaded)
        {
            SetGameLoading(true);
        }

        // Failsafe: GameLoadingController.CheckAndDestroyGameLoading destroys only the GameLoading component
        // (leaving the curtain GameObject alive forever if Hide() stalled in batchmode/low-FPS frames).
        if (gameLoadingController != null)
        {
            gameLoadingController.StopAllCoroutines();
        }
        if (loadingGo != null && loadingGo.activeInHierarchy)
        {
            if (gameLoading != null)
            {
                gameLoading.StopAllCoroutines();
            }
            loadingGo.SetActive(false);
        }

        if (blackBgGo != null && blackBgGo.activeSelf)
        {
            blackBgGo.SetActive(false);
        }

        ModalController.Instance?.ClearLoading();
        MouseMgr.SetVisible(true);

        if (!Common.gameConfig.isGameLoaded)
        {
            Common.gameConfig.isGameLoaded = true;
            gameLoadingController?.OnGameLoaded?.Invoke();
        }
    }
    
    public void SetGameLoading(bool isLoadedFromAnotherScene = false)
    {
        if (!isLoadedFromAnotherScene)
        {
            StartCoroutine(gameLoading.Show());
        }
        
        gameLoadingController.SetGameLoading(isLoadedFromAnotherScene);
        _gameLoaded = true;
    }
    
    public static async Task Reload()
    {
        var rs = await GameStorage.ReloadResourceByCategory(ResourceCategories.BaseScene);
        /*Common.ClearCache();*/
    }

    public static async Task ReloadBuildingById(string userResourceId)
    {
        await GameStorage.ReloadResourceItemById(ResourceCategories.BuildingOnMap, userResourceId);
    }
    
    public static async Task ReloadBuildingByIdAndResources(string userResourceId)
    {
        await Task.WhenAll(new List<Task>()
        {
            GameStorage.ReloadResourceItemById(ResourceCategories.BuildingOnMap,userResourceId),
            GameStorage.ReloadResourceByCategories(new List<ResourceCategories>()
            {
                ResourceCategories.Resource
            })
        });
    }
    
    private IEnumerator AutoReload()
    {
        while (true)
        {
            var duration = DateTime.Now.Subtract(_lastReloadTime);
            if (duration.TotalSeconds >= MaxDelayReload)
            {
                var objs = GameObject.FindGameObjectsWithTag("ModalSpawner");
                var obj = objs.LastOrDefault();
                if (obj is null)
                {
                    yield return new WaitForSeconds(MaxDelayReload);
                    continue;
                }

                var childCount = obj.transform.childCount;
                var valid = (childCount == 0 || (childCount == 1 &&
                                                  obj.transform.GetChild(0).GetComponent<BuildingActionPopup>() is not null));

                if (valid)
                {
                    print("AutoReload");
                    Reload();
                }
            }
            yield return new WaitForSeconds(MaxDelayReload);
        }
    }
    
    public void setBuildingVisible(string slotId, bool isVisible)
    {
        buildingSlotsController.SetBuildingVisible(slotId, isVisible);
    }

    public void addFakeBuilding(BuildingSlotController selectedBuildingSlot, RpcResource buildingData)
    {
        var gameStorage = Common.gameConfig.GameStorage;
        var buildingMapData = gameStorage.BuildingsOnMap;
        buildingData.Slot = selectedBuildingSlot.slotId;
        
        buildingMapData.Add(buildingData.Id, buildingData);
        
        SoundManager.Instance.PlaySfx(SfxClips.DropBuilding);
        
        selectedBuildingSlot.baseBuildingController.RefreshUI();
    }
    
    public void removeFakeBuilding(BuildingSlotController selectedBuildingSlot, RpcResource buildingData)
    {
        var gameStorage = Common.gameConfig.GameStorage;
        var buildingMapData = gameStorage.BuildingsOnMap;
        if (!buildingMapData.ContainsKey(buildingData.Id)) return;
        var selectedBuildingData = buildingMapData[buildingData.Id];
        if (!selectedBuildingData.Equals(buildingData)) return;
        buildingMapData.Remove(buildingData.Id);
        selectedBuildingSlot.baseBuildingController.RefreshUI();
    }
    
    
    #region init reload resource events

    public void RefreshUI()
    {
        if (Logger.EnableVerboseLogs) print("Base scene > refreshUI");
        buildingSlotsController.RenderAvailableBuildingSlots();

        _lastReloadTime = DateTime.Now;
    }

    private void RefreshDataEvent(List<ResourceCategories> categories)
    {
        if (
            categories.Contains(ResourceCategories.MainHall) && 
            Common.gameConfig.isGameLoaded
            )
        {
            buildingSlotsController.CheckNewOpenSlots(
                Common.gameConfig.GameStorage.MainHall.Slots.ToList()    
            );
        }
        
        if (categories.Contains(ResourceCategories.BuildingOnMap))
        {
            if (Logger.EnableVerboseLogs) print("RefreshDataEvent >>> base building");
            RefreshUI();
        }
      
        // disable game loading
        // if(
        //     gameLoadingController.gameLoading != null &&
        //     Common.gameConfig.isGameLoaded
        // )
        //     gameLoadingController.SetGameLoading(true);
    }

    private void OnDestroy()
    {
        GameStorage.RemoveRefreshEvent(RefreshDataEvent);
        Common.battleGuideAction = null;

        _gameLoaded = false;
    }

    
    #endregion
    
}
