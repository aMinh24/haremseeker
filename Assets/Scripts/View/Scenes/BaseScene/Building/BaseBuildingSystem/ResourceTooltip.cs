using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.UI;
using NaughtyAttributes;

public class ResourceTooltip : MonoBehaviour
{
    [Header("UI")]
    public SpriteRenderer Container2D;
    public SpriteRenderer Progress2D;
    public SpriteMask spriteMask;
    private Transform _progressTrans;
    public SpriteRenderer Resource2D;

    private const float ProgressMinY = -1.07f;
    private const float ProgressMaxY = 0f;

    private Button _Button;

    [Header("Data")]
    [HideInInspector]
    public int baseLayerOrder;

    [HideInInspector]
    public Dictionary<string, int> resourceDict;
    private List<string> _resourceIds;

    public Func<Task<bool>> onClaim;

    private ResourceToolTipAnimation _animation;
    
    private readonly Throttle _throttle = new Throttle(1);
    
    private int _claimApiState = 0; //0 new, 1 calling api, 2 call api done, -1 api error 
    private int _claimAnimationState = 0; // 0 nothing, 1 running, 2 done

    private void Awake()
    {
        _progressTrans = Progress2D.GetComponent<RectTransform>();
        _Button = GetComponent<Button>();

        _animation = GetComponent<ResourceToolTipAnimation>();
    }

    private void OnEnable()
    {
        if (!_Button.image.enabled)
        {
            SetButtonRaycastActive(true);
        }
    }

    private async void Start()
    {

        if (resourceDict.Count <= 0) return;

        SetComponentLayerOrder();

        _resourceIds = resourceDict.Keys.ToList();

        if (resourceDict.Count > 1)
        {
            StartCoroutine(ShowRandomResourceIcon());
        }
        else
        {
            StartCoroutine(Common.RenderResourceIcon(resourceDict.Keys.First(), Resource2D));
        }
    }

    private void SetButtonRaycastActive(bool isActive)
    {
        _Button.image.enabled = isActive;
    }

    public void ClaimAction()
    {
        var start = DateTime.Now;
        
        _throttle.Run(async () =>
        {
           // SoundManager.Instance.PlaySfx(SfxClips.ClaimResource);
            
            _claimApiState = 1;
            
            ShowClaimSuccess();

            try
            {
                var rs = await onClaim();
                if (Logger.EnableVerboseLogs) print("claim debug ClaimAction " + rs);

                if (rs)
                {
                    _claimApiState = 2;
                    DisplayResourceMgr.Instance.SetResourceChangeMode(DisplayResourceMgr.ResourceChangeMode.Animated);
                }
                else
                {
                    _claimApiState = -1;
                }
            }
            catch (Exception e)
            {
                Logger.Exception(e);
            }
            finally
            {
                await ClaimValidate();
                
                foreach (var resourceId in _resourceIds)
                {
                    Logger.Info("rsDebug", "id " + resourceId + "| quantity " + resourceDict[resourceId] );
                }
                Logger.Info("rsDebug", "claim resource in: " + DateTime.Now.Subtract(start).TotalSeconds + " s" );
            }
        });
    }

    private async Task ClaimValidate()
    {
        if (Logger.EnableVerboseLogs) print($"claim debug _claimAnimationState {_claimAnimationState} ||_claimApiState: {_claimApiState}");
        // _Button.gameObject.SetActive(true);
        
        switch (_claimApiState)
        {
            case 2:
                await BaseBuildingController.Reload();
                // Destroy(gameObject);
                break;
            
            //roll back
            case -1:
                _Button.interactable = true;
                DisplayResourceMgr.Instance.SetResourceChangeMode(DisplayResourceMgr.ResourceChangeMode.Default);
                _claimApiState = 0;
                _claimAnimationState = 0;
                Container2D.gameObject.SetActive(true);
                _Button.interactable = true;
                await BaseBuildingController.Reload();
                if (Logger.EnableVerboseLogs) print("roll back all");
                break;
            case 1:
                break;
            default: break;
        }

        switch (_claimAnimationState)
        {
            case 2:
                Destroy(gameObject);
                break;
            case 1:
                break;
            default: break;
        }
    }

