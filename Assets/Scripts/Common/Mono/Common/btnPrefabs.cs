using System;
using System.Collections.Generic;
using System.Linq;
using EditorCools;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class btnPrefabs : MonoBehaviour
{

    
    public GameObject text;
    public GameObject textImage;
    public bool isCheck = false;
    
    public void Update()
    {
        if (!isCheck)
        {
            text.SetActive(false);
            textImage.SetActive(true);
            
        }
        else
        {
            text.SetActive(true);
            textImage.SetActive(false);
        }


    }

}
