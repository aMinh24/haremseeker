using System.Collections;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class BlinkingEffect : MonoBehaviour ,IPointerEnterHandler
{
    public GameObject BlinkGameObject;
    public GameObject imgComponent;
    public Sprite building;
  
    private Sequence blinkSequence;
    private bool isBlinking = false;

    public bool IsInteractable = false;
    
    private void Start()
    {
        var image = imgComponent.GetComponent<Image>();
        blinkSequence = DOTween.Sequence();
        blinkSequence.Append(image.DOFade(0, 1.25f).SetLoops(-1).SetEase(Ease.Linear).Pause());
    }

    public void SetBlink(float x , float y , float newHeight , float newWidth , bool isBuilding  )
    {
        isBlinking = true;
        BlinkGameObject.SetActive(true);
        RectTransform rectTransform = imgComponent.GetComponent<RectTransform>();
    
        if (isBuilding)
        {
          
            imgComponent.GetComponent<Image>().sprite = building;
            imgComponent.GetComponent<Image>().SetNativeSize();
        }
        
        rectTransform.sizeDelta = new Vector2(newWidth, newHeight);
        var transform =  BlinkGameObject.GetComponent<RectTransform>();  
        
        transform.transform.localPosition = new Vector3(x, y, 0);

        // imgComponent.DOFade(0, 1f)
        //     .SetLoops(-1)
        //     .SetEase(Ease.Linear); 
        
        if (isBlinking)
        {
            blinkSequence.Play();
        }
    }

    public void OnMouseOut()
    {
        MouseMgr.SetCursor(0);
     
        isBlinking = true;
        blinkSequence.Restart();
        imgComponent.SetActive(true);
        
        print("OnPointerExit");
    }
    
    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!IsInteractable) return;
        
        MouseMgr.SetCursor(1);
        SoundManager.Instance.PlaySfx(SfxClips.HoverMain);
        // Tắt hiệu ứng khi rơi chuột vào
        isBlinking = false;
        blinkSequence.Pause();
        imgComponent.SetActive(false);
        print("OnPointerEnter");

    }

    // public void OnPointerExit(PointerEventData eventData)
    // {
    //     if (!eventData.fullyExited) return;
    //     MouseMgr.SetCursor(0);
    //  
    //     isBlinking = true;
    //     blinkSequence.Play();
    //     imgComponent.SetActive(true);
    //     
    //     print("OnPointerExit");
    //  
    // }

}
