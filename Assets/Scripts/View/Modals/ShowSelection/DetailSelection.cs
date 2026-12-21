using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DetailSelection : MonoBehaviour
{
   public bool isClick;
   public GameObject tickTemplate;
   public string contentSelection;
   private bool toogle=true;
   public TMP_Text textDetai;
   [SerializeField] private Image frameBtn;
   [SerializeField] private Sprite templateDefault;
   [SerializeField] private Sprite templateActive;
   public Action<string,bool> beforeSelect;


   public void ToogleSelect()
   {
      beforeSelect?.Invoke(contentSelection,toogle);
      tickTemplate.SetActive(toogle);
      if (toogle) frameBtn.sprite = templateActive;
      else frameBtn.sprite = templateDefault;
      this.toogle=!toogle;
   }

   public void ResetUI()
   {
      tickTemplate.SetActive(false);
      toogle = true;
      frameBtn.sprite = templateDefault;
   }
}
