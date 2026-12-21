using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

public class PendingInviteChat : MonoBehaviour
{  
    public MainScreenControllers MainController;
        private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(this);
        }
    }

    public void CoutdownPrediction(int secondLeft)
    {
            Sequence sq = DOTween.Sequence();
            sq.AppendInterval(secondLeft);
            sq.OnComplete(() => 
            {
                TurnNotifyPrediction(true);
            });
            sq.Play();
    }
    public void TurnNotifyPrediction(bool isOn)
    {
        if(MainController != null)
        {
        MainController.predictionBtn.needNotify = isOn;
        }
    }
    public static PendingInviteChat Instance
    {
        get;
        private set;
    }
    private Dictionary<string, Sequence> Pendings = new Dictionary<string, Sequence>();

    public void CountDownPending(string userID, Action OnStart, Action OnEnd){
        if(!Pendings.ContainsKey(userID)){
                   OnStart?.Invoke();
       Pendings.Add(userID,DOTween.Sequence().AppendInterval(GameConfig.ARENA_CHALLENGE_TIMEOUT_DURATION_IN_SEC).OnComplete(() => {
  Common.gameConfig.Arena.RemoveFriendMatchRequest(userID);
            OnEnd?.Invoke();
            Pendings.Remove(userID);
        }));
        }else{
            Debug.LogError("double userid");
        }
    }
       public void ClearPendingSequence(string userID){
            if(!Pendings.ContainsKey(userID)) return;
            Pendings[userID].Kill();
            Pendings.Remove(userID);
        }
}
