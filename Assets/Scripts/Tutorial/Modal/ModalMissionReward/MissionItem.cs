using System;
using System.Collections;
using System.Collections.Generic;
using Spine.Unity;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

public class MissionItem : MonoBehaviour
{
    [SerializeField] private Image Icon;
    [SerializeField] private TMP_Text TextNameRsc;
    [SerializeField] private TMP_Text TextContent;
    [SerializeField] private GameObject _objBuildingSlot;
    [SerializeField] SkeletonGraphic skeletonAnimationSlot;
    [SerializeField] SkeletonGraphic skeletonAnimationLock;
    [SerializeField] private ParticleSystem FxClaimBuildSlot;
    [SerializeField] private TMP_Text textNameFeature;
    private void Awake()
    {
        skeletonAnimationSlot.gameObject.SetActive(false);
    }


    /// <summary>
    /// render TYPE RESOURCE LIKE : iron, gold . . .
    /// </summary>
    /// <param name="idReward"></param>
    /// <param name="quantity"></param>
    /// <param name="hideQuantity"></param>
    public void SetDataItem(string idReward, int quantity,bool hideQuantity=true)
    {
        // Set initial state of UI elements
        TextContent.gameObject.SetActive(false);
        _objBuildingSlot.SetActive(false);
        TextNameRsc.gameObject.SetActive(true);
        Icon.gameObject.SetActive(true);
        
        // Start the coroutine to render the reward icon
        StartCoroutine(RenderRewardIcon(idReward));

        // Determine the content string based on hideQuantity
        string content = hideQuantity==false?quantity+" "+Common.GetResourceName(idReward):Common.GetResourceName(idReward);
        TextNameRsc.text = content;
    }
    /// <summary>
    /// render FEATURE ICON (QUEST, GACHA BUILDING, MODE ARENA . . .)
    /// </summary>
    /// <param name="img"></param>
    /// <param name="text"></param>
    /// <param name="scale"></param>
    /// Sprite img, string textNameRsc,float scale=1,string textContent=""
    public void SetDataItem(DetailFeatureReward FeatureUnLock,float scale=1)
    {
        StartCoroutine(IeSetDataItemFeature(FeatureUnLock,scale));
    }

    private IEnumerator IeSetDataItemFeature(DetailFeatureReward FeatureUnLock,float scale=1)
    {
        if (FeatureUnLock == null) yield break;
        if (skeletonAnimationSlot != null) skeletonAnimationSlot.gameObject.SetActive(false);
        if (_objBuildingSlot != null) _objBuildingSlot.SetActive(false);
        if (Icon != null)
        {
            Icon.gameObject.SetActive(true);
            Icon.sprite = FeatureUnLock.icon;
            Icon.gameObject.transform.localScale = new Vector3(scale, scale, scale);
        }
        if (TextNameRsc != null) TextNameRsc.text = FeatureUnLock.GetNameByLang();
        if (textNameFeature != null) textNameFeature.gameObject.SetActive(true);
        if (int.TryParse(FeatureUnLock.id, out var featureId))
        {
            switch (featureId)
            {
                case 2://arena
                    if (textNameFeature != null) textNameFeature.text = LanguageKeys.ArenaTitle.Text();
                    break;
                case 3://tower
                    if (textNameFeature != null) textNameFeature.text = LanguageKeys.TowerTitle.Text();
                    break;
                case 4://expedition
                    if (textNameFeature != null) textNameFeature.text = LanguageKeys.ExpeditionTitle.Text();
                    break;
                case 5://wave
                    if (textNameFeature != null) textNameFeature.text = LanguageKeys.WaveDefenseTitleOnly.Text();
                    break;
                default:
                    if (textNameFeature != null) textNameFeature.gameObject.SetActive(false);
                    break;
            }
        }
        else if (textNameFeature != null)
        {
            textNameFeature.gameObject.SetActive(false);
        }
        
        if (!string.IsNullOrEmpty(FeatureUnLock.contentData))
        {
            if (TextContent != null)
            {
                TextContent.gameObject.SetActive(true);
                TextContent.text = FeatureUnLock.contentData;
            }
            if (TextNameRsc != null) TextNameRsc.gameObject.SetActive(false);
        }

        if (skeletonAnimationLock != null)
        {
            skeletonAnimationLock.gameObject.SetActive(true);
            SoundManager.Instance?.PlaySfx(SfxClips.UnLockChain);
            skeletonAnimationLock.AnimationState.SetAnimation(0, "idle", true);
            yield return new WaitForSeconds(0.7f);
            skeletonAnimationLock.AnimationState.SetAnimation(0, "break", false);
        }
    }

    public void SetDataBuildingSLot(string nameBuilding )
    {
        StartCoroutine(IeDataBuildingSlot(nameBuilding));
    }

    private IEnumerator IeDataBuildingSlot(string nameBuilding)
    {
        //active true FX+object building slot
        _objBuildingSlot.SetActive(true);
        TextNameRsc.gameObject.SetActive(true);
        skeletonAnimationSlot.gameObject.SetActive(true);
        //active false else
        TextContent.gameObject.SetActive(false);
        Icon.gameObject.SetActive(false);
        //set data
        TextNameRsc.text = nameBuilding;
        yield return new WaitForSeconds(1f);
        skeletonAnimationSlot.AnimationState.SetAnimation(0, "animation", false);
        yield return new WaitForSeconds(0.6f);
        
        SoundManager.Instance.PlaySfx(SfxClips.BearIceDamage);
        FxClaimBuildSlot.Play();
    }
    private IEnumerator RenderRewardIcon(string rewardId)
    {
        Icon.color = new Color(Icon.color.r,Icon.color.g,Icon.color.b,0f);
        yield return StartCoroutine(Common.RenderResourceIcon(rewardId, Icon));
     
        Icon.color = new Color(Icon.color.r,Icon.color.g,Icon.color.b,1f);
    }


}
