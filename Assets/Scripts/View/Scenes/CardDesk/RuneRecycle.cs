using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class RuneRecycle : MonoBehaviour
{
    //---UI Element---
     [SerializeField] Toggle btnToggle;
     [SerializeField]   Image imgBtnToggle;
    //---GameObject---
     [SerializeField] private GameObject ContainerReceive;
     [SerializeField] private GameObject ContainerUnit; //containerRight
     [SerializeField] private GameObject objBackDropPool; //containerRight
     //---List---
     [SerializeField] private List<Sprite> imgBtnsSprites = new List<Sprite>();
     //---control---
     [SerializeField] private DraggableGroups draggableGroups;
    //---Debug---
public CanvasGroup cvDebug;

    void Awake()
    {
        btnToggle.onValueChanged.AddListener(OnToggleValueChanged);
    }

    private void Start()
    {
        if (ServerController.IsDevServer)
        {
            cvDebug.alpha=1;
            cvDebug.interactable = true;
            cvDebug.blocksRaycasts = true;
        }
        else
        {
            cvDebug.alpha=1;
            cvDebug.interactable = true;
            cvDebug.blocksRaycasts = true;
        }
    }

    private void OnToggleValueChanged(bool isOn)
    {
        if (draggableGroups != null && draggableGroups.draggingCard != null) return;
        SoundManager.Instance?.PlaySfx(SfxClips.Click);
        if (isOn)
        {
            Debug.Log("Toggle is ON");
            OnToggleOn();
        }
        else
        {
            Debug.Log("Toggle is OFF");
            OnToggleOff();
        }
    }


    #region Event
    private void OnToggleOn()
    {
        imgBtnToggle.sprite = imgBtnsSprites[1];
        ContainerReceive.SetActive(true);
        ContainerUnit.SetActive(false);
    }

    // Hàm xử lý khi Toggle được tắt
    private void OnToggleOff()
    {
        objBackDropPool.SetActive(false);
        imgBtnToggle.sprite = imgBtnsSprites[0];
        ContainerReceive.SetActive(false);
        ContainerUnit.SetActive(true);
    }
    

    #endregion
}
