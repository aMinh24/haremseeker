using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class ShowSelectionController : MonoBehaviour
{
   public string ReportContent;
   public UserInfoData UserReported;
   [Header("UI Button")]
   [SerializeField] private Button frameButton;

   [Header("List data")] 
   public GameObject titlePrefab;
   [SerializeField] private Transform ContentParent;
   public List<string> datas = new List<string>();
   private List<DetailSelection> curentTile = new List<DetailSelection>();
   public ContentFitterRefresh _listSizeRefresher = null;
   private void Start()
   {
      foreach (var data in datas)
      {
         GameObject titleData = Instantiate(titlePrefab, ContentParent);
         DetailSelection titleDetail = titleData.GetComponent<DetailSelection>();
         titleDetail.beforeSelect += ResetAllTitle;
         titleDetail.contentSelection = data;
         titleDetail.textDetai.text = data;
         curentTile.Add(titleDetail);
      }
      _listSizeRefresher.RefreshContentFitters();
   }

   public void ResetAllTitle(string contentDetail,bool toogle)
   {
      foreach (var title in curentTile)
      {
         title.GetComponent<DetailSelection>().ResetUI();
      }

      ReportContent = contentDetail;
      if (toogle) frameButton.interactable = true;
   }

   public void ConfirmReport()
   {
      
      ModalController.Instance.ShowConfirm(
         LanguageKeys.CommonConfirmBtn.Text(),
         "You are about to report "+"<color=red>" + UserReported.name + "</color>" +" for "+ReportContent,
         onOk: async () =>
         {
            await ServerController.Instance.RpcClient.ReportAbuse(Common.gameConfig.Session, ReportContent);
            ModalController.Instance.ShowAlert(
               "Block Confirm",
               "Thanks for submitting your player report on "+"<color=red>" + UserReported.name + "</color>"+" for "+ReportContent+".Your report helps us keep Runeseeker a fair, safe and fun game for everyone.",
               onOk: CloseModal
            
            );
         }, shouldCloseAfterOk: true
      );
   }
   public void CloseModal()
   {
      this.gameObject.SetActive(false);
   }
}
