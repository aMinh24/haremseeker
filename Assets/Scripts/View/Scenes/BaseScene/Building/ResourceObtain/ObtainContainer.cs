using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Spine;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum ImgState
{
    Reward,
    Rewards,
    Building,
}
public class ObtainContainer : MonoBehaviour
{
    [Header("UI")]
    public TextMeshProUGUI resourceNameTMP;
    public Transform listContainerTrans;
    public Button btnClaim;
    public Button btnClaimx2;

    [Header("Prefabs")]
    public GameObject itemPrefab;

    [Header("Data")]
    public Dictionary<string,int> resources;
    public Action<string,Image> renderImage = null;

    public void Start()
    {
        if (resources.Count > 0)
        {
            foreach(var resource in resources)
            {
                var itemObj = Instantiate(itemPrefab,listContainerTrans);
                var controller = itemObj.GetComponent<ObtainedItem>();
                controller.resourceData = resource;
                controller.renderImage = renderImage;

            }
        }
        
        btnClaim.onClick.AddListener(() =>
        {
            Close();
        });
    }

    public void Close()
    {
        ModalController.Instance.CloseModal();
    }
    
}
