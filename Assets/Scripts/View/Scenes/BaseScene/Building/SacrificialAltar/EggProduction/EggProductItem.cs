using UnityEngine.UI;
using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using System;
using System.Collections;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

public enum EggProductState
{
    Idle,
    Init,
    Progressing,
    Claimable,
    Fail
}

public class EggProductItem : MonoBehaviour, IEggItem
{
    public Image eggImage;
    public Image eggHolder;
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
            // inactive state: not selected + not in producing progress + not claimable/crackable
            if (State == EggProductState.Idle || State == EggProductState.Init)
            {
                eggHolder.color = value ? Common.hexColor("FFFFFF") : Common.hexColor("616161");
            }
        }
    }

    private ElementType _elementType;
    private RectTransform _itemRTF;
    
    private float defaultScale = 1f;
    private float inactiveScale = 0.8f;
    // private float inactiveScale = 1f;
    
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
    public EggProductState State = EggProductState.Idle;
    protected BuildingProductProgress _productProgress = null;

    public BuildingProductProgress ProductProgress
    {
        get => _productProgress;
        set
        {
            _productProgress = value;
            if (_productProgress == null)
            {
                State = EggProductState.Idle;
                SetEgg(false);
                buttonAdd.gameObject.SetActive(true);
                return;
            };

            buttonAdd.gameObject.SetActive(false);

            if (Common.gameConfig.ServerTime >= _productProgress.endTime ||
                (!string.IsNullOrEmpty(_productProgress.acquiredResourceId) &&
                 _productProgress.acquiredResourceQuantity > 0)) {
                State = _productProgress.isFailProduce ? EggProductState.Fail : EggProductState.Claimable;
                return;
            }
            

            State = EggProductState.Progressing;
        }
    }

    private string _Id;
    public string Id { get => _Id; set => _Id = value; }

    [Header("Spine")]
    public Transform eggTrans;
    public GameObject eggSpine = null;
    private EggProductSpine _eggProductSpine;


    public void Init()
    {
        // State = EggProductState.Init;
        OnInit?.Invoke();
    }

    private void Awake()
    {
        _itemRTF = GetComponent<RectTransform>();
    }
    public void SetEgg(GameObject eggPrefab, ElementType element = ElementType.None, bool selectForProducing = false)
    {
        _elementType = element;
        // eggImage.gameObject.SetActive(true);
        // eggImage.sprite = eggSpriteByElementType.ElementAt((int)element);

        if (selectForProducing)
        {
            RemoveEggSpines();
        }

        RenderEggSpine(eggPrefab);
    }
    public void SetEgg(bool status)
    {
        eggImage.gameObject.SetActive(status);

        if (eggSpine != null)
        {
            RemoveEggSpines();
        }
    }

    private void RenderEggSpine(GameObject eggPrefab)
    {
        if (eggSpine != null)
        {
            SetEggSpineAnimation();
        }
        else
        {
            eggSpine = Instantiate(eggPrefab, eggTrans);
            eggSpine.transform.localScale = new Vector3(98f, 98f, 98f);
            _eggProductSpine = eggSpine.GetComponent<EggProductSpine>();

            _eggProductSpine.SetLayer(LayerMask.NameToLayer("Modal"), "Modals");

            // _eggProductSpine.SetScale(
            //     new Vector3(1.05f,1.05f,1.05f),
            //     new Vector3(0.3f,0.3f,0.3f),
            //     new Vector3(0.29f,0.29f,0.29f)
            // );
            
            SetEggSpineAnimation();
        }
    }
    private void SetEggSpineAnimation()
    {
        var skeletonAnimation = _eggProductSpine.skeletonAnimation;
        var timeScale = 0f;

        switch (State)
        {
            case EggProductState.Idle:
            case EggProductState.Init:
                timeScale = 0f;
                _eggProductSpine.SetFx(false);
                break;
            case EggProductState.Progressing:
                timeScale = 1f;
                _eggProductSpine.SetFx(true);
                break;
            case EggProductState.Claimable:
            case EggProductState.Fail:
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

    public string GetEggName()
    {
        if (_elementType == ElementType.None) return "Sacred Egg";
        return $"{_elementType.ToString()} Egg";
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

    private void RemoveEggSpines()
    {
        if (eggSpine != null)
        {
            foreach (Transform child in eggTrans)
            {
                Destroy(child.gameObject);
            }
            eggSpine = null;
        }

        eggSpine = null;
        _eggProductSpine = null;
    }
}