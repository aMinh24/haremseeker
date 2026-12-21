using System.Collections;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ResourceTile : MonoBehaviour
{
    public Image resourceTileFrame;
    public Image icon;
    public TextMeshProUGUI quantity;

    private void Awake()
    {
        TryGetComponent(out resourceTileFrame);
    }
    
    public void Render(string resourceId, int quantity)
    {
        
        Common.setObjOpacity(resourceTileFrame.gameObject,0f);
        Common.setObjOpacity(icon.gameObject,0f);
        
        StartCoroutine(Common.RenderResourceIcon(resourceId, icon, (sprite) =>
        {
            StartCoroutine(IE_DoneRender());
        }));

        this.quantity.gameObject.SetActive(!(this.quantity==null));
        if (this.quantity==null) return;
        this.quantity.text = quantity.ToString();
    }

    private IEnumerator IE_DoneRender()
    {
        var fadeInDuration = 0.15f;
        
        icon.DOFade(1f,fadeInDuration);
        resourceTileFrame.DOFade(1f,fadeInDuration);

        yield return new WaitForSeconds(fadeInDuration - 0.05f);
        
        Common.setObjOpacity(resourceTileFrame.gameObject,1f);
    }
}