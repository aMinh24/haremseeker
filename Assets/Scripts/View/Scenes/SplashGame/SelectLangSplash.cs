using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
using AYellowpaper;
using AYellowpaper.SerializedCollections;
public class SelectLangSplash : MonoBehaviour
{
    private string  selectLang = "en";
    public List<Sprite> spriteState = new List<Sprite>();  //0 unactive, 1 active
    
    public SerializedDictionary<string, GameObject> animations = new SerializedDictionary<string, GameObject>();
    public SerializedDictionary<string, Image> btns = new SerializedDictionary<string, Image>();

    public CanvasGroup canvasGr;
    private readonly Throttle _throttle = new Throttle(2);
    public Action OnSelectConfirm;

    public void GoToGame()
    {
        _throttle.Run(async () =>
        {
            canvasGr.DOFade(0, 0.4f).SetEase(Ease.InQuart).OnComplete(() =>
            {
                ModalController.Instance.CloseModal(this.gameObject);
                OnSelectConfirm?.Invoke();
            });
        });
    }

    public void OnSelect(string value)
    {
        selectLang = value;
        GameSettingsController.Instance.SetLanguage(selectLang);
        ResetStateButton();
        animations[value].SetActive(true);
        btns[value].sprite = spriteState[1];
        switch(value){

            case "vi":{
                break;
            }
            case "en":{
                break;
            }
            case "fr":{
                break;
            }
            case "es":{
                break;
            }
            case "ru":{
                break;
            }
            case "zh":{
                break;
            }
        }
    }

    private void ResetStateButton()
    {
        foreach(var e in animations.Values){
            e.SetActive(false);
        }
        foreach(var e in btns.Values){
            e.sprite = spriteState[0];
        }
    }

    public void OpenPanel(Action selectConfirm)
    {
        OnSelectConfirm = selectConfirm;
        OnSelect("en");
        Debug.Log("Open modal select language in tutorial");
    }
}
