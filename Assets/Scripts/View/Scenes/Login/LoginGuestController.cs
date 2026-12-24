using System;
using System.Collections.Generic;
using Game;
using UnityEngine;
using HaremSeeker.Contracts;

public class LoginGuestController : MonoBehaviour
{
    private string _deviceId;
    private Action<object> _onLoadingCallback; // callback while loading game scene as guest
    private MonoBehaviour _context;
    public async void OnSubmitGuest(bool onRememberMe = true, Action beforeLoad = null, Action afterLoad = null,
        Action<object> onLoading = null, MonoBehaviour context = null, GameObject prefabSelectLang = null)
    {
        if (await Common.RetryConnectInternet(GameScenes.SplashScene)) return;
        _onLoadingCallback = (data) =>
        {
            if (onLoading == null) return;
            try
            {
                onLoading.Invoke(data);
            }
            catch (Exception e)
            {
                Logger.Error(message: e.ToString());
            }   
        };
        _context = context;
        beforeLoad?.Invoke();
        try
        {
            _deviceId = GetDeviceID();
            var session = await ServerController.Instance.Client.AuthenticateDeviceAsync(_deviceId);
            string userName = session.Username;
            if (!userName.StartsWith("RSK_"))
                await ServerController.Instance.Client.UpdateAccountAsync(session, "RSK_" + session.Username,
                    displayName: "RSK_" + session.Username);
            
            Logger.Info("SaveTokensToLocal", $"Saving token to local | {session.ToString()}");
            
            Tracker.Instance.TrackScreenEvent("Login");
            Common.gameConfig.Session = session;
            SaveTokensToLocal(session);
            OnRemember(onRememberMe);
            Debug.Log("Authenticated with Device ID");
            await GQLController.Instance.LoadGame(progressCallback: _onLoadingCallback);
            OnLoggedIn(prefabSelectLang);
        }
        catch (Exception e)
        {
            Debug.LogFormat("Error authenticating with Device ID: {0}", e.Message);
            if (e.Message=="CheckDeleteAccount deleted.")
            {
                ModalController.Instance.ShowConfirm( LanguageKeys.ConfirmRestoreAccount.Text(),
                    LanguageKeys.RestoreAccountContent.Text(),
                    onOk: async () =>
                    {
                        try
                        {
                            var session = await ServerController.Instance.Client.AuthenticateDeviceAsync(_deviceId,
                                vars:new Dictionary<string, string>
                                {
                                    ["undelete"] = "1"
                                });
                        
                            string userName = session.Username;
                            if(!userName.StartsWith("RSK_")) await ServerController.Instance.Client.UpdateAccountAsync(session, "RSK_" + session.Username,displayName:"RSK_" + session.Username);
            
                            Logger.Info("SaveTokensToLocal", $"Saving token to local | {session.ToString()}");
                            Tracker.Instance.TrackScreenEvent("Login");
                            Common.gameConfig.Session = session;
                            SaveTokensToLocal(session);
                            OnRemember(onRememberMe);
                            Debug.Log("Authenticated with Device ID");
                            await GQLController.Instance.LoadGame(progressCallback: _onLoadingCallback);
                            OnLoggedIn();
                        }
                        catch (Exception exception)
                        {
                            Debug.LogError(exception);
                        }
                      
                    }, shouldCloseAfterOk: true,
                    shouldAnimate:false
                );
               // return;
            }
            afterLoad?.Invoke();
        }
    }
    private void SaveTokensToLocal(ISession session)
    {
        Logger.Info("SaveTokensToLocal", $"Saving token to local | {session.ToString()}");

        PlayerPrefs.SetString(PrefKeys.AuthToken, session.AuthToken);
        PlayerPrefs.SetString(PrefKeys.RefreshToken, session.RefreshToken);
    }

    private string GetDeviceID()
    {
        // If the user's device ID is already stored, grab that - alternatively get the System's unique device identifier.
        string deviceId = SystemInfo.deviceUniqueIdentifier;
        // If the device identifier is invalid then let's generate a unique one.
        if (deviceId == SystemInfo.unsupportedIdentifier)
        {
            deviceId = System.Guid.NewGuid().ToString();
        }
        Debug.Log("DeviceID: "+_deviceId);
        return deviceId;
    }

    private void OnRemember(bool value)
    {
        GameSettingsController.Instance.gameSettings.autoLogin = value;
        GameSettingsController.Instance.SaveToLocal();
    }

    private void OnLoggedIn(GameObject prefabSelectLang=null)
    {
        Debug.Log("Logged in successfully!");
        if (Common.gameConfig.getGuideView(1))
        {
            Common.LoadScene(GameScenes.BaseScene, shouldCleanUpAddressable: true, showLoading:false, context: _context, onLoading: _onLoadingCallback);
        }
        else
        {
            if (prefabSelectLang != null)
            {
                ModalController.Instance.OpenModal(prefabSelectLang,modal=>
                {
                    modal.GetComponent<SelectLangSplash>().OpenPanel(() =>
                    {
                        Common.LoadScene(GameScenes.Game01, new RSLoadSceneData()
                        {
                            initGameData = new RSInitGameData()
                            {
                                gameMode = GameMode.Tutorial
                            }
                        }, forceClearPersistentAddressable: true, showLoading: false, context: _context, onLoading: _onLoadingCallback);
                    });
                },showPopupAnimation:false
                ,backdropType:ModalBackdropType.Transparent);
            }
            else
            {
                Common.LoadScene(GameScenes.Game01, new RSLoadSceneData()
                {
                    initGameData = new RSInitGameData()
                    {
                        gameMode = GameMode.Tutorial
                    }
                }, forceClearPersistentAddressable: true, showLoading: false, context: _context, onLoading: _onLoadingCallback);
            }
          
        }
    }
}
