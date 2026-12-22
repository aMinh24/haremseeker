using System;
using System.Collections;
using System.Collections.Generic;
using Newtonsoft.Json;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.U2D;
using UnityEngine.UI;

public class ProfileCustomizeSelect : MonoBehaviour
{
    public enum ProfileCustomizeType
    {
        Avatar,
        Frame
    }
    
    [Header("Inputs")]
    public ProfileCustomizeType profileCustomizeType;
    public string DefaultSpritePrefix;
    public string ActiveSpritePrefix;

    public Transform itemListTrans;
    public GameObject Loader;
    
    [Header("Prefabs")] 
    public GameObject profileCustomizeSelectItem;

    [Header("Data")]
    private List<ProfileCustomizeSelectItem> _profileCSIList = new List<ProfileCustomizeSelectItem>(){};
    
    private int _currentUserAssetId
    {
        get
        {
            switch (profileCustomizeType)
            {
                case ProfileCustomizeType.Avatar:
                    return Common.gameConfig.Owner.avatarGame;
                case ProfileCustomizeType.Frame:
                    return Common.gameConfig.Owner.avatarFrame;
                default:
                    return -1;
            }
        }   
    }

    public SpriteAtlas profileSprites;

    [Header("Action")] public Action OnItemSelected;

    public List<Image> ReferenceAssets;
        
    public void Start()
    {
        RenderUI();
    }

    public List<T> GetData<T>() where T : UserAssetInfoData, new()
    {
        List<T> assetList = new List<T>();

        switch (profileCustomizeType)
        {
            case ProfileCustomizeType.Avatar:
                if (Common.gameConfig?.AvailableGameAvatars != null)
                {
                    foreach (var item in Common.gameConfig.AvailableGameAvatars)
                    {
                        assetList.Add(item as T);
                    }
                }

                break;
            case ProfileCustomizeType.Frame:
                if (Common.gameConfig?.AvailableGameAvatarFrames != null)
                {
                    foreach (var item in Common.gameConfig.AvailableGameAvatarFrames)
                    {
                        assetList.Add(item as T);
                    }
                }
                break;
            default:
                break;
        }

        return assetList;
    }
    
    public void RenderUI()
    {
        var assetList = GetData<UserAssetInfoData>();
        Loader.SetActive(true);
        if (assetList != null && assetList.Count > 0)
        {
            foreach (var asset in assetList)
            {
                var item = Instantiate(profileCustomizeSelectItem, itemListTrans).GetComponent<ProfileCustomizeSelectItem>();
                
                item.profileCustomizeType = profileCustomizeType;
                item.OnItemSelected = HandleOnSelectItem;

                item.GetSprite = GetSprite;

                item.DefaultSpritePrefix = DefaultSpritePrefix;
                item.ActiveSpritePrefix = ActiveSpritePrefix;
                
                item.RenderImage(asset);
                
                _profileCSIList.Add(item);
            }

            UpdateAssetListStatus(_currentUserAssetId);
        }
        Loader.SetActive(false);
    }

    public async void HandleOnSelectItem(UserAssetInfoData userAssetInfo)
    {
        if (_currentUserAssetId == userAssetInfo.id) return;

        UpdateAssetListStatus(userAssetInfo.id);

        // await GameStorage.ReloadResourceByCategory(ResourceCategories.Xp);
       
        try
        {
            switch (profileCustomizeType)
            {
                case ProfileCustomizeType.Avatar:
                    await GQLController.Instance.UpdateOwnerData(
                        Common.gameConfig.Owner.name, 
                        avatarId: userAssetInfo.id
                    );

                    Tracker.Instance?.TrackActionEvent(EventName.changeAvatar.ToString(), new Dictionary<string, object>()
                    {
                        {"avatarId",userAssetInfo.id}
                    });
                    if (Common.gameConfig?.Arena?.PlayerData != null) Common.gameConfig.Arena.PlayerData.avatarGame = userAssetInfo.id;
                    break;
                case ProfileCustomizeType.Frame:
                    await GQLController.Instance.UpdateOwnerData(
                        Common.gameConfig.Owner.name, 
                        Common.gameConfig.Owner.avatarGame,
                        avatarFrameId: userAssetInfo.id
                    );

                    Tracker.Instance?.TrackActionEvent(EventName.changeAvatarFrame.ToString(), new Dictionary<string, object>()
                    {
                        {"avatarFrameId",userAssetInfo.id}
                    });
                    if (Common.gameConfig?.Arena?.PlayerData != null) Common.gameConfig.Arena.PlayerData.avatarFrame = userAssetInfo.id;
                    break;
            }

            OnItemSelected?.Invoke();
            UpdateAssetListStatus(userAssetInfo.id);
            UpdateReferenceAsset();
        }
        catch (Exception e) { }
        
        await GameStorage.ReloadResourceByCategory(ResourceCategories.UserInfo);
       
    }

    private void UpdateAssetListStatus(int assetId)
    {
        _profileCSIList.ForEach(item =>
        {
            item.UpdateState(assetId);
        });
    }

    private void UpdateAssetStatus(int assetId)
    {
        var found = _profileCSIList.Find(item => item != null && item.assetInfo != null && item.assetInfo.id == _currentUserAssetId);
        found?.UpdateState(assetId);
    }

    private void UpdateReferenceAsset()
    {
        if (ReferenceAssets?.Count > 0)
        {
            ReferenceAssets.ForEach(asset =>
            {
                switch (profileCustomizeType)
                {
                    case ProfileCustomizeType.Avatar:
                        StartCoroutine(Common.RenderAvatarByIndex(_currentUserAssetId, asset));
                        break;
                    case ProfileCustomizeType.Frame:
                        StartCoroutine(Common.RenderAvatarFrameByIndex(_currentUserAssetId, asset, Common.AvatarFrameSize.LG));
                        break;
                }
            });
        }
    }

    public Sprite GetSprite(string spriteName)
    {
        return Common.GetSpriteFromSpriteAtlas(profileSprites, spriteName);
    }

}
