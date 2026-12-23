using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.UI;
using UnityEngine.AddressableAssets.ResourceLocators;
using UnityEngine.ResourceManagement.AsyncOperations;


public class AdressablesManager : MonoBehaviour
{
    [SerializeField]
    private AssetReferenceTexture2D elementFireReference;

    // Label strings to load
    [SerializeField]
    private string key;

    //[SerializeField]
    //private Image imgElementFire;

    private AsyncOperationHandle<GameObject> opHandle;

    void Start()
    {
        Addressables.InitializeAsync().Completed += AdressablesManager_Completed;
    }

    private void AdressablesManager_Completed(AsyncOperationHandle<IResourceLocator> obj)
    {
        opHandle = Addressables.LoadAssetAsync<GameObject>(key);
        //elementFireReference.LoadAssetAsync<Texture2D>();
    }

    // Update is called once per frame
    void Update()
    {
        //if (elementFireReference.Asset != null && imgElementFire != null)
        //{
        //    Texture2D texture = elementFireReference.Asset as Texture2D;
        //    Sprite sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f));
        //    imgElementFire.sprite = sprite;

        //    Color currentColor = imgElementFire.color;
        //    currentColor.a = 1.0f;
        //    imgElementFire.color = currentColor;
        //    Debug.Log("Image loaded as an assets and asscocialed with raw iamge...");
        //}
    }

    void OnDestroy()
    {
        if (opHandle.IsValid())
        {
            Addressables.Release(opHandle);
        }
    }
}
