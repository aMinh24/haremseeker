using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using Newtonsoft.Json;

public class UserAvatarMgr : MonoBehaviour
{
    // public Image src;
    public PlayerAvatar playerAvatar;
    public new TextMeshProUGUI name;
    public new TextMeshProUGUI level;
    public static UserAvatarMgr Instance {get; private set;}

    // Start is called before the first frame update
    
    private void Awake()
    {
        if (Instance == null) {
            Instance = this;
        }
        
        GameStorage.AddRefreshEvent(RefreshDataEvent);
        
        if (GQLController.Instance is null) return;
        if (!GQLController.Instance.IsUserDataLoaded) return;
        LoadData();
        
    }

    public async void LoadData()
    {
        if(Common.gameConfig.Owner != null) name.text = Common.gameConfig?.Owner.name;
        
        playerAvatar.RenderAvatar(
            Common.gameConfig.Owner.avatarGame,
            Common.gameConfig.Owner.avatarFrame
        );
        
        // StartCoroutine(Common.RenderAvatarByIndex(Common.gameConfig.Owner.avatarGame, src));
        if(level is not null)  level.text = Common.gameConfig.Owner.wallet.level.ToString();
    }
    
    private void RefreshDataEvent(List<ResourceCategories> categories)
    { 
        if (categories.Contains(ResourceCategories.UserInfo))
        {
            print("RefreshDataEvent avtar " + JsonConvert.SerializeObject(categories));
            print("RefreshDataEvent >>>");
        
            LoadData();
        }
        else if(categories.Contains(ResourceCategories.Xp))
        {
            if(level is not null)  level.text = Common.gameConfig.Owner.wallet.level.ToString();
        }
        
      
    }
    
    private void OnDestroy()
    {
        GameStorage.RemoveRefreshEvent(RefreshDataEvent);
    }
}
