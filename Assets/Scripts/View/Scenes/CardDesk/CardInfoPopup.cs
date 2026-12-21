using System;
using System.Collections;
using System.Collections.Generic;
// using LeTai.Asset.TranslucentImage;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public class CardInfoPopup : MonoBehaviour
{
    public Text textName1;
    public Text textName2;

    public TextMeshProUGUI tmContentItem1;
    public TextMeshProUGUI tmContentItem2;

    public TextMeshProUGUI tmDesc1;
    public TextMeshProUGUI tmDesc2;
    
    public Image imgIcon1;
    public Image imgIcon2;

    public Image imgSkull1a;
    public Image imgSkull1b;
    public Image imgSkull1c;

    public Image imgSkull2a;
    public Image imgSkull2b;
    public Image imgSkull2c;
    
    private CardConfig _cardConfig;
    [HideInInspector]
    public CardConfig cardConfig
    {
        get { return _cardConfig; }
        set
        {
            _cardConfig = value;

            StartCoroutine(Common.RenderRuneAvatar(_cardConfig.cardInfo.unitShard.icon, imgIcon1, (sprite) => {
                imgIcon1.gameObject.SetActive(true);
                imgIcon1.color = Color.white;
            }));
            StartCoroutine(Common.RenderRuneAvatar(_cardConfig.cardInfo.terrainShard.icon, imgIcon2, (sprite) => {
                imgIcon2.gameObject.SetActive(true);
                imgIcon2.color = Color.white;
            }));
            
            textName1.text = value.cardInfo.unitShard.LocaleDisplayData.name;
            textName2.text = value.cardInfo.terrainShard.LocaleDisplayData.name;

            tmDesc1.text = value.cardInfo.unitShard.note;
            tmDesc2.text = value.cardInfo.terrainShard.note;

            setStars(true, value.cardInfo.unitShard.star);
            setStars(false, value.cardInfo.terrainShard.star);

            addText(true, value.cardInfo.unitShard.LocaleDisplayData.desc);
            addText(false, value.cardInfo.terrainShard.LocaleDisplayData.desc);

            tmContentItem1.gameObject.SetActive(false);
            tmContentItem2.gameObject.SetActive(false);
        }
    }

    public List<GameObject> textList = new List<GameObject>();

    public void SetRuneImage(Image image, Sprite sprite)
    {
        image.sprite = sprite;
    }
    
    private void addText(bool isUnit, String content)
    {
        GameObject objgameObject = Object.Instantiate(isUnit ? tmContentItem1.gameObject : tmContentItem2.gameObject, Vector3.zero, Quaternion.identity) as GameObject;
        objgameObject.gameObject.SetActive(true);
        objgameObject.transform.SetParent(isUnit ? tmContentItem1.transform.parent : tmContentItem2.transform.parent);
        objgameObject.transform.localScale = tmContentItem1.transform.localScale;
        objgameObject.transform.localPosition = new Vector3(0f,0f,0f);

        objgameObject.GetComponent<TextMeshProUGUI>().text = content;
        
        textList.Add(objgameObject);
    }

    public void Clear()
    {
        textList.ForEach(textObject =>
        {
            Destroy(textObject);
        });
        textList.Clear();
        
    }

    private void setStars(bool isUnit, int stars)
    {
        if (stars == 1) return;

        if (isUnit) imgSkull1b.sprite = imgSkull1a.sprite;
        else imgSkull2b.sprite = imgSkull2a.sprite;

        if (stars == 2) return;

        if (isUnit) imgSkull1c.sprite = imgSkull1a.sprite;
        else imgSkull2c.sprite = imgSkull1a.sprite;
    }
}
