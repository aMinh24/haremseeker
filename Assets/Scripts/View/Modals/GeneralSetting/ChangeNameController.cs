using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ChangeNameController : MonoBehaviour
{
    public TMP_InputField InputName;
    public Image iconStatus;
    public GameObject WarningError;
    public Action AfterReName;
    [SerializeField] private Sprite iconErrorName;
    void Start()
    {
        InputName.text = Common.gameConfig.Owner.name;
    }

    public async void Submit()
    {
        SoundManager.Instance.PlaySfx(SfxClips.Click);
        var displayName = InputName.text;
        try
        {
            Common.isValidUsername(displayName);
            var userName = Common.gameConfig.Owner.userName;
            await ServerController.Instance.Client.UpdateAccountAsync(Common.gameConfig.Session, username: userName,
                displayName: displayName);
            await GQLController.Instance.ReloadOwner();
          //  Debug.Log("khoa log:"+Common.gameConfig.Owner.name+"/"+Common.gameConfig.Owner.userName);
            AfterReName?.Invoke();
            await GameStorage.ReloadResourceByCategory(ResourceCategories.UserInfo);
            Common.gameConfig.Arena.PlayerData.name = displayName;
            CloseModal();
        }
        catch (Exception e)
        {
            iconStatus.enabled = true;
            iconStatus.sprite = iconErrorName;
            WarningError.SetActive(true);
        }
    }

    public void CloseModal()
    {
        SoundManager.Instance.PlaySfx(SfxClips.Click);
        ModalController.Instance.CloseModal();
    }
   
}
//validate input name
//show status name 
//event button submit
//event close modal
