using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NaughtyAttributes;
using Newtonsoft.Json;

using UnityEngine;
using UnityEngine.UI;
using HaremSeeker.Contracts;

public class ArenaRewardController : MonoBehaviour
{
  [Header("UI")]
  [SerializeField] private List<GameObject> iconTicks = new List<GameObject>();
  [SerializeField] private List<Sprite> _frameStatusRewards = new List<Sprite>();
  [SerializeField] private Image imgBtn;
  [SerializeField] private GameObject FXCanCalim;
  [SerializeField] private Canvas canvasIcon;
  [Header("Variable logic")]
  [SerializeField] private bool CanClaim;

  [SerializeField]private int _currentCountMatch=0;
  private async void Start()
  {
    //init sorting layer
    canvasIcon.sortingLayerName = "Modals";
    RenderUI();
  }

  #region UI
  protected async void RenderUI()
  {
    try
    {
      MatchStats matchStatus = await ServerController.Instance.RpcClient.GetMatchStats(Common.gameConfig.Session);
      _currentCountMatch= matchStatus.PvpCounter;
      RenderTickIcon(_currentCountMatch);
      Debug.Log("Current match pvp : "+_currentCountMatch);
    }
    catch (Exception e)
    {
      _currentCountMatch= 0;
      Debug.LogError(e.Message);
    }
   
   // CanClaim = _currentCountMatch >= 3;
   // imgBtn.sprite = CanClaim ? _frameStatusRewards[0] : _frameStatusRewards[1];
  //  FXCanCalim.SetActive(CanClaim);
    Debug.Log("Arena Reward can Claim: "+CanClaim);
  }

  private void RenderTickIcon(int index)
  {
    foreach (var icon in iconTicks)
    {
      icon.SetActive(false);
    }
    for (int i = 0; i < index; i++)
    {
      iconTicks[i].SetActive(true);
    }
  }
  
 
  #endregion
  #region Logic
  
  #endregion

  #region DEBUG

  [Button]
  private void DebugRenderUIClaimReward()
  {
    RenderUI();
  }
  

  #endregion
}

