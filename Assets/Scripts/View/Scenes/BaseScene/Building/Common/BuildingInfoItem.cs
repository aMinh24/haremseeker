using System;
using System.Collections.Generic;
using System.Linq;
using EditorCools;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

using UnityEngine.UI;
public class BuildingInfoItem : MonoBehaviour
{
    public List<Sprite> imgRatingStar;
    public List<GameObject> objRating;
    private float widthHolder = 272;
    private float widthInner = 0f;
    public GameObject inner;

    private void Start()
    {
        // setRatingStar(5);
    }
    [Button]
    public void percentHolder()
    {
        
        setPercent(Mathf.Clamp(50,0,100));
    }

    public void setPercent(int input)
    {
        double percentage = input / 100.0;
        double width = widthHolder * percentage;

        RectTransform rectTransform = inner.GetComponent<RectTransform>();
        rectTransform.sizeDelta = new Vector2((float)width, rectTransform.sizeDelta.y);
    }


    public void setRatingStar(int input)
    {
        if (input >= 1 && input <= 5)
        {
            for (int i = 0; i < input; i++)
            {
                objRating[i].GetComponent<Image>().sprite = imgRatingStar[1];
            }

            for (int i = input; i < 5; i++)
            {
                objRating[i].GetComponent<Image>().sprite = imgRatingStar[0];
            }
        }
    }


}

