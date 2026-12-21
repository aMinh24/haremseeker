using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class ProfileCustomizeSelectItem : MonoBehaviour
{
    public enum ItemState
    {
        Default,
        Selected
    }

    private ItemState _state;

    public ItemState State
    {
        get
        {
            return _state;
        }

        set
        {
            _state = value;
            OnStateChange(value);
        }
    }

    private void OnStateChange(ItemState value)
    {
        switch (value)
        {
            case ItemState.Default:
                if (!String.IsNullOrEmpty(DefaultSpritePrefix))
                {
                    frame.sprite = GetSprite?.Invoke(DefaultSpritePrefix);
                }
                
                frame.gameObject.SetActive(!String.IsNullOrEmpty(DefaultSpritePrefix));
                
                if(profileCustomizeType == ProfileCustomizeSelect.ProfileCustomizeType.Avatar)
                    StartCoroutine(SetImageOpacity(false));
                
                checkMark.SetActive(false);
                break;
            case ItemState.Selected:
                if (!String.IsNullOrEmpty(ActiveSpritePrefix))
                {
                    frame.sprite = GetSprite?.Invoke(ActiveSpritePrefix);
                }
                
                frame.gameObject.SetActive(!String.IsNullOrEmpty(ActiveSpritePrefix));
                
                if(profileCustomizeType == ProfileCustomizeSelect.ProfileCustomizeType.Avatar)
                    StartCoroutine(SetImageOpacity(true));
        
                checkMark.SetActive(true);
                break;
        }
    }

    public Func<string,Sprite> GetSprite;
    [HideInInspector]
    public string DefaultSpritePrefix;
    [HideInInspector]
    public string ActiveSpritePrefix;
    

    [Header("GameObject")]
    public Image frame;
    public Image image;
    public GameObject checkMark;
    
    public Button btn;

    [Header("Action")] 
    public Action<UserAssetInfoData> OnItemSelected;

    [Header("Data")] 
    public UserAssetInfoData assetInfo;
    public ProfileCustomizeSelect.ProfileCustomizeType profileCustomizeType;

    private bool _renderImageCompleted;
    
    private void Awake()
    {
        btn.onClick.AddListener(() =>
        {
            OnItemSelected?.Invoke(assetInfo);
        });
    }

    public void RenderImage(UserAssetInfoData assetInfo)
    {
        this.assetInfo = assetInfo;
        _renderImageCompleted = false;
        
        Common.setObjOpacity(image.gameObject,0f);
            
        switch (profileCustomizeType)
        {
            case ProfileCustomizeSelect.ProfileCustomizeType.Avatar:
                StartCoroutine(Common.RenderAvatarByIndex(assetInfo.id, image, () =>
                {
                    Common.setObjOpacity(image.gameObject,1f);
                    _renderImageCompleted = true;
                }));
                break;
            case ProfileCustomizeSelect.ProfileCustomizeType.Frame:
                StartCoroutine(Common.RenderAvatarFrameByIndex(assetInfo.id, image, Common.AvatarFrameSize.LG, () =>
                {
                    Common.setObjOpacity(image.gameObject,1f);
                    _renderImageCompleted = true;
                }));
                break;
        }
    }

    private IEnumerator SetImageOpacity(bool isSelected)
    {
        yield return new WaitUntil(() => _renderImageCompleted);

        Common.setObjOpacity(image.gameObject, isSelected ? 0.5f : 1f);
    }
    
    public void UpdateState(int baseId)
    {
        State = assetInfo.id == baseId ? ItemState.Selected : ItemState.Default;
    }
}
