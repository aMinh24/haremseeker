using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class ObtainableCard : MonoBehaviour
{
    public Image unitImage;
    public Image terrainImage;
    public List<GameObject> unitStars;
    public List<GameObject> terrainStars;
    
    private CardConfig _cardConfig;

    [HideInInspector]
    public CardConfig cardConfig
    {
        get { return _cardConfig; }
        set
        {
            _cardConfig = value;

            setStars(true, value.cardInfo.unitShard.star);
            setStars(false, value.cardInfo.terrainShard.star);


            //check if gameObject is active
            if (gameObject.activeInHierarchy)
            {
                RenderCard();
            }
            else
            {
                isForceRender = true;
            }
        }
    }

    private bool isForceRender = false;
        
    private void RenderCard()
    {
        StartCoroutine(Common.RenderRuneAvatar(_cardConfig.cardInfo.unitShard.icon, unitImage, (sprite) =>
        {
            unitImage.gameObject.SetActive(true);
            unitImage.color = Color.white;
        }));
        StartCoroutine(Common.RenderRuneAvatar(_cardConfig.cardInfo.terrainShard.icon, terrainImage, (sprite) =>
        {
            terrainImage.gameObject.SetActive(true);
            terrainImage.color = Color.white;
        }));

        setStars(true, _cardConfig.cardInfo.unitShard.star);
        setStars(false, _cardConfig.cardInfo.terrainShard.star);
    }
        
        private void setStars(bool isUnit, int stars)
        {
            if (stars == 3) return;
            var list = isUnit ? unitStars : terrainStars;
            list[2].SetActive(false);
            if (stars == 2) return;
            list[1].SetActive(false);
        }
    }
