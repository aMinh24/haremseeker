    using System;
    using System.Collections;
using System.Collections.Generic;
    using NaughtyAttributes;
    using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HaremSeeker.Contracts;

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
        EnsureDevCheatButton();
        EnsureClearDataButton();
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
        NetworkGuard.Default.RecordBlocked("SettingController.OpenURlPolicy", "External URL disabled in offline mode");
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
        await ServerController.Instance.RpcClient.DeleteAccount(Common.gameConfig.Session);
        ModalController.Instance.ShowConfirm(
            LanguageKeys.ConfirmDeleteAccount.Text(),
            LanguageKeys.DeleteAccountContent.Text(),
            onOk: async () =>
            {
              await  ServerController.Instance.RpcClient.DeleteAccount(Common.gameConfig.Session);
             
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

    public void OpenDevCheatPanel()
    {
        SoundManager.Instance?.PlaySfx(SfxClips.Click);
        var preferredFont = version != null ? version.font : textCurrenDisplayName?.font;
        DevResourceCheatPanel.Show(preferredFont);
    }

    public void OnSelectClearData()
    {
        SoundManager.Instance?.PlaySfx(SfxClips.Click);
        ModalController.Instance?.ShowConfirm(
            "CLEAR DATA",
            "Reset all local save data and restart from fresh tutorial?",
            onOk: () =>
            {
                ServerController.Instance?.ClearAllOfflineDataAndRestart();
            },
            shouldCloseAfterOk: true,
            isSystemModal: true
        );
    }

    private void EnsureClearDataButton()
    {
        const string buttonName = "Button ClearData";
        Transform parent = transform.Find("Left Panel");
        if (parent == null && _btnQuitGame != null)
        {
            parent = _btnQuitGame.transform.parent;
        }
        if (parent == null) parent = transform;
        if (parent.Find(buttonName) != null) return;

        var btnGo = new GameObject(buttonName, typeof(RectTransform));
        btnGo.transform.SetParent(parent, false);

        var rt = btnGo.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, 180f);
        rt.sizeDelta = new Vector2(350f, 84f);

        var layoutElement = btnGo.AddComponent<LayoutElement>();
        layoutElement.ignoreLayout = true;

        var img = btnGo.AddComponent<Image>();
        var quitImg = _btnQuitGame != null ? _btnQuitGame.GetComponent<Image>() : null;
        if (quitImg != null && quitImg.sprite != null)
        {
            img.sprite = quitImg.sprite;
            img.type = quitImg.type;
        }
        img.color = new Color(0.50f, 0.14f, 0.14f, 1f);

        var outline = btnGo.AddComponent<UnityEngine.UI.Outline>();
        outline.effectColor = new Color(0.88f, 0.42f, 0.36f, 1f);
        outline.effectDistance = new Vector2(2f, -2f);

        var btn = btnGo.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(OnSelectClearData);

        var labelGo = new GameObject("Label", typeof(RectTransform));
        labelGo.transform.SetParent(btnGo.transform, false);
        var labelRt = labelGo.GetComponent<RectTransform>();
        labelRt.anchorMin = Vector2.zero;
        labelRt.anchorMax = Vector2.one;
        labelRt.offsetMin = new Vector2(10f, 6f);
        labelRt.offsetMax = new Vector2(-10f, -6f);

        var label = labelGo.AddComponent<TextMeshProUGUI>();
        var font = version != null ? version.font : textCurrenDisplayName?.font;
        if (font != null) label.font = font;
        label.text = "CLEAR DATA";
        label.fontSize = 26;
        label.fontStyle = FontStyles.Bold;
        label.alignment = TextAlignmentOptions.Center;
        label.color = new Color(0.98f, 0.94f, 0.90f, 1f);
        label.raycastTarget = false;
    }

    private void EnsureDevCheatButton()
    {
        const string buttonName = "Button DevCheat";
        Transform parent = transform.Find("Left Panel");
        if (parent == null && _btnQuitGame != null)
        {
            parent = _btnQuitGame.transform.parent;
        }
        if (parent == null) parent = transform;
        if (parent.Find(buttonName) != null) return;

        var btnGo = new GameObject(buttonName, typeof(RectTransform));
        btnGo.transform.SetParent(parent, false);

        var rt = btnGo.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, 72f);
        rt.sizeDelta = new Vector2(350f, 96f);

        var layoutElement = btnGo.AddComponent<LayoutElement>();
        layoutElement.ignoreLayout = true;

        var img = btnGo.AddComponent<Image>();
        var quitImg = _btnQuitGame != null ? _btnQuitGame.GetComponent<Image>() : null;
        if (quitImg != null && quitImg.sprite != null)
        {
            img.sprite = quitImg.sprite;
            img.type = quitImg.type;
        }
        img.color = new Color(0.46f, 0.34f, 0.11f, 1f);

        var outline = btnGo.AddComponent<UnityEngine.UI.Outline>();
        outline.effectColor = new Color(0.86f, 0.70f, 0.31f, 1f);
        outline.effectDistance = new Vector2(2f, -2f);

        var btn = btnGo.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(OpenDevCheatPanel);

        var labelGo = new GameObject("Label", typeof(RectTransform));
        labelGo.transform.SetParent(btnGo.transform, false);
        var labelRt = labelGo.GetComponent<RectTransform>();
        labelRt.anchorMin = Vector2.zero;
        labelRt.anchorMax = Vector2.one;
        labelRt.offsetMin = new Vector2(10f, 6f);
        labelRt.offsetMax = new Vector2(-10f, -6f);

        var label = labelGo.AddComponent<TextMeshProUGUI>();
        var font = version != null ? version.font : textCurrenDisplayName?.font;
        if (font != null) label.font = font;
        label.text = "DEV CHEAT (F9)";
        label.fontSize = 26;
        label.fontStyle = FontStyles.Bold;
        label.alignment = TextAlignmentOptions.Center;
        label.color = new Color(0.98f, 0.94f, 0.82f, 1f);
        label.raycastTarget = false;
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
        await ServerController.Instance.RpcClient.UpdateXp(Common.gameConfig.Session, action, new Dictionary<string, object>());
        await GQLController.Instance.GetOwner();
        
        await GameStorage.ReloadResourceByCategory(ResourceCategories.Resource);
        await GameStorage.ReloadResourceByCategory(ResourceCategories.MainHall);
        // await GameStorage.GetMyMainHal(true);
        // await GameStorage.ReloadResourceByCategory(ResourceCategories.BuildingOnMap);
    }
}
