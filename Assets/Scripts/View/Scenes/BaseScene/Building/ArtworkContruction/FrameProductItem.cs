using UnityEngine.UI;
using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using System;
using System.Collections;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

public enum FrameProductState
{
    Idle,
    Init,
    Progressing,
    Claimable
}

public enum ProductDisplayType
{
    Image,
    Spine
}

public class FrameProductItem : MonoBehaviour, IEggItem
{
    public Image image;
    public Image holder;
    public Button buttonAdd;
    public Image locker;
    public List<Sprite> eggSpriteByElementType = new List<Sprite>(5);
    public Action OnInit = null;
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
            
            if (State == FrameProductState.Idle || State == FrameProductState.Init)
            {
                holder.color = value ? Common.hexColor("FFFFFF") : Common.hexColor("616161");
            }
        }
    }

    private ElementType _elementType;
    private RectTransform _itemRTF;
    
    private float defaultScale = 1f;
    private float inactiveScale = 0.8f;
    
    // private float defaultOpacity = 1f;
    // private float inactiveOpacity = 0.8f;
    
    public int SlotPosition = 0;
    public bool IsMoving = false;
    public bool isLocked
    {
        set
        {
            buttonAdd.gameObject.SetActive(!value);
            locker.gameObject.SetActive(value);
        }
    }
    public FrameProductState State = FrameProductState.Idle;
    protected BuildingProductProgress _productProgress = null;

    public BuildingProductProgress ProductProgress
    {
        get => _productProgress;
        set
        {
            _productProgress = value;
            if (_productProgress == null)
            {
                State = FrameProductState.Idle;
                SetProduct(false);
                buttonAdd.gameObject.SetActive(true);
                return;
            };

            buttonAdd.gameObject.SetActive(false);

            if (DateTime.Now >= _productProgress.endTime)
            {
                State = FrameProductState.Claimable;
                return;
            }

            State = FrameProductState.Progressing;
        }
    }

    private string _Id;
    public string Id { get => _Id; set => _Id = value; }

    [Header("Spine")]
    public GameObject productTemplate;
    public Transform spineTrans;
    public GameObject eggSpine = null;
    private EggProductSpine _eggProductSpine;

    public GameObject producingFx;

    public void Init()
    {
        // State = FrameProductState.Init;
        OnInit?.Invoke();
    }

    private void Awake()
    {
        _itemRTF = GetComponent<RectTransform>();
    }
    
    public void SetProduct(
        GameObject productTemplate = null, 
        ElementType element = ElementType.None, 
        bool selectForProducing = false,
        ProductDisplayType displayType = ProductDisplayType.Image
    )
    {
        Logger.Info("sellect element", element.ToString());
        _elementType = element;

        switch (displayType)
        {
            case ProductDisplayType.Image:
                image.gameObject.SetActive(true);
                image.sprite = eggSpriteByElementType.ElementAt((int)element);

                SetFxAnimation();
                
                break;

            case ProductDisplayType.Spine:
                if (selectForProducing)
                {
                    RemoveSpine();
                }

                RenderSpine(productTemplate);
                
                break;
        }
    }
    public void SetProduct(bool status, ProductDisplayType displayType = ProductDisplayType.Image)
    {
        switch (displayType)
        {
            case ProductDisplayType.Image:
                image.gameObject.SetActive(status);

                break;
            case ProductDisplayType.Spine:
                if (eggSpine != null)
                {
                    RemoveSpine();
                }
                break;
        }
    }

    private void RenderSpine(GameObject productTemplate)
    {
        if (eggSpine != null)
        {
            SetSpineAnimation();
        }
        else
        {
            eggSpine = Instantiate(productTemplate, spineTrans);
            eggSpine.transform.localScale = new Vector3(98f, 98f, 98f);
            _eggProductSpine = eggSpine.GetComponent<EggProductSpine>();
            
            var modalLayer = LayerMask.NameToLayer("Modal");
            SetLayerRecursively(eggSpine.transform, modalLayer);

            SetSpineAnimation();
        }
    }

    private void SetFxAnimation()
    {
        switch (State)
        {
            case FrameProductState.Idle:
            case FrameProductState.Init:
                producingFx.SetActive(false);
                break;
            case FrameProductState.Progressing:
                producingFx.SetActive(true);
                break;
            case FrameProductState.Claimable:
                producingFx.SetActive(false);
                break;
        }
    }
    
    private void SetSpineAnimation()
    {
        var skeletonAnimation = _eggProductSpine.skeletonAnimation;
        var timeScale = 0f;

        switch (State)
        {
            case FrameProductState.Idle:
            case FrameProductState.Init:
                timeScale = 0f;
                _eggProductSpine.SetFx(false);
                break;
            case FrameProductState.Progressing:
                timeScale = 1f;
                _eggProductSpine.SetFx(true);
                break;
            case FrameProductState.Claimable:
                timeScale = 0f;
                _eggProductSpine.SetFx(false);
                break;
        }

        skeletonAnimation.timeScale = timeScale;

        var animationName = skeletonAnimation.AnimationState.ToString();
        skeletonAnimation.AnimationState.SetAnimation(0, animationName, true);

    }

    private void SetLayerRecursively(Transform gobject, int layer)
    {
        gobject.gameObject.layer = layer;

        foreach (Transform child in gobject)
        {
            SetLayerRecursively(child, layer);
        }
    }

    public string GetProductName()
    {
        return $"{_elementType.ToString()} Frame";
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


    private IEnumerator LoadPrefab(string assetURI, GameObject holder, Transform parentTrans)
    {
        var handler = Addressables.LoadAssetAsync<GameObject>(assetURI);

        if (handler.Status == AsyncOperationStatus.Succeeded)
        {
            holder = Instantiate(handler.Result, parentTrans);
            yield return null;
        }

        Addressables.Release(handler);
        yield return null;
    }

    private void RemoveSpine()
    {
        if (eggSpine != null)
        {
            foreach (Transform child in spineTrans)
            {
                Destroy(child.gameObject);
            }
            eggSpine = null;
        }

        eggSpine = null;
        _eggProductSpine = null;
    }
}