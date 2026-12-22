using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BaseTutorial;
using DG.Tweening;
using Spine.Unity;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MissonNewbieChest : MonoBehaviour
{
    [SerializeField] private GameObject _objChest;
    [SerializeField] private TMP_Text textChest;
    [SerializeField]private TMP_Text textNameFeature;
    [SerializeField] private Transform GroupItem;
    [SerializeField] private Transform parentGr_1;
    [SerializeField] private Transform parentGr_2;
    [SerializeField] private RewardItem _prefabItem;
    [SerializeField] private Image imgIcon;
    [SerializeField] private List<DetailFeatureReward> _features = new();
    [SerializeField] private TMP_Text textContentFeatureMode;
    [SerializeField] SkeletonGraphic skeletonAnimationLock;
    [SerializeField] private Button _btnActionChes;

    public List<Reward> rewards;
//debug
    [SerializeField] private float duration = 0.4f;
    public event Action OnComplete;
    public event Action OnFadeIn;
    public event Action OnFadeOut;
    public event Action OnSequendFadeOutIn;
    private int stepChest = 0;
    
    
    public void openChest()
    {
        //sound fx show reward
        SoundManager.Instance.PlaySfx(SfxClips.ClaimRewardTutorial);
        _objChest.SetActive(true);
        textChest.gameObject.SetActive(true);
        GroupItem.gameObject.transform.localScale = new Vector3(0, 0, 0);
        textChest.text = LanguageKeys.NewbieChest.Text();
    }

    private void Start()
    {
        _btnActionChes.onClick.AddListener(OnSelect);
       
    }

    private void OnDisable()
    {
        _btnActionChes.onClick.RemoveAllListeners();
    }

    public void OnSelect()
    {
        try
        {
            StartCoroutine(OnSelectCoroutine());
        }
        catch (Exception e)
        {
            if (_btnActionChes != null)
            {
                _btnActionChes.onClick.RemoveAllListeners();
                _btnActionChes.onClick.AddListener(() =>
                {
                    OnComplete?.Invoke();
                    ModalController.Instance?.CloseModal();
                });
            }
            Debug.LogException(e);
        }
    }

    private IEnumerator OnSelectCoroutine()
    {
            SetDataToFeatureRewards();
            SoundManager.Instance?.PlaySfx(SfxClips.ClaimResource);

            switch (stepChest)
            {
                case 0:
                    RenderReward(rewards);
                    if (_objChest != null) _objChest.SetActive(false);
                    if (textChest != null) textChest.gameObject.SetActive(false);
                    if (GroupItem != null) GroupItem.gameObject.transform.localScale = new Vector3(1, 1, 1);
                    var btnLabel0 = _btnActionChes != null ? _btnActionChes.gameObject.GetComponentInChildren<TMP_Text>() : null;
                    if (btnLabel0 != null) btnLabel0.text = LanguageKeys.CommonClaimRewardBtn.Text();
                    break;
                case 1:
                    if (_features == null || _features.Count <= 0)
                    {
                        OnFadeOut?.Invoke();
                        OnComplete?.Invoke();
                        yield break;
                    }
                    OnSequendFadeOutIn?.Invoke();
                    yield return new WaitForSeconds(duration);
                    var btnLabel1 = _btnActionChes != null ? _btnActionChes.gameObject.GetComponentInChildren<TMP_Text>() : null;
                    if (btnLabel1 != null) btnLabel1.text = LanguageKeys.CommonUnLock.Text();
                    RenderFeature(_features[0]);
                    break;
                case 2:
                    if (_features == null || _features.Count <= 1)
                    {
                        OnFadeOut?.Invoke();
                        OnComplete?.Invoke();
                        yield break;
                    }
                    OnSequendFadeOutIn?.Invoke();
                    yield return new WaitForSeconds(duration);
                    if (textNameFeature != null) textNameFeature.gameObject.SetActive(true);
                    var btnLabel2 = _btnActionChes != null ? _btnActionChes.gameObject.GetComponentInChildren<TMP_Text>() : null;
                    if (btnLabel2 != null) btnLabel2.text = LanguageKeys.CommonUnLock.Text();
                    RenderFeature(_features[1]);
                    break;
                default:
                    OnFadeOut?.Invoke();
                    Logger.Info("@dnntung: EHeheheheh completed");
                    OnComplete?.Invoke();
                    break;
            }

            stepChest++;
    }
    public void RenderFeature(DetailFeatureReward detailF)
    {

        //sound fx show reward
        SoundManager.Instance.PlaySfx(SfxClips.ClaimRewardTutorial);
        StartCoroutine(IeRenderFeature(detailF));
    }

    private IEnumerator IeRenderFeature(DetailFeatureReward detailF)
    {
        _objChest.SetActive(false); // icon chest
        GroupItem.gameObject.SetActive(false); // group reward rsc (iron . . .)
        skeletonAnimationLock.gameObject.SetActive(false);
        textChest.gameObject.SetActive(false); //text title name 
        imgIcon.gameObject.SetActive(true);
        
        imgIcon.sprite = detailF.icon;
        textChest.text = detailF.GetNameByLang();
        
        if (detailF.contentData != "")//feature game mode have content
        {
            textContentFeatureMode.gameObject.SetActive(true); //text content use by scrip game mode
            textContentFeatureMode.text = detailF.contentData;
           
            imgIcon.gameObject.SetActive(true); //big icon center (game mode)
        }
        else//feature like quest . . .
        {
            textContentFeatureMode.gameObject.SetActive(false);
            textChest.gameObject.SetActive(true); //text title name 
            
        }
        
        skeletonAnimationLock.gameObject.SetActive(true);
        SoundManager.Instance.PlaySfx(SfxClips.UnLockChain);
        skeletonAnimationLock.AnimationState.SetAnimation(0, "idle", true);
        yield return new WaitForSeconds(0.7f);
        //sound fx unLock chain
        
        skeletonAnimationLock.AnimationState.SetAnimation(0, "break", false);
    }
    private void SetDataToFeatureRewards()
    {
        try
        {
            var features = Common.BaseTutorialMissionContentData?.Features?.CurrentLang;
            if (features == null || _features == null) return;
            foreach (var data in features)
            {
                if (data == null) continue;
                var featureReward = _features.FirstOrDefault(i => i != null && int.TryParse(i.id, out var fid) && fid == data.id);
                if (featureReward != null) featureReward.contentData = data.content;
            }
        }
        catch (Exception e)
        {
            Debug.LogException(e);
        }
    }
    private void RenderReward(List<Reward> rewards)
    {
        if (rewards == null || _prefabItem == null) return;
        StartCoroutine(IeRenderReward(rewards));
    }

    private IEnumerator IeRenderReward(List<Reward> rewards)
    {
        int counterItem = 0;
        for (int i = 2; i < rewards.Count; i++) //no render 2 reward (feature)
        {
            RewardItem rewardObject=null;

            Transform tempParent = counterItem < 3 ? parentGr_1 : parentGr_2;
            try
            {
                rewardObject = Instantiate(_prefabItem, tempParent);
                
                var rewardBlock = rewardObject.GetComponent<RewardItem>();
                rewardObject.gameObject.SetActive(true);
                rewardObject.transform.localScale = Vector3.zero;
                rewardBlock.SetData(rewards[i]);
                
                // Apply DoTween effect
                counterItem++;
                rewardObject.transform.DOScale(Vector3.one, 0.4f).SetEase(Ease.OutBack);
            }
            catch (Exception e)
            {
                Debug.LogError($"Error setting reward data: {e.Message}");
               
            }
        
            yield return new WaitForSeconds(0.2f);
        }
    }
    
    
}
