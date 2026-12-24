using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DG.Tweening;
using Newtonsoft.Json;
using PolyAndCode.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HaremSeeker.Contracts;


public enum RewardHeroState
{
   
    Init,
    Claim,
    Claimed
}

public class RewardHeroItem : MonoBehaviour,ICell
{
    public GameObject iconNotice;
    public GameObject resourceItemTopPrefabs;
    public Transform  resourceTopTrans;
    public GameObject resourceItemBottomPrefabs;
    public Transform  resourceBottomTrans;
    public TextMeshProUGUI levelHero;
    public GameObject levelHeroGroup;
    public GameObject lockImage;
    public List<Image> listLineImage; 
    public GameObject claimButton;
    public List<ResourceHeroItem> resourceHeroItems;
    public GameObject Loader;
    
    public Transform DescriptionTrans;
    public GameObject DescriptionItem;
    public List<GameObject> DescriptionObjectList;
        
    private RpcAchievement _Reward;
    public RpcAchievement Reward
    {
        get
        {
            return _Reward;
        }
        set
        {
            _Reward = value;
        }
    }

    public bool IsMoving = false;
    private RectTransform _itemRTF;
    private RewardHeroState _state;

    public RewardHeroState State
    {
        set
        {
            _state = value;
            OnStateChange();
        }
        get
        {
            return _state;
        }
    }

    public int slotPosition;
    public GameObject Fx;
    public GameObject FxClaimReward;
    private void OnStateChange()
    {
        switch (State)
        {
            case RewardHeroState.Init:
                Fx.SetActive(false);
                
                claimButton.GetComponent<Button>().interactable = true;
                iconNotice.SetActive(false);
                foreach (var resource in resourceHeroItems)
                {
                    resource.CheckIconActive(false);
                }
                break;
            case RewardHeroState.Claim:
                Fx.SetActive(true);
                
                claimButton.GetComponent<Button>().interactable = true;
                iconNotice.SetActive(true);
                foreach (var resource in resourceHeroItems)
                {
                    resource.CheckIconActive(false);
                }

                break;
            case RewardHeroState.Claimed:
                Fx.SetActive(false);
              
                
                // claimButton.SetActive(false);
                claimButton.GetComponent<Button>().interactable = false;
                iconNotice.SetActive(false);
                foreach (var resource in resourceHeroItems)
                {
                    resource.CheckIconActive(true);
                }
                
                break;
        }
    }
    
    private void Awake()
    {
        _itemRTF = GetComponent<RectTransform>();
        
        var button = claimButton.GetComponent<Button>();
        
        //set event to claim reward
        button.onClick.AddListener(async () =>
        {
            // Loader.SetActive(true);
            SoundManager.Instance.PlaySfx(SfxClips.ClaimReward);
            FxClaimReward.SetActive(true);
            claimButton.GetComponent<Button>().interactable = false;

            await ClaimResourceHandle(() =>
            {
                claimButton.GetComponent<Button>().interactable = true;
            });
            
            // Loader.SetActive(false);
        });
    }
    public bool CheckCanClaim()
    {
        string idAsString = Reward.Id;
       
        int idAsInt = Convert.ToInt32(idAsString);
        if (idAsInt <= Common.gameConfig.Owner.wallet.level)
        {
            State = RewardHeroState.Claim;
            return true;
        }
        else
        {
            State = RewardHeroState.Init;
            return false;
        }
    }
       
    public void SetData()
    {

        foreach (var line in listLineImage)
        {
            if (CheckCanClaim())
            {
                lockImage.SetActive(false);
                claimButton.SetActive(true);
                iconNotice.SetActive(true);
                SetNoticeIconCanvas();
                line.color = new Vector4(1.0f, 1.0f, 1.0f, 1.0f);
            }
            else
            {
                lockImage.SetActive(true);
                claimButton.SetActive(false);
                iconNotice.SetActive(false);
                line.color = new Vector4(1.0f, 1.0f, 1.0f, 0.3f);
            }
        }

        // claimButton.SetActive(CheckCanClaim());
        // levelHeroGroup.SetActive(!CheckCanClaim());
        
        levelHero.text = Reward.Id;
        List<Reward> rewards = null;
        var rawRewards = Reward.Rewards?.Trim();
        if (!string.IsNullOrEmpty(rawRewards) && rawRewards.StartsWith("["))
        {
            try
            {
                rewards = JsonConvert.DeserializeObject<List<Reward>>(rawRewards);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"RewardHeroItem: failed to parse Rewards: {e.Message}");
            }
        }
        if (rewards == null) rewards = new List<Reward>();
        
