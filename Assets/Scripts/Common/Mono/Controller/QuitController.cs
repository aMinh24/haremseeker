using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
public class QuitController : MonoBehaviour
{

    public static bool isAllowToQuit = true;

    public static QuitController Instance
    {
        get;
        private set;
    }
    public GameObject OverridingSceneController = null;
    public bool isConfirming = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        isAllowToQuit = true;
    }

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(this);
        }
    }






    // private void Update()
    // {
    //     if (Input.GetKeyDown(KeyCode.Escape) && OverridingSceneController == null)
    //     {
    //         Logger.Info("QuitController", "Requesting exit game");
    //         QuitGame();
    //     }
    // }
    public void QuitGame(bool forced = false)
    {
        if (!forced && isConfirming) return;
        if (ModalController.Instance == null)
        {
            ServerController.Instance?.CleanUp();
            Common.QuitApplication(true);
            return;
        }

        isConfirming = true;
        ModalController.Instance.ShowConfirm(
            LanguageKeys.DialogQuitGameTitle.Text(),
            LanguageKeys.DialogQuitGameMsg.Text(),
            () =>
                {
                    Tracker.Instance?.TrackActionEvent(EventName.applicationClosed.ToString());
                    Logger.Info("QuitGame", "Exiting");

                    ServerController.Instance?.CleanUp();
                    Common.QuitApplication(true);
                },
            () =>
                {
                    isConfirming = false;
                }, 
            okText: LanguageKeys.CommonYesBtn.Text(), cancelText: LanguageKeys.CommonNoBtn.Text(),
            isSystemModal: true
        );
    }

    private void OnApplicationQuit()
    {
        ServerController.Instance?.CleanUp();
    }

    public void ResetDialog()
    {
        isConfirming = false;
    }

    private static bool WantsToQuit()
    {
        return isAllowToQuit;
    }

    [RuntimeInitializeOnLoadMethod]
    private static void RunOnStart()
    {
        Application.wantsToQuit += WantsToQuit;
    }
    
    
}