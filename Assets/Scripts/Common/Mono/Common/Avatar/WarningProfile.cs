using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using HaremSeeker.Contracts;

public class WarningProfile : MonoBehaviour
{
    private IApiAccount _apiCurrentAccount;
    public GameObject objButton;
    private bool fisrtClick = false;
    public GameObject ProfileModal;
    public Button btnProfile;
    private async void Start()
    {
        try
        {
            Debug.Log("TypeLogin:"+Common.gameConfig.Owner.typeLogin);
            if(Common.gameConfig.Owner.typeLogin==TypeLogin.Device)
            {
                if (fisrtClick == false)
                {
                    btnProfile.interactable = false;
                    objButton.SetActive(true);
                }
            }
            else
            {
                objButton.SetActive(false);
                btnProfile.interactable = true;
            }
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            throw;
        }
    }
    public void OnSelect()
    {
        ModalController.Instance.ShowConfirm(
            LanguageKeys.CommonNotice.Text(),
            LanguageKeys.LinkAccountNotice.Text(),
            okText: LanguageKeys.CommonCancelBtn.Text(),
            cancelText: LanguageKeys.SettingLinkAccount.Text(),
            onOk: async () =>
            {
                btnProfile.interactable = true;
               fisrtClick = true;
               objButton.SetActive(false); 
               ModalController.Instance.OpenModal(ProfileModal);
            },onCancel:()=>
            {
                Debug.LogError("link account");
               
                UnityThread.executeInLateUpdate(() => Common.LoadScene(GameScenes.Register,new RSLoadSceneData()
                {
                    initSceneData = new RSInitSceneData()
                    {
                        NameInit = "LinkMail"
                    }
                }));
            },shouldCloseAfterOk:true
            
            );
    }
}
