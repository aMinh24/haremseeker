using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class ChangePassController : MonoBehaviour
{
    public TMP_InputField inputCurrentPass;
    public TMP_InputField inputNewPass;
    public TMP_Text textLogError;

    private void Start()
    {
        textLogError.gameObject.SetActive(false);
    }

    public async void SubmitChangePass()
    {
        string currentPass = inputCurrentPass.text;
        string newPass = inputNewPass.text;
        if (  !validatePass(inputCurrentPass.text)|| !validatePass(inputNewPass.text) )
        {
            ShowError("Password not incorrect*");
            return;
        }
        
        try
        {
            Debug.Log("Doing change password: currentPass="+currentPass+"/NewPass:"+newPass);
            bool rs = await ServerController.Instance.RpcClient.ChangePassword(Common.gameConfig.Session,currentPass,newPass);
            if (rs)
            {
                ModalController.Instance.ShowAlert(LanguageKeys.RoguelikeDialogLeaveWarningMsg.Text(),
                    LanguageKeys.ChangePasswordSuccess.Text(),shouldAnimate:false
                    ,onOk: async () =>
                    {
                        //logOut
                        Debug.Log("Logging out");
                        await GQLController.Instance.Logout();
                        Debug.Log("Logged out, navigating");
                        QuitController.Instance.isConfirming = false;
                        UnityThread.executeInLateUpdate(() => Common.LoadScene(GameScenes.SplashScene));
                    });
                
                
            }
            else
            {
                ModalController.Instance.ShowAlert(LanguageKeys.BrokkrForgeGearFailedResult.Text(),
                    LanguageKeys.ChangePasswordFail.Text(),shouldAnimate:false);
            }
        }
        catch (Exception e)
        {
            ModalController.Instance.ShowAlert(LanguageKeys.BrokkrForgeGearFailedResult.Text(),
                e.Message,shouldAnimate:false);
            Logger.Exception(e);
        }
      
    }


    private bool validatePass(string pass)
    {
        if (string.IsNullOrEmpty(pass))
        {
            return false;
        }
        return true;
    }

    private void ShowError(string message)
    {
        textLogError.gameObject.SetActive(true);
        textLogError.text = message;
    }

    public void CloseModal()
    {
        ModalController.Instance.CloseModal();
    }
}