        for (int i = 0; i < rewards.Count; i++)
        {
            // if (rewards[i].Id == "R-02")
            // {
            //     print("Rewarzd " + $"{Reward.Id}"  + JsonConvert.SerializeObject(rewards[i].Quantity));
            // }
            var existed = resourceHeroItems.Find(item => item.id == rewards[i].Id);
            if (existed)
            {
                existed.SetData(rewards[i].Id,rewards[i].Quantity);
            }
            else
            {
                if (i < 4)
                {
                    var resource = Instantiate(resourceItemTopPrefabs, resourceTopTrans).GetComponent<ResourceHeroItem>();
                    resource.SetData(rewards[i].Id,rewards[i].Quantity);    
                    resourceHeroItems.Add(resource);
                }
                else
                {
                    //not render reward building slot
                    string breakString = "MSLT";
                    if (rewards[i].Id.Contains(breakString)) continue;
                 
                    var resource = Instantiate(resourceItemBottomPrefabs, resourceBottomTrans).GetComponent<ResourceHeroItem>();
                    resource.SetData(rewards[i].Id,rewards[i].Quantity);    
                    resourceHeroItems.Add(resource);

                }
            }
        }
        
        resourceItemTopPrefabs.SetActive(false);
        resourceItemBottomPrefabs.SetActive(false);
        
        
        // Description
        
        foreach (var child in DescriptionObjectList)
        {
            Destroy(child);
        }
        DescriptionObjectList.Clear();

        string[] descriptionList = null;
        var rawDesc = Reward.Description?.Trim();
        if (!string.IsNullOrEmpty(rawDesc) && rawDesc.StartsWith("["))
        {
            try
            {
                descriptionList = JsonConvert.DeserializeObject<string[]>(rawDesc);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"RewardHeroItem: failed to parse Description: {e.Message}");
            }
        }
        
        if (descriptionList?.Length > 0)
        {
            foreach (var s in descriptionList)
            {
                var row = Instantiate(DescriptionItem,DescriptionTrans);
                row.SetActive(true);
                
                DescriptionObjectList.Add(row);
                
                var text = row.transform.Find("Text")?.GetComponent<TextMeshProUGUI>();
            
              

                try
                {
                 
                    var locateContent = ((LanguageKeys)Enum.Parse(typeof(LanguageKeys), s)).Text();
                 
                    if (!string.IsNullOrEmpty(locateContent))
                    {
                        if (text != null) text.text =  locateContent;
                    }
                    
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                }
                
            }
        }
    }

    private void SetNoticeIconCanvas()
    {
        if (iconNotice.GetComponent<Canvas>() != null || iconNotice.activeSelf != true) return;
        
         var canvas = iconNotice.AddComponent<Canvas>();
        
     //    canvas.overrideSorting = true;
      //   canvas.sortingLayerName = "Modals";
      //   canvas.sortingOrder = 6;
    }
    
    public async Task ClaimResourceHandle(Action onClaimFailed = null)
    {
        try
        {
            var rs = await ServerController.Instance.RpcClient.ClaimHeroLevelAchievement(Common.gameConfig.Session, Reward.Id);

            if (rs.ToList().Any())
            {
                State = RewardHeroState.Claimed;
                await GameStorage.ReloadResourceByCategories(new List<ResourceCategories>(){
                    ResourceCategories.Resource,
                    ResourceCategories.Map_Slot,
                    ResourceCategories.MainHall,
                    ResourceCategories.BuildingOnMap
                });
            }
            else
            {
                throw new Exception("fail");
            }
        }
        catch (Exception e)
        {
            onClaimFailed?.Invoke();
            
            ModalController.Instance.ShowAlert(
                "Error",
                "Claim failed! Please try again."
            ); 
        }
    }
    public void CompleteMoving()
    {
        IsMoving = false;
    }

    public void moveLeft(int step = 1, bool animate = true)
    {
        doMove(true, step, animate);
    }

    public void moveRight(int step = 1, bool animate = true)
    {
        
        doMove(false, step, animate);
    }

    public void doMove(bool isLeft, int step = 1, bool animate = true)
    {
        if (IsMoving) return;
        IsMoving = true;

        var anchorX = _itemRTF.anchoredPosition.x + (545 * step);
        if (isLeft) anchorX = _itemRTF.anchoredPosition.x - (545 * step);

        if (!animate)
        {
            _itemRTF.anchoredPosition = new Vector2(anchorX, _itemRTF.anchoredPosition.y);
            IsMoving = false;
            return;
        }

        var tweenerCore = _itemRTF.DOAnchorPosX(anchorX, 0.1f).SetEase(Ease.Linear);
        tweenerCore.onComplete = CompleteMoving;
    }

    
}
