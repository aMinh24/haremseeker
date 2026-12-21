using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DetailInforRune : MonoBehaviour
{
    public Image iconRune;
    public TMP_Text textName;
    public List<Image> imgSkulls =new List<Image>();
    public TMP_Text textDecs;
    [SerializeField] private GameObject desc2;
    [SerializeField] private CardDeskDetailDescText descStatusFX;
    [SerializeField] private Transform listDescStatusFX;
    #region Render

    public void SetData(string idRune,string nameRune, string pathIcon, int start,string decs,List<UnitStatus> statusDetails)
    {
        ClearAllChildren(listDescStatusFX);
        desc2.SetActive(false);
        {
            var terrainEffectDesc = Common.GetRuneEffectDesc(idRune);
            if (terrainEffectDesc.Length > 0)
            {
                desc2.SetActive(true);
                var itemFx = Instantiate(descStatusFX, listDescStatusFX);
                itemFx.Render(null, terrainEffectDesc);
            }
        }


        StartCoroutine(Common.loadSprite(pathIcon, loadedImage));
        RenderStatusFX(statusDetails);
        textName.text = nameRune;
        SetSkull(start);
        textDecs.text = decs;
    }
    private void RenderStatusFX(List<UnitStatus> statusDetails){
        if (statusDetails.Count != 0)
        {
            desc2.SetActive(true);
            foreach (var statusFx in statusDetails)
            {
                CardDeskDetailDescText itemFx = Instantiate(descStatusFX, listDescStatusFX);
                itemFx.Render(statusFx.id,$"<color=#E88931>{statusFx.LocaleDisplayData.name}</color>: {statusFx.LocaleDisplayData.desc}");
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(listDescStatusFX.GetComponent<RectTransform>());
            ContentFitterRefresh refresh;
            if (listDescStatusFX.TryGetComponent<ContentFitterRefresh>(out refresh))
            { 
                refresh.RefreshContentFitters();
            }
        }
    }
    private void SetSkull(int star)
    {
        ResetSkulls();
        for (int i = 0; i < star; i++)
        {
            imgSkulls[i].gameObject.SetActive(true);
        }
    }
    private void ResetSkulls()
    {
        foreach (var iconSkull in imgSkulls)
        {
            iconSkull.gameObject.SetActive(false);
        }
    }

    #endregion

    #region Support

    private void ClearAllChildren(Transform parent)
    {
        foreach (Transform child in parent)
        {
            GameObject.Destroy(child.gameObject);
        }
    }

    private void loadedImage(string image, string data, Sprite sprite)
    {
        iconRune.sprite = sprite;
    }

    #endregion
}
