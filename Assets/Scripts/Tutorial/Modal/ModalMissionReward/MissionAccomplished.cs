using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BaseTutorial;
using TMPro;
using UnityEngine;

public class MissionAccomplished : MonoBehaviour
{
   private BaseTutorialMissionLang _currentMission;
   [SerializeField] private TMP_Text _textTitleMission;
   [SerializeField] private GameObject _prefabTask;
   [SerializeField] private GameObject _prefabReward;
   [SerializeField] private Transform parentTask,parentReward;
   [SerializeField] private ContentFitterRefresh _refreshContentAccomplished;
   public void SetData(string id) //id of that mission
   {
      try
      {
         _currentMission = GetMissonById(id);
  
         _textTitleMission.text = _currentMission.Name;
         //render task
         foreach (var ItemTask in _currentMission.Tasks)
         {
            GameObject objTask = Instantiate(_prefabTask,parentTask);
            objTask.SetActive(true);
            objTask.GetComponentInChildren<TMP_Text>().text = ItemTask.Name;
         }
         //render reward
         foreach (var ItemReward in _currentMission.Rewards)
         {
            GameObject objTask = Instantiate(_prefabReward,parentReward);
            objTask.SetActive(true);
            objTask.GetComponentInChildren<TMP_Text>().text = ItemReward;
         }
         _refreshContentAccomplished.RefreshContentFitters();
      }
      catch (Exception e)
      {
         Debug.LogError(e.Message);
      }
   }
   
   
   
   #region Logic
   private BaseTutorialMissionContentData GetAllMission()
   {
      return Common.BaseTutorialMissionContentData;
   }
   private BaseTutorialMissionLang GetMissonById(string id)
   {
      BaseTutorialMissionContentData allMission = GetAllMission();
      try
      {
         var mission = allMission.Mission.FirstOrDefault(m => m.Id == id);
         return mission.CurrentLang;
      }
      catch (Exception e)
      {
         Debug.LogError(e.Message);
      }

      return null;
   }

   #endregion
}
