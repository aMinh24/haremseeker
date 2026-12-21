using System;
using System.Collections;
using System.Collections.Generic;
using Spine.Unity;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class CampaignMapSwitchButtonController : MonoBehaviour, IPointerExitHandler, IPointerEnterHandler, IPointerClickHandler
{
    
    public string skeletonUri;
    public int order;
    private int _maxSize = 0 ;

    private SpineAnimator baseSA;
    public int currentState;

    public Action onClick = null;
    public GameObject activeFrame;
    
    // Start is called before the first frame update
    private void Start()
    {
        var image = gameObject.GetComponent<Image>();
        image.color = new Color(image.color.r,image.color.g,image.color.b,0f);
        
        StartCoroutine(RenderSpineSkeleton());
    }

    public bool AnimatorIsReady()
    {
        return baseSA != null;
    }

    private IEnumerator RenderSpineSkeleton()
    {
        if (skeletonUri != null)
        {
            yield return StartCoroutine(Common.loadSkeleton(skeletonUri, SkeletonLoaded));
            RenderSpineStyleByState(currentState);
        }
    }

    private void SkeletonLoaded(string asset, string data, SkeletonDataAsset skeletonUri)
    {
        print("spine order"+ order);
        baseSA = new SpineAnimator(skeletonUri, this.transform, _maxSize)
        {
            skeletonAnimation =
            {
                name = "MapIconSpine"
            }
        };
        
        baseSA.SetLayerSortingOrder("Default",21);
        // normal - idle | click - active
        // baseSA.SetAnimation("normal");
        baseSA.SetAnimation("click");

        baseSA.setSkin(0);
        baseSA.Reload();

        baseSA.skeletonAnimation.transform.localScale = new Vector3(40,40,40);

        // custom case
        if (order == 0)
        {
            baseSA.skeletonAnimation.transform.localScale = new Vector3(40f,40f,40f);
            baseSA.skeletonAnimation.transform.Translate(0,-0.160f,0,Space.Self);
        }
        else if(order == 1) {
            baseSA.skeletonAnimation.transform.localScale = new Vector3(41f,41f,41f);
            baseSA.skeletonAnimation.transform.Translate(-0.0002f,-0.125f,0,Space.Self);
        } else if (order == 2)
        {
            baseSA.skeletonAnimation.transform.localScale = new Vector3(39.2f,39.2f,39.2f);
            baseSA.skeletonAnimation.transform.Translate(0,0.013f,0,Space.Self);
        } else if (order == 3)
        {
            baseSA.skeletonAnimation.transform.localScale = new Vector3(39.5f,39.5f,39.5f);
            baseSA.skeletonAnimation.transform.Translate(0.0004f,0,0,Space.Self);
            baseSA.setFillColor(Color.black, 0.7f);
        } else if (order == 4)
        {
            baseSA.skeletonAnimation.transform.localScale = new Vector3(38f,38f,38f);
            baseSA.skeletonAnimation.transform.Translate(0,-0.164f,0,Space.Self);
        }
    }
    

    public void RenderSpineStyleByState(int state = 0)
    {
        var thisBtn = gameObject.GetComponent<Button>();
        var thisBtnButtonBehavior = gameObject.GetComponent<ButtonBehavior>();
        
        switch (state)
        {
            // deafult: idle - grayscale 50
            case 0:
                // baseSA.StopAnimation();
                baseSA.skeletonAnimation.timeScale = 0;
                baseSA.setFillColor(Color.black, 0.4f);
                if(order == 3) baseSA.setFillColor(Color.black, 0.7f);

                baseSA.alpha = 0.9f;
                
                thisBtn.interactable = true;
                activeFrame.SetActive(false);
                thisBtnButtonBehavior.enabled = true;

                break;

            // active/hover: click - grayscale 100
            case 1:
                baseSA.skeletonAnimation.timeScale = 1;
                baseSA.setFillColor(Color.black, 0);
                // custom case
                baseSA.alpha = 1f;
                break;
            case 2:
                thisBtn.interactable = false;
                baseSA.skeletonAnimation.timeScale = 1;
                baseSA.setFillColor(Color.black, 0);
                // custom case
                baseSA.alpha = 1f;
                thisBtnButtonBehavior.enabled = false;
                
                thisBtn.interactable = false;
                activeFrame.SetActive(true);
                break;
            default:
                break;
        }
    }
    
    // Button Behavior
    public void OnPointerEnter(PointerEventData eventData)
    {
        MouseMgr.Instance.setCursor(MouseCursorType.Hand);
        if (currentState == 2) return;

        currentState = 1;
        RenderSpineStyleByState(currentState);
    
    }
    public void OnPointerExit(PointerEventData eventData)
    {
        MouseMgr.Instance.setCursor(MouseCursorType.Arrow);
        if (currentState == 2) return;
        currentState = 0;
    
        RenderSpineStyleByState(currentState);
    
    }
    public void OnPointerClick(PointerEventData eventData)
    {
        // Logger.Info("CurrentState",order.ToString() + currentState.ToString());
       // SoundManager.Instance.PlaySfx(SfxClips.Click);
        if (onClick != null)
        {
            onClick();
        }
        // if (gameObject == null)
        // {
        //     RenderSpineStyleByState(2);
        // }
    }

}
