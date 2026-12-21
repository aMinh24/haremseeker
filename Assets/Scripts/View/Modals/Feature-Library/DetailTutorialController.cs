using System;
using System.Collections;
using System.Collections.Generic;
using BaseTutorial;
using UnityEngine;

public class DetailTutorialController : MonoBehaviour
{
    [SerializeField] private DetailTask _prefabTask;
    [SerializeField] private Transform _Parent;
    [SerializeField] private GameObject modalNoti;
    private void Start()
    {
        BaseTutorialMissionContentData dataTutorial = GetAllMission();
      // dataTutorial.Mission[0].CurrentLang.Tasks[0]
      foreach (var missionContent in dataTutorial.Mission)
      {
          foreach (var task in missionContent.CurrentLang.Tasks)
          {
            //  missionContent.CurrentLang.Tasks.
            if (task.GuideName is null) continue;
            DetailTask prefab= Instantiate(_prefabTask, _Parent);
            prefab.gameObject.SetActive(true);
            prefab.nameTask.text = task.GuideName;
            prefab.OnSelect += () =>
            {
                ModalController.Instance.OpenModal(modalNoti, modal =>
                {
                    ModalNotiTutorial NotiTutorial = modal.GetComponent<ModalNotiTutorial>();
                    NotiTutorial.CurrentTask = task;
                },showPopupAnimation:false);
            } ;
          }
      }
    }

    private BaseTutorialMissionContentData GetAllMission()
    {
        return Common.BaseTutorialMissionContentData;
    }
}
