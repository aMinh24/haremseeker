    using System;
    using System.Collections;
using System.Collections.Generic;
    using NaughtyAttributes;
    using TMPro;
using HaremSeeker.Offline;
using UnityEngine;

public class SettingController : MonoBehaviour
{
    public TextMeshProUGUI version;

    public GameObject ModalChangeName;
    public GameObject ModalChangePass;
    public GameObject GOlinkAcc;
    [SerializeField] private GameObject _btnQuitGame;
    
    [Header("AccountSeeting Tab")] public TMP_Text textCurrenDisplayName;
    private void Awake()
    {
        version.text = Application.version;
        ResetDisplayName();
    }

    private void Start()
    {
        Init();
#if UNITY_EDITOR
        _btnQuitGame.SetActive(true);
#else
        if (Application.platform == RuntimePlatform.WindowsPlayer ||
            Application.platform == RuntimePlatform.OSXPlayer ||
            Application.platform == RuntimePlatform.LinuxPlayer)
        {
            // Game is running on a PC platform
            _btnQuitGame.SetActive(true);
        }
        else if (Application.platform == RuntimePlatform.IPhonePlayer ||
                 Application.platform == RuntimePlatform.Android)
        {
            // Game is running on a mobile platform
            _btnQuitGame.SetActive(false);
        }
        else
        {
            // Game is running on an unknown platform
            _btnQuitGame.SetActive(false);
        }
#endif
    }

    public void OpenModalRename()
    {
        ModalController.Instance.OpenModal(ModalChangeName,onModalSpawned: modal =>
        {
            var controller = modal.GetComponent<ChangeNameController>();
            controller.AfterReName+=ResetDisplayName;
        },showPopupAnimation:false);
    }
    
    public void Logout()
    {
        ModalController.Instance.ShowConfirm(
            LanguageKeys.CommonConfirmBtn.Text(),
            LanguageKeys.LogOutNotice.Text(),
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
    public void Close()
    {
        ModalController.Instance.CloseModal();
    }

    private void Init()
    {
        if (Common.gameConfig.Owner.typeLogin == TypeLogin.Device)
        {
            GOlinkAcc.SetActive(true);
        }
        else
        {
            GOlinkAcc.SetActive(false);
        }
    }
    public void ResetDisplayName()
    {
        textCurrenDisplayName.text = Common.gameConfig.Owner.name;
    }
    public void OpenURlPolicy()
    {
        SoundManager.Instance.PlaySfx(SfxClips.Click);
        OfflineNetworkGuard.Default.RecordBlocked("SettingController.OpenURlPolicy", "External URL disabled in offline mode");
        Debug.Log("[Offline] External privacy policy link disabled in offline mode.");
    }

    public void OpenModalChangePass()
    {
        SoundManager.Instance.PlaySfx(SfxClips.Click);
        ModalController.Instance.OpenModal(ModalChangePass,showPopupAnimation:false);
    }
    public async void OpenURlDeleteAccount()
    {
        SoundManager.Instance.PlaySfx(SfxClips.Click);
        await ServerController.Instance.Rpc.DeleteAccount(Common.gameConfig.Session);
        ModalController.Instance.ShowConfirm(
            LanguageKeys.ConfirmDeleteAccount.Text(),
            LanguageKeys.DeleteAccountContent.Text(),
            onOk: async () =>
            {
              await  ServerController.Instance.Rpc.DeleteAccount(Common.gameConfig.Session);
             
              //LOGOUT
              await GQLController.Instance.Logout();
              Debug.Log("Logged out, navigating");
              QuitController.Instance.isConfirming = false;
              UnityThread.executeInLateUpdate(() => Common.LoadScene(GameScenes.SplashScene));
            }, shouldCloseAfterOk: true
        );
    }
    
    public void OnSelectLinkAccount()
    {
        ModalController.Instance.ShowConfirm(
            LanguageKeys.CommonNotice.Text(),
            LanguageKeys.LinkAccountNotice.Text(),
            okText: LanguageKeys.SettingLinkAccount.Text(),
            cancelText: LanguageKeys.CommonCancelBtn.Text(),
            onOk: async () =>
            {
                Debug.LogError("link account");
               
                UnityThread.executeInLateUpdate(() => Common.LoadScene(GameScenes.Register,new RSLoadSceneData()
                {
                    initSceneData = new RSInitSceneData()
                    {
                        NameInit = "LinkMail"
                    }
                }));
            },onCancel:()=>
            {
              
            },shouldCloseAfterOk:true
            
        );
    }

    public void OnSelectQuitGame()
    {
        Application.Quit();
#if UNITY_EDITOR
        // Dừng chế độ chơi nếu đang chạy trong Unity Editor
        UnityEditor.EditorApplication.isPlaying = false;
#endif
        
        
    }
    [Button]
    public async void Add50XP()
    {
        AddCustomXp(UpdateXPKeys.Demo50XP);
    }
    
    private async void AddCustomXp(string action)
    {
        if (!ServerController.IsDevServer) return;
        await ServerController.Instance.Rpc.UpdateXp(Common.gameConfig.Session, action, new Dictionary<string, object>());
        await GQLController.Instance.GetOwner();
        
        await GameStorage.ReloadResourceByCategory(ResourceCategories.Resource);
        await GameStorage.ReloadResourceByCategory(ResourceCategories.MainHall);
        // await GameStorage.GetMyMainHal(true);
        // await GameStorage.ReloadResourceByCategory(ResourceCategories.BuildingOnMap);
    }
}
