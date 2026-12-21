
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using Spine;
using Spine.Unity;
using TMPro;
using UnityEngine;
using DG.Tweening;
public class RewardController : MonoBehaviour
{
    public RewardItem PrefabItem;
    public Transform _list;
    [HideInInspector] public Task onOk = null;
    public TextMeshProUGUI title;
    public TextMeshProUGUI clickbtn;

    [SerializeField] private SkeletonGraphic _spine;
    private List<GameObject> _rewardObject = new List<GameObject>();

    

    private void Awake()
     {
        if(_spine != null){
         float duration = _spine.AnimationState.GetCurrent(0).Animation.Duration / _spine.timeScale;
        Sequence sq = DOTween.Sequence();
        sq.Insert(duration * 0.75f, _list.GetComponent<CanvasGroup>().DOFade(1, 0.5f));
        sq.Insert(duration * 0.75f, title.DOFade(1,0.5f));
        sq.Insert(duration * 0.75f, clickbtn.DOFade(1, 0.5f));
        sq.Play();
        }
    }



    public void SetUpReward(JArray Rewards, bool IsWaitForAnim = false)
    {
        foreach (JObject resource in Rewards)
        {
            Reward rq = new Reward(){
             Id = resource["resource_id"].ToString(),
             Quantity = (int)resource["quantity"]
            };
            RewardItem reward = Instantiate(PrefabItem,_list);
            reward.gameObject.SetActive(true);
            reward.SetData(rq);
            _rewardObject.Add(reward.gameObject);
        }
    }
    public void Ok()
    {
        if (onOk is null) return;
        if (!onOk.IsCompletedSuccessfully)
        {
            onOk.RunSynchronously();
        }
    }
}
