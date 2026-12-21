using DG.Tweening;
using UnityEngine;

public class EggItem : MonoBehaviour
{
    private int _positionIndex = 0;
    public RectTransform rectTransform;
    private bool onMove = false;
    public float defaultScale = 1f;
    public float defaultOpacity = 1f;
    public float inactiveScale = 0.8f;
    public float inactiveOpacity = 0.8f;
    // [Header("EggItem")] 
    // public GameObject loadingEggItem;
    // public Sprite iconSlotPlus;
    // public Sprite iconCrack;
    // public GameObject imgFrameEggItem;
    [Header("Block")]
    public GameObject imgAdd;
    [Header("Normal")]
    public GameObject imgBlock;

    [Header("Init")]
    public GameObject listDot;
    public GameObject InitEgg;
    public GameObject imgFrame;
    public GameObject resource1;
    public GameObject quantityAvailable1;
    public GameObject quantityNeed1;
    public GameObject resource2;
    public GameObject quantityAvailable2;
    public GameObject quantityNeed2;
    [Header("Producing")] 
    public GameObject producing;
    public GameObject time;
    public GameObject textHatch;
    public GameObject holder;

    [Header("Complete")] 
    public GameObject complete;
    public GameObject btnCrack;
    public GameObject btnClaim;

    // public void setStateEggProduciton(EggProductionState state)
    // {
    //     switch (state)
    //     {
    //         case EggProductionState.Block:
    //             imgBlock.SetActive(true);
    //             break;
    //         case EggProductionState.Normal:
    //             imgAdd.SetActive(true);
    //             imgBlock.SetActive(false);
    //             break;
    //         case EggProductionState.Init:
    //             imgFrame.SetActive(true);
    //             InitEgg.SetActive(true);
    //             imgAdd.SetActive(false);
    //             imgBlock.SetActive(false);
    //             break;
    //         case EggProductionState.Producing:
    //             imgFrame.SetActive(true);
    //             btnClaim.SetActive(true);
    //             InitEgg.SetActive(false);
    //             imgAdd.SetActive(false);
    //             imgBlock.SetActive(false);
    //             break;
    //         case EggProductionState.Complete:
    //             imgFrame.SetActive(true);
    //             btnClaim.SetActive(true);
    //             InitEgg.SetActive(false);
    //             imgAdd.SetActive(false);
    //             imgBlock.SetActive(false);
    //             producing.SetActive(false);
    //             break;
    //     }
    // }

    // public void setStateEggHatching(EggHatchingState state)
    // {
    //     switch (state)
    //     {
    //         case EggHatchingState.Block:
    //             imgBlock.SetActive(true);
    //             break;
    //         case EggHatchingState.Normal:
    //             imgAdd.SetActive(true);
    //             imgBlock.SetActive(false);
    //             break;
    //         case EggHatchingState.Init:
    //             imgFrame.SetActive(true);
    //             InitEgg.SetActive(true);
    //             imgAdd.SetActive(false);
    //             imgBlock.SetActive(false);
    //             break;
    //         case EggHatchingState.Producing:
    //             imgFrame.SetActive(true);
    //             producing.SetActive(true);
    //             InitEgg.SetActive(false);
    //             imgAdd.SetActive(false);
    //             imgBlock.SetActive(false);
    //             break;
    //         case EggHatchingState.Claimable:
    //             imgFrame.SetActive(true);
    //             btnClaim.SetActive(true);
    //             InitEgg.SetActive(false);
    //             imgAdd.SetActive(false);
    //             imgBlock.SetActive(false);
    //             producing.SetActive(false);
    //             break;
    //         case EggHatchingState.Opened:
    //             imgFrame.SetActive(true);
    //             complete.SetActive(true);
    //             btnClaim.SetActive(true);
    //             listDot.SetActive(false);
    //             InitEgg.SetActive(false);
    //             imgAdd.SetActive(false);
    //             imgBlock.SetActive(false);
    //             producing.SetActive(false);
    //             break;
    //     }
    // }
    

    public int positionIndex
    {
        get { return _positionIndex; }
        set
        {
            _positionIndex = value;
            rectTransform.anchoredPosition = new Vector2(_positionIndex *418, 0);
        }
    }

    

    public void moveRight()
    {
        if (onMove)
        {
            return;
        }
        onMove = true;
        var tweenerCore= rectTransform.DOMoveX(rectTransform.position.x + 418, 0.3f).SetEase(Ease.Linear);
        tweenerCore.onComplete = CompleteMoving;
        _positionIndex++;
        
    }

    public void CompleteMoving()
    {
        onMove = false;
    }
    public void moveLeft()
    {
        if (onMove)
        {
            return;
        }
        onMove = true;
        var tweenerCore= rectTransform.DOMoveX(rectTransform.position.x - 418, 0.3f).SetEase(Ease.Linear);
        _positionIndex--;
        tweenerCore.onComplete = CompleteMoving;

    }
}
