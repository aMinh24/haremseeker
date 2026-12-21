using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class GameLoadingController : MonoBehaviour
{
    public GameLoading gameLoading;
    public ColorAnimate blackBG;

    public Action OnGameLoaded;


    private void Start()
    {
        StartCoroutine(CheckAndDestroyGameLoading());
    }

    public void SetGameLoading(bool isLoadedFromAnotherScene = false)
    {
        if (Common.gameConfig.isGameLoaded)
        {
            blackBG.gameObject.SetActive(true);

            if (isLoadedFromAnotherScene)
            {
                blackBG.duration = 0.5f;
                blackBG.hide();
                
                StartCoroutine(Common.delayCoroutine(blackBG.duration, () =>
                {
                    blackBG.gameObject.SetActive(false);
                }));
                if(gameLoading!=null) DestroyImmediate(gameLoading.gameObject);
            }
            else
            {
                blackBG.gameObject.SetActive(false);
                if (gameLoading != null) StartCoroutine(gameLoading.Hide());
            }
            
            // StartCoroutine( gameLoading.Hide());
            
            StartCoroutine(Common.delayCoroutine(0.1f, () =>
            {
                blackBG.GetComponent<Image>().raycastTarget = false;
            }));
            
            OnGameLoaded?.Invoke();
        }
        else
        {
            MouseMgr.SetVisible(false);

            print("gameloading completed");
            StartCoroutine(
                Common.delayCoroutine(4f, () =>
                {
                    StartCoroutine(gameLoading.Hide(() =>
                    {
                   
                        MouseMgr.SetVisible(true);
                        Common.gameConfig.isGameLoaded = true;
                        // StartCoroutine(CheckDataProcess());
                        OnGameLoaded?.Invoke();
                    }));
                })
            );
        }
    }
    private IEnumerator CheckAndDestroyGameLoading()
    {
        yield return new WaitForSeconds(10f);
        if (gameLoading != null)
        {
            var loadingGo = gameLoading.gameObject;
            gameLoading = null;
            Destroy(loadingGo);
        }
        if (blackBG != null) blackBG.gameObject.SetActive(false);
        MouseMgr.SetVisible(true);
        Common.gameConfig.isGameLoaded = true;
        OnGameLoaded?.Invoke();
    }
}
