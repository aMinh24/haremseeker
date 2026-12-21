using UnityEngine.UI;
using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using System;
using System.Collections;
using Spine.Unity;
using Newtonsoft.Json;

public enum EggHatchingState
{
    Idle,
    Init,
    Progressing,
    Crackable,
    Claimable
}
public class EggHatchingItem : MonoBehaviour, IEggItem
{
    public Image eggImage;
    // TODO: Change to spine
    public Image unitModel;
    public Image eggHolder;
    public Button buttonAdd;
    public Image locker;
    public List<Sprite> eggSpriteByElementType = new List<Sprite>(5);
    public Action OnInit = null;
    public ElementType element = ElementType.None;
    public int SlotPosition = 0;
    public bool IsSelected
    {
        set
        {
            var scaleValue = value ? defaultScale : inactiveScale;

            if (value)
            {
                transform.DOScale(new Vector3(scaleValue, scaleValue, scaleValue), 0.2f);
            }
            else
            {
                transform.localScale = new Vector3(scaleValue, scaleValue, scaleValue);
            }
            // inactive state: not selected + not in producing progress + not claimable/crackable
            if (State == EggHatchingState.Idle || State == EggHatchingState.Init)
            {
                eggHolder.color = value ? Common.hexColor("FFFFFF") : Common.hexColor("616161");
            }
        }
    }
    // >>>>>>>>>>>
    private RectTransform _itemRTF;
    
    private float defaultScale = 1f;
    private float inactiveScale = 0.8f;
    // private float inactiveScale = 1f;
    
    // private float defaultOpacity = 1f;
    // private float inactiveOpacity = 0.8f;

    public bool IsMoving = false;
    public bool isLocked
    {
        set
        {
            buttonAdd.gameObject.SetActive(!value);
            locker.gameObject.SetActive(value);
        }
    }
    public EggHatchingState State = EggHatchingState.Idle;
    protected BuildingProductProgress _productProgress = null;
    public BuildingProductProgress ProductProgress
    {
        get => _productProgress;
        set
        {
            _productProgress = value;
            if (_productProgress == null)
            {
                State = EggHatchingState.Idle;
                buttonAdd.gameObject.SetActive(true);
                return;
            };
            
            buttonAdd.gameObject.SetActive(false);

            if (Common.gameConfig.ServerTime >= _productProgress.endTime ||
                (!string.IsNullOrEmpty(_productProgress.acquiredResourceId) &&
                 _productProgress.acquiredResourceQuantity > 0)) {
                State = EggHatchingState.Crackable;
                return;
            }
            
            State = EggHatchingState.Progressing;
        }
    }

    private string _Id;
    public string Id { get => _Id; set => _Id = value; }

    [Header("Spine")]
    public GameObject eggPrefab;
    public Transform eggTrans;

    private EggHatchSpine _eggHatchSpine;

    private GameObject eggSpine;
    public void Init()
    {
        // State = EggHatchingState.Init;
        OnInit?.Invoke();
    }

    private void Awake()
    {
        _itemRTF = GetComponent<RectTransform>();
        // print("_itemRTF " +_itemRTF);
    }
    public void SetEgg(ElementType element = ElementType.None, bool selectForHatching = false)
    {
        Logger.Info("set egg w element");
        this.element = element;

        // eggImage.gameObject.SetActive(true);
        // eggImage.sprite = eggSpriteByElementType.ElementAt((int)element);

        if (!gameObject.activeInHierarchy) return;

        if (selectForHatching)
        {
            RemoveEggSpines();
        }

        RenderEggSpine(element);

    }
    public void SetEgg(bool status)
    {
        Logger.Info("set egg w status");

        eggImage.gameObject.SetActive(status);

        if (eggSpine != null)
        {
            RemoveEggSpines();
        }

    }
    public void SetUnit(string id)
    {
        var unit = Common.unitInfoData.unitEnemyTroop.FirstOrDefault(item => item.id == id);
        // TODO: Set unit spine
        // TODO: Display unit skills
        SetEgg(false);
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
        if (IsMoving || _itemRTF is null) return;
        IsMoving = true;

        // old
        // var anchorX = _itemRTF.anchoredPosition.x + (418f * step);
        // if (isLeft) anchorX = _itemRTF.anchoredPosition.x - (418f * step);

        var width = gameObject.GetComponent<RectTransform>().sizeDelta.x;
        var anchorX = _itemRTF.anchoredPosition.x + (width * step);
        if (isLeft) anchorX = _itemRTF.anchoredPosition.x - (width * step);
        
        if (!animate)
        {
            _itemRTF.anchoredPosition = new Vector2(anchorX, _itemRTF.anchoredPosition.y);
            IsMoving = false;
            return;
        }

        var tweenerCore = _itemRTF.DOAnchorPosX(anchorX, 0.2f).SetEase(Ease.Linear);
        tweenerCore.onComplete = CompleteMoving;
    }
    // SPINE
    private void RenderEggSpine(ElementType element = ElementType.None)
    {
        if (eggSpine != null){
            SetEggSpineAnimation();
        }
        else {
            eggSpine = Instantiate(eggPrefab, eggTrans);

            eggSpine.transform.localPosition = new Vector3(0f,-22f,0f);
            
            if ( Common.IsTablet)
            {
                // eggSpine.transform.localScale = new Vector3(240f, 240f, 240f);
                eggSpine.transform.localScale = new Vector3(160f, 160f, 160f);
            }
            else
            {
                eggSpine.transform.localScale = new Vector3(160f, 160f, 160f);
            }
            
            // eggSpine.layer = LayerMask.NameToLayer("Modal");

            _eggHatchSpine = eggSpine.GetComponent<EggHatchSpine>();
            
            _eggHatchSpine.SetSkin(element,LayerMask.NameToLayer("Modal"), "Modals");

            var eggSkeleton = _eggHatchSpine.skeletonAnimation;

            // animation
            SetEggSpineAnimation();

            eggSkeleton.Initialize(true, false);
        }

    }

    private void SetEggSpineAnimation()
    {
        var skeletonAnimation = _eggHatchSpine.skeletonAnimation;
        var timeScale = 0f;

        _eggHatchSpine.SetAnimation();

        switch (State)
        {
            case EggHatchingState.Idle:
            case EggHatchingState.Init:
                timeScale = 0f;
                _eggHatchSpine.SetHatchFx(false);
                break;
            case EggHatchingState.Progressing:
                timeScale = 1f;
                _eggHatchSpine.SetHatchFx(true);
                break;
            case EggHatchingState.Crackable:
            case EggHatchingState.Claimable:
                timeScale = 0f;
                _eggHatchSpine.SetHatchFx(false);
                break;
        }

        skeletonAnimation.timeScale = timeScale;

        var animationName = skeletonAnimation.AnimationState.ToString();
        skeletonAnimation.AnimationState.SetAnimation(0, animationName, true);

    }


    private void RemoveEggSpines()
    {
        if (eggSpine != null)
        {
            foreach (Transform child in eggTrans)
            {
                Destroy(child.gameObject);
            }
        }

        eggSpine = null;
        _eggHatchSpine = null;
    }
}