    public void ShowClaimSuccess()
    {
        foreach (var resourceId in _resourceIds)
        {
            var targetTrans = DisplayResourceMgr.Instance.GetResourceIconTrans(resourceId);
            StartCoroutine(SetResourceAnimation(resourceId, targetTrans));
        }
        
        Container2D.gameObject.SetActive(false);
        
        _Button.interactable = false;
        SetButtonRaycastActive(false);
    }
    

    private IEnumerator SetResourceAnimation(string resourceId, Transform targetTrans)
    {
        if (Logger.EnableVerboseLogs) print("______");

        var baseQuantity = resourceDict[resourceId];

        // Note: batch (noun) : a quantity or consignment of goods produced at one time.
        
        var MAX_BATCH_NUMBER = 10;
        
        var itemsPerBatch = 1;
        var lastBatchItems = 0;

        var batchNumber = 0;

        if (baseQuantity <= MAX_BATCH_NUMBER)
        {
            itemsPerBatch = 1;
            batchNumber = baseQuantity;
        }
        else
        {
            batchNumber = MAX_BATCH_NUMBER;
            
            itemsPerBatch = baseQuantity / MAX_BATCH_NUMBER;
            lastBatchItems = baseQuantity % MAX_BATCH_NUMBER;
        }
        
        // Logger.Info("Resource claim anim","batch num " + batchNumber);

        var batchDelayDuration = 0.0015f;
        for (var batch = 0; batch < batchNumber; batch++)
        {
            var indexFromLast = batchNumber - batch;
            var quantityPerBatch = itemsPerBatch;

            var isLastBatch = batch == batchNumber - 1;
            if (isLastBatch)
            {
                quantityPerBatch = itemsPerBatch + lastBatchItems ;
            }
            if (Logger.EnableVerboseLogs) print($"=========================");
            Logger.Info("Resource claim anim","batch " + (batch + 1) + $"| quantity {quantityPerBatch}");
            
            _animation.Run(
                resourceId,
                quantityPerBatch,
                targetTrans,
                indexFromLast,
                delayDuration: batchDelayDuration,
                onCompleteCb: () =>
                {
                    DisplayResourceMgr.Instance.SetResourceQuantityById(resourceId, quantityPerBatch);
                    
                    // print("claim debug isLasatBatch " + isLastBatch);
                    if(isLastBatch)
                    {
                        _claimAnimationState = 2;
                        DisplayResourceMgr.Instance.SetResourceChangeMode(DisplayResourceMgr.ResourceChangeMode.Default);
                        // ClaimValidate();
                    }
                }
            );
            
            yield return new WaitForSeconds(batchDelayDuration);
        }
    }

    private IEnumerator ShowRandomResourceIcon()
    {
        var resourceId = _resourceIds[0];

        while (true)
        {
            var index = _resourceIds.IndexOf(resourceId) + 1;
            if (index >= _resourceIds.Count || index < 0) index = 0;

            resourceId = _resourceIds[index];
            yield return Common.RenderResourceIcon(resourceId, Resource2D);

            yield return new WaitForSeconds(2);
        }
    }

    private void SetComponentLayerOrder()
    {
        Container2D.sortingOrder = baseLayerOrder;
        Progress2D.sortingOrder = baseLayerOrder + 2;
        
        spriteMask.backSortingOrder = 1;
        spriteMask.frontSortingOrder = baseLayerOrder + 2;
        
        Resource2D.sortingOrder = baseLayerOrder + 3;
    }

    public void SetProgress(float resourceRatio)
    {
        var currentProgressY = Math.Min(-(1 - Math.Abs(ProgressMaxY - ProgressMinY) * resourceRatio),0);

        _progressTrans.localPosition = new Vector3(0f, currentProgressY, 0f);
    }

}
