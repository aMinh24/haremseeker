using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NaughtyAttributes;

public class AccountSettingsModalController : MonoBehaviour
{
    [Button]
    private async void TestAction()
    {
        var serverConfig = await GameStorage.GetServerConfig();
        print(serverConfig.debugUsers);
    }

    [Header("Avatar UI")]
    public Image currentAvatar;
    public Transform avatarListTF;
    public GameObject avatarPrefab;
    [Header("Forms")]
    public ChangeNameForm changeNameForm;
    [Header("Info UI")]
    public TextMeshProUGUI displayName;
    public TextMeshProUGUI email;
    public TextMeshProUGUI level;
    [Header("Other")]
    public GameObject Loader;
    public GameObject AvatarListLoader;
    public GameObject TestXpBox;

    private bool _isLoaded = false;
    private AvatarInfoData _currentAvatarConfig = null;
    private List<AccountAvatar> _avatars = new List<AccountAvatar>();

    private void Awake()
    {
        Loader.SetActive(false);
        SetupDebugMenu();
    }

    private async void SetupDebugMenu()
    {
        TestXpBox.SetActive(false);
        TestXpBox.SetActive(await GameStorage.IsInDebugMode());
    } 
    
    private IEnumerator Start()
    {
        Loader.SetActive(true);

        Task.Run(async () =>
        {
            await GQLController.Instance.ReloadOwner();
        });
        
        RenderAvatars();
        RenderInfo();
        yield return new WaitUntil(() => _isLoaded);
        
        Loader.SetActive(false);
    }
    private void RenderInfo()
    {
        displayName.text = Common.gameConfig.Owner.name;
        email.text = Common.CensoreEmail(Common.gameConfig.Owner.email);
        level.text = $"Level: {Common.gameConfig.Owner.wallet.level} - Exp: {Common.gameConfig.Owner.wallet.xp}";
        RenderAvatar();
    }
    public void Logout()
    {
        ModalController.Instance.ShowConfirm(
           "Confirm",
           "Your progress and purchases will be saved and can be accessed by re-signing in.",
           async () =>
           {
               Debug.Log("Logging out");
               await GQLController.Instance.Logout();
               Debug.Log("Logged out, navigating");
               QuitController.Instance.isConfirming = false;
               UnityThread.executeInLateUpdate(() => Common.LoadScene(GameScenes.SplashScene));
           },
           isSystemModal: true
       );
    }
    public void ChangeName()
    {
        Debug.Log("Change name func triggered");
        // ModalController.Instance.ShowAlert("Error", "Feature not available!");
        
        changeNameForm.gameObject.SetActive(true);
        changeNameForm.onNameChanged = () => {
            UserAvatarMgr.Instance.LoadData();
            displayName.text = Common.gameConfig.Owner.name;
        };
        changeNameForm.Init();
    }
    public void ChangePassword()
    {
        Debug.Log("Change password func triggered");
        ModalController.Instance.ShowAlert("Error", "Feature not available!");
    }
    public void Exit()
    {
        // ModalController.Instance.CloseModal(gameObject);
        Common.LoadScene(GameScenes.BaseScene);
    }
    private void RenderAvatar()
    {
        StartCoroutine(Common.RenderAvatarByIndex(Common.gameConfig.Owner.avatarGame, currentAvatar, () =>
        {
            _isLoaded = true;
        }));
    }

    
    private void RenderAvatars()
    {
        AvatarListLoader.SetActive(true);
        foreach (AvatarInfoData avatar in Common.gameConfig.AvailableGameAvatars)
        {
            GameObject obj = Instantiate(avatarPrefab, avatarListTF);
            AccountAvatar controller = obj.GetComponent<AccountAvatar>();
            controller.onSelect = HandleOnSelectAvatar;
            controller.Render(avatar);
            _avatars.Add(controller);
        }
        AvatarListLoader.SetActive(false);
    }
    private void UpdateAvatarList()
    {
        _avatars.ForEach(item => item.UpdateSelectStatus());
    }
    private async void HandleOnSelectAvatar(AvatarInfoData config, Action cb = null)
    {
        if (Common.gameConfig.Owner.avatarGame == config.id) return;
        AvatarListLoader.SetActive(true);
        try
        {
            await GQLController.Instance.UpdateOwnerData(Common.gameConfig.Owner.name, avatarId: config.id, 0);
            
            Tracker.Instance.TrackActionEvent(EventName.changeAvatar.ToString(), new Dictionary<string, object>()
            {
                {"avatarId",config.id}
            });
        }
        catch (Exception) { }

        RenderAvatar();
        if (UserAvatarMgr.Instance != null)
        {
            UserAvatarMgr.Instance.LoadData();
        }
        UpdateAvatarList();
        AvatarListLoader.SetActive(false);

        cb?.Invoke();
    }

    private async void AddCustomXp(string action)
    {
        if (!ServerController.IsDevServer) return;
        await ServerController.Instance.RpcClient.UpdateXp(Common.gameConfig.Session, action, new Dictionary<string, object>());
        await GQLController.Instance.GetOwner();
        
        await GameStorage.ReloadResourceByCategory(ResourceCategories.Resource);
        await GameStorage.ReloadResourceByCategory(ResourceCategories.MainHall);
        // await GameStorage.GetMyMainHal(true);
        // await GameStorage.ReloadResourceByCategory(ResourceCategories.BuildingOnMap);

        RenderInfo();
    }

    public void Add2XP()
    {
        AddCustomXp(UpdateXPKeys.WinPve);
    }
    
    public async void Add5XP()
    {
        AddCustomXp(UpdateXPKeys.FirstRoguelikeOfDay);
    }
    
    public async void Add50XP()
    {
        AddCustomXp(UpdateXPKeys.Demo50XP);
    }
    
    public async void StopTutorial()
    {
        Common.gameConfig.GameStorage.gameGuideState = 8;
        Common.gameConfig.GameStorage.gameModeUnlockedIndex = 4;
        Common.gameConfig.finishTutorial();
        Common.gameConfig.GameStorage.tutorialArenaCompleted = true;
        Common.gameConfig.GameStorage.tutorialTowerCompleted = true;
        Common.gameConfig.GameStorage.tutorialRougeLikeCompleted = true;
        Common.gameConfig.GameStorage.tutorialWaveDefenseCompleted = true;
        await GameStorage.Save();
    }

}