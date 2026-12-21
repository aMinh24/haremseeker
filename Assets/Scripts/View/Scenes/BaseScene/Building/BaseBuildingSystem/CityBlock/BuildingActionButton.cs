using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BuildingActionButton : MonoBehaviour
{

    [Serializable]
    public class FeatureButtonImage
    {
        public string name;
        public Sprite sprite;
    }
    
    public Image icon; 
    public HorizontalLayoutGroup iconWrapperLayout;
    public TextMeshProUGUI label;
    
    public List<FeatureButtonImage> FeatureButtonImages;
    
    public void RenderButton(string buttonName,string imageName)
    {
        var featureButtonImage = FeatureButtonImages.Find(fbi => fbi.name == imageName);
        icon.sprite = featureButtonImage.sprite;

        switch (imageName)
        {
            case "icon-egg-1":
                iconWrapperLayout.padding.left = 12;
                break;
            case "icon-egg-2":
                iconWrapperLayout.padding.left = 3;
                break;
        }
        
        label.text = buttonName;
    }
    
    
}
