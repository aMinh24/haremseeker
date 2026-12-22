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
         if (_currentMission == null) return;
  
         if (_textTitleMission != null) _textTitleMission.text = _currentMission.Name;
         //render task
         if (_currentMission.Tasks != null && _prefabTask != null && parentTask != null)
         {
            foreach (var ItemTask in _currentMission.Tasks)
            {
               if (ItemTask == null) continue;
               GameObject objTask = Instantiate(_prefabTask, parentTask);
               objTask.SetActive(true);
               var label = objTask.GetComponentInChildren<TMP_Text>();
               if (label != null) label.text = ItemTask.Name;
            }
         }
         //render reward
         if (_currentMission.Rewards != null && _prefabReward != null && parentReward != null)
         {
            foreach (var ItemReward in _currentMission.Rewards)
            {
               GameObject objTask = Instantiate(_prefabReward, parentReward);
               objTask.SetActive(true);
               var label = objTask.GetComponentInChildren<TMP_Text>();
               if (label != null) label.text = ItemReward;
            }
         }
         if (_refreshContentAccomplished != null) _refreshContentAccomplished.RefreshContentFitters();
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
         var mission = allMission?.Mission?.FirstOrDefault(m => m != null && m.Id == id);
         return mission?.CurrentLang;
      }
      catch (Exception e)
      {
         Debug.LogError(e.Message);
      }

      return null;
   }

   #endregion
}
