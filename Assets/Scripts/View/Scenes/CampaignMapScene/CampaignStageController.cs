using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Spine;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class CampaignStageController : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    public bool hasRank = false;
    public GameObject Rank;
    public Action<string> OnSelect;
    public Action<CampaignStageV2, CampaignStageController> OnEnter;
    public Action<CampaignStageV2> OnExit;
    public CampaignStageV2 stage;
    public bool isActive = true;
    public Material disabledMaterial;
    public bool isLastRound;
    
    [Header("Stage Node")]
    public Image node;
    public Sprite nodeDefault;
    public Sprite nodeLocked;

    public Sprite nodeBoss0;
    public Sprite nodeBoss1;
    public Sprite nodeBoss2;
    public Sprite nodeBoss3;
    public Sprite nodeBoss4;

    [Header("Mode icons")]
    public List<Image> modeIcons;
    public Sprite defaultModeIcon;
    public Sprite activeModeIcon;
    
    private bool _isPlayed = false;
    // >>>>>>>>>>
    [HideInInspector] public int stageIndex = -1;
    private bool _canPlay = true;
    private Color DISABLED_NODE_COLOR = new Color(0.5294118f, 0.5294118f, 0.5294118f, 1f);
    private Color DEFAULT_NODE_COLOR = new Color(1f, 1f, 1f, 1f);

    public bool DisableMouseEvent = false;
    private readonly Throttle _throttle = new Throttle(1);

    public void SetRank(Sprite sprite = null)
    {
        if (sprite == null)
        {
            hasRank = false;
        }
        Rank.GetComponent<Image>().sprite = sprite;
        hasRank = true;
    }
    
    private void RenderStageImg()
    {
        // var currentSprite = _isPlayed ? nodeDefault : nodeLocked;
        // if (isLastRound)
        // {
        //     node.rectTransform.sizeDelta = new Vector2(250, 250);
        //     var campaignMapList = Common.campaignData.mapsV2.Select(map => map.id).ToList();
        //     var currentMapIndex = campaignMapList.IndexOf(Common.gameConfig.Campaign.CurrentMap.id);
        //     
        //     switch (currentMapIndex)
        //     {
        //         case 0:
        //             if(nodeBoss0)
        //                 currentSprite = nodeBoss0;
        //             break;
        //         case 1:
        //             if(nodeBoss1)
        //                 currentSprite = nodeBoss1;
        //             break;
        //         case 2:
        //             if(nodeBoss2)
        //                 currentSprite = nodeBoss2;
        //             break;
        //         case 3:
        //             if(nodeBoss3)
        //                 currentSprite = nodeBoss3;
        //             break;
        //         case 4:
        //             if(nodeBoss4)
        //                 currentSprite = nodeBoss4;
        //             break;
        //     }
        //
        //     
        //     
        //     node.sprite = currentSprite;
        //     return;
        // }
        
        if (disabledMaterial != null) {
            node.material = isActive ? null:  disabledMaterial;
        } else {
            node.color = isActive ? DEFAULT_NODE_COLOR : DISABLED_NODE_COLOR;
        }
        // node.sprite = currentSprite;
    }
    // private void CheckStageAvailability()
    // {
    //     if (CheckIsBossStage())
    //     {
    //         // Add grayscale filter to node
    //         if (disabledMaterial) {
    //             node.material = isActive ? null:  disabledMaterial;
    //         }else {
    //             node.color = isActive ? DEFAULT_NODE_COLOR : DISABLED_NODE_COLOR;
    //         }
    //         
    //         return;
    //     }
    //     
    //     var sprite = _isPlayed ? nodeDefault : nodeLocked;
    //     
    //     if (!isActive)
    //     {
    //         sprite = nodeLocked;
    //         node.color = new Color32(188,188,188,200);
    //
    //     }
    //     
    //     node.sprite = sprite;
    // }
    private void Awake()
    {
        var nodeGO = gameObject.transform.Find("Node");
        if (nodeGO == null) return;
        node = nodeGO.GetComponent<Image>();
        
        // Get node button component and add click event
        // If node button is not existed, add button component to the node game object
        var nodeButton = nodeGO.GetComponent<Button>();
        if (nodeButton == null)
        {
            nodeButton = nodeGO.gameObject.AddComponent<Button>();
        }
        nodeButton.onClick.AddListener(() =>
        {
            SoundManager.Instance?.PlaySfx(SfxClips.Paper);
            OnPointerClick(null);
        });

    }
    private void Start()
    {
        if (Rank != null) Rank.SetActive(false);
        _canPlay = true;
        RenderStageImg();
        
    }
    private void Update()
    {
        RenderStageImg();
        ShowRankIfAvailable();
    }
    private void ShowRankIfAvailable()
    {
        if (Rank == null) return;
        if (hasRank)
        {
            Rank.SetActive(true);
            return;
        }
        if (Rank.activeSelf)
        {
            Rank.SetActive(false);
        }
        
    }
    public void OnPointerClick(PointerEventData eventData)
    {
        // var _canPlay = Common.gameConfig.Campaign.playerData.currentStageIndex + 1 == stageIndex;
        _canPlay = true;
        // Debug.Log("CampaignStageController/OnPointerClick()=> canPlay=" + _canPlay);
        // Debug.Log("CampaignStageController/OnPointerClick()=> stageIndex=" + stageIndex);
        if (isActive && _canPlay)
        {
            _throttle.Run(() =>
            {
                OnSelect?.Invoke(stage?.id);
            });
        }
    }
    public void SetPlayedModes(Dictionary<CampaignStageMode, bool> playedStateByModes)
    {
        if (modeIcons == null || playedStateByModes == null) return;
        for (var index = 0; index < modeIcons.Count; index++) {
            if (modeIcons[index] == null) continue;
            bool isActive = Common.GetValueOrDefault(playedStateByModes, (CampaignStageMode) index);
            modeIcons[index].sprite = isActive ? activeModeIcon : defaultModeIcon;
        }
        
        _isPlayed = playedStateByModes.Values.ToList().Any(item => item);
    }
    public void OnPointerEnter(PointerEventData eventData)
    {
        if (DisableMouseEvent) return;
        OnEnter?.Invoke(stage, this);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (DisableMouseEvent) return;
        OnExit?.Invoke(stage);
    }
}

