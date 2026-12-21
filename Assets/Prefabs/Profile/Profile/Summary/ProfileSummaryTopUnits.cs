using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HaremSeeker.Offline;
using Spine.Unity;
using TMPro;
using UnityEngine;
public class ProfileSummaryTopUnits : MonoBehaviour
{
    [Header("UI")] 
    public TextMeshProUGUI displayUnitName;
    public TextMeshProUGUI totalGamePlayed;

    public Transform unitAvatarListTrans;
    public GameObject unitAvatarPrefab;
    
    [Header("Data")] 
    private RpcAccountStats _AccountStats;
    public RpcAccountStats AccountStats
    {
        get
        {
            return _AccountStats;
        }

        set
        {
            _AccountStats = value;
            if (gameObject.activeSelf && value != null)
            {
                SetUnitsSummary();
            }
        }
    }
    public List<PlayerAvatar> unitAvatarList = new List<PlayerAvatar>(){};
    
    [Header("Spine")]
    [SerializeField]public Transform unitSkeletonTrans;
    [SerializeField]private GameObject skeletonUnitPrefab;
    
    private SkeletonGraphic skeletonUnit;
    private SpineAnimator unitSA;
    private GameObject _currentUnitGO;
    private string animName = null;

    const int DisplayUnitCount = 3;
    
    private void OnEnable()
    {
        if(AccountStats != null )
            SetUnitsSummary();
       
    }

    public void SetUnitsSummary()
    {
        if (AccountStats.TopUnits.ToList().Count != 0)
        {
            for (int i = 0; i < DisplayUnitCount; i++)
            {
                if (unitAvatarList.Count < DisplayUnitCount)
                {
                    var unitAvatar = Instantiate(unitAvatarPrefab,unitAvatarListTrans).GetComponent<PlayerAvatar>();
                   
                    unitAvatar.gameObject.SetActive(true);
                
                    unitAvatarList.Add(unitAvatar);
                }
            
            
                var topUnit = AccountStats.TopUnits.ToList()[i] ?? null;
            
                StartCoroutine(Common.RenderUnitAvatar(topUnit?.ResourceId,unitAvatarList[i].avatar));
            
            }

            SetUnitHighLight(AccountStats.TopUnits.ToList().First() ?? null);
        }

    }

    public void SetUnitHighLight(RpcTopUnit topUnit)
    {
        var unitConfig = Common.gameConfig.AccountUnits.Find(unit => unit.unitInfo.id == topUnit?.ResourceId);
        displayUnitName.text = unitConfig.unitInfo.LocaleDisplayData.name;
        totalGamePlayed.text = topUnit.TotalMatch.ToString();
        RenderUnit(unitConfig);
        

    }
    
    private void skeletonLoaded(string asset, string data, SkeletonDataAsset skeletonDataAsset)
    {
        unitSA = new SpineAnimator(skeletonDataAsset, this.transform, true);
        unitSA.SetAnimation("idle");
        unitSA.setSkin(0);
        unitSA.Reload(); 
        
        /*.GetComponent<RectTransform>().position = new Vector3(
            unitAvatar.GetComponent<RectTransform>().position.x,
            unitAvatar.GetComponent<RectTransform>().position.y,
            0f
        );*/
        skeletonUnit.skeletonDataAsset = unitSA.skeletonDataAsset;
        animName = unitSA.skeletonAnimation.AnimationState.ToString();
        skeletonUnit.AnimationState.SetAnimation(0, animName, true);
    }

    
    private void RenderUnit(UnitConfig unitConfig)
    {
        if (_currentUnitGO == null)
        {
            _currentUnitGO = Instantiate(skeletonUnitPrefab);
            _currentUnitGO.transform.SetParent(unitSkeletonTrans);
            _currentUnitGO.SetActive(true);
            // Debug.Log("khoa size:"+_currentUnitGO.t);
             _currentUnitGO.transform.localScale = new Vector3(2.5f, 2.5f, 2.5f);
            // _currentUnitGO.transform.position= new Vector3(-0.04116821f, -216f,0f);
            // RectTransform unitRT = _currentUnitGO.GetComponent<RectTransform>();
            // unitRT.anchoredPosition = new Vector3(-0.04116821f, -216f,0f);
           
            skeletonUnit = _currentUnitGO.GetComponent<SkeletonGraphic>();
            StartCoroutine(Common.loadSkeleton(unitConfig.unitInfo.skeletonAssetUri, skeletonLoaded));
            _currentUnitGO.transform.localPosition =  new Vector3(-0.04116821f, -216f,0f);
         
        }
    }
}
