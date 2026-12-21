using System.Collections;
using System.Collections.Generic;
using NaughtyAttributes;
using Spine.Unity;
using UnityEngine;

public class SelectedSlotHighLight : MonoBehaviour
{
    public SkeletonAnimation backFx;
    public SkeletonAnimation baseFx;
    public SkeletonAnimation frontFx;
    
    public void SetFxLayerOrder(int baseOrder) //in base Scene
    {
        backFx.GetComponent<MeshRenderer>().sortingOrder = baseOrder + 5;
        baseFx.GetComponent<MeshRenderer>().sortingOrder = baseOrder + 5;
        frontFx.GetComponent<MeshRenderer>().sortingOrder = baseOrder + 7;
    }

    public void SetFxLayerOrderInGame( string sortingLayerName,int baseOrder=0) // In game battle (battle cell)
    {
      
        var backRenderer = backFx.GetComponent<MeshRenderer>();
        backRenderer.sortingLayerName = sortingLayerName;
        backRenderer.sortingOrder = baseOrder + 1;

        // Set sorting layer and order for baseFx
        var baseRenderer = baseFx.GetComponent<MeshRenderer>();
        baseRenderer.sortingLayerName = sortingLayerName;
        baseRenderer.sortingOrder = baseOrder+1;

        // Set sorting layer and order for frontFx
        var frontRenderer = frontFx.GetComponent<MeshRenderer>();
        frontRenderer.sortingLayerName = sortingLayerName;
        frontRenderer.sortingOrder = baseOrder + 2;
        
       
    }

    public IEnumerator ProcessSelectSlotHighLight(float delay) //Process timing animation 
    {
        if(!gameObject.activeSelf) gameObject.SetActive(true);
        
        StartCoroutine(Common.AnimateOpacityObject(gameObject, 0f, 1f, 0.15f, 0f));

        yield return new WaitForSeconds(delay);
        
        StartCoroutine(Common.AnimateOpacityObject(gameObject, 0f, 1f, 0.15f, 0.3f));
        
        if(gameObject.activeSelf) gameObject.SetActive(false);
        
       

    }
}
