using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using BaseTutorial;
using Constants;
using DG.Tweening;
using NaughtyAttributes;
using Newtonsoft.Json;
using Spine.Unity;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using HaremSeeker.Contracts;

public class ModalMissionReward : MonoBehaviour
{
   public enum TypeMissionReward
   {
      Accomplished,
      Resources
   }

   public Action OnComplete;
   public Func<string,List<Reward>,Task> OnAfterDisplayReward;
   [SerializeField] private SkeletonGraphic skeletonChest;
   [SerializeField] private MissionAccomplished _objAccomplished;
   [SerializeField] private MissionBuilding _objResources_Building;
   [SerializeField] private MissionItem _objResources_Item;
   [SerializeField] private GameObject _objChest;
   
   [SerializeField] private MissonNewbieChest _objResources_Chest;
   [SerializeField] private Button btnSubmit;

   [SerializeField] private List<DetailFeatureReward> _DetailFeatureRewards = new List<DetailFeatureReward>();
   
   [SerializeField] private Sprite _imgBuildingSlot;
   [SerializeField] private TMP_Text _titleModal;
   [SerializeField] private ParticleSystem FXResource;
   public Action<List<Reward>> onAfterCloseModal;
   
   [Header("Claim Reward Variable")]
   private int _maxRewardCount, _currentIndexReward = 0;

   private List<Reward> _Rewards = new List<Reward>();     
   //debug
   public string NV = "NV1";
   public TypeMissionReward RewardType = TypeMissionReward.Accomplished;


   private void Awake()
   {
      StartCoroutine(Common.loadSkeleton(
        "@Assets/Effect VFX/RuongDong.asset",
         (asset, data, skeletonChest) =>
         {
         }));
   }

   /// <summary>
   /// Accomplished -> need a ID of this misssion
   /// Resources -> need a achivement reward of this mission
   /// </summary>
   /// <param name="TypeModal"></param>
   /// <param name="data"></param>
   public void SetData(TypeMissionReward TypeModal, string idMission)
   {
      NV = idMission;
      _currentIndexReward = 0;
      _maxRewardCount = 0;
      _Rewards = new List<Reward>();

      try
      {
         RpcAchievement rewardAchivement = null;
         var questDict = Common.gameConfig?.GameStorage?.QuestDictionary;
         if (questDict != null &&
             questDict.TryGetValue(QuestCategories.tutorial.ToString(), out var tutorialCat) &&
             tutorialCat?.Achievements != null)
         {
            rewardAchivement = tutorialCat.Achievements.FirstOrDefault(a => a != null && a.Id == idMission);
         }

         SetDataToFeatureRewards();

         switch (TypeModal)
         {
            case TypeMissionReward.Accomplished:
               //sound fx complete mission
               SoundManager.Instance?.PlaySfx(SfxClips.CompleteMission);

               ActiveObject(false);
               if (_objAccomplished != null)
               {
                  _objAccomplished.gameObject.SetActive(true);
                  _objAccomplished.SetData(NV);
               }
               if (_titleModal != null)
               {
                  _titleModal.text = LanguageKeys.TutorialMissonAccomplished.Text();
               }

               if (btnSubmit != null)
               {
                  btnSubmit.onClick.RemoveAllListeners();
                  if (SceneManager.GetActiveScene().name == "BaseScene")
                  {
                     btnSubmit.onClick.AddListener(() =>
                     {
                        AnimateFade(false, () =>
                        {
                           SoundManager.Instance?.FadeInBgVolume(0.4f); //open again soundBr when close modal
                           OnComplete?.Invoke();
                           ModalController.Instance?.CloseModal(this.gameObject);
                        }); //fade out modal
                     });
                  }
                  else
                  {
                     btnSubmit.onClick.AddListener(() =>
                     {
                        Common.LoadScene(GameScenes.BaseScene, new RSLoadSceneData()
                        {
                           initSceneData = new ()
                           {
                              action = SceneActions.ClaimTutorialRewards
                           }
                        });
                     });

                     var btnLabel = btnSubmit.gameObject.GetComponentInChildren<TMP_Text>();
                     if (btnLabel != null) btnLabel.text = LanguageKeys.CommonBackBtn.Text();
                  }
               }
               break;
            case TypeMissionReward.Resources:
               _Rewards = TryDeserializeRewards(rewardAchivement?.Rewards);
               if (_Rewards.Count == 0)
               {
                  Logger.Warning("ModalMissionReward", $"Missing tutorial achievement or rewards for '{idMission}'. Showing safe fallback.");
                  ActiveObject(false);
                  if (_titleModal != null)
                  {
                     _titleModal.text = LanguageKeys.TutorialMissonReward.Text();
                  }
                  if (_objAccomplished != null)
                  {
                     _objAccomplished.gameObject.SetActive(true);
                     _objAccomplished.SetData(NV);
                  }
                  SetCloseButtonFallback(true);
                  return;
               }

               if (NV == "NV7" && _objResources_Chest != null)
               {
                  ActiveObject(false);
                  if (_titleModal != null)
                  {
                     _titleModal.text = LanguageKeys.TutorialMissonReward.Text();
                  }
                  _objResources_Chest.gameObject.SetActive(true);
                  _objResources_Chest.rewards = _Rewards;

                  //event
                  _objResources_Chest.OnComplete += () =>
                  {
                     OnComplete?.Invoke();
                     ModalController.Instance?.CloseModal(this.gameObject);
                  };
                  _objResources_Chest.OnFadeIn += () =>
                  {
                     AnimateFade();
                  };
                  _objResources_Chest.OnFadeOut += () =>
                  {
                     AnimateFade(false);
                  };
                  _objResources_Chest.OnSequendFadeOutIn += () =>
                  {
                     StartCoroutine(SequendAnimateFadeInOut());
                  };
                  _objResources_Chest.openChest();
               }
               else
               {
                  SoundManager.Instance?.PlaySfx(SfxClips.ClaimRewardTutorial);
                  ActiveObject(false);
                  if (_titleModal != null)
                  {
                     _titleModal.text = LanguageKeys.TutorialMissonReward.Text();
                  }
                  _maxRewardCount = _Rewards.Count;
                  RenderDataByReward(_Rewards[_currentIndexReward], NV);
               }
               break;
            default:
               Debug.LogError("SOME THING WRONG IN SET DATA");
               SetCloseButtonFallback(true);
               break;
         }
      }
      catch (Exception e)
      {
         SetCloseButtonFallback(true);
         UnityEngine.Debug.LogException(e);
      }
   }

   private List<Reward> TryDeserializeRewards(string rawRewards)
   {
      if (string.IsNullOrWhiteSpace(rawRewards)) return new List<Reward>();
      var trimmed = rawRewards.Trim();
      if (!trimmed.StartsWith("[")) return new List<Reward>();

      try
      {
         return JsonConvert.DeserializeObject<List<Reward>>(trimmed) ?? new List<Reward>();
      }
      catch (Exception e)
      {
         Logger.Warning("ModalMissionReward", $"Failed to parse tutorial rewards JSON for '{NV}': {e.Message}");
         return new List<Reward>();
      }
   }

   private void SetCloseButtonFallback(bool invokeOnComplete = true)
   {
      if (btnSubmit == null)
      {
         if (invokeOnComplete) OnComplete?.Invoke();
         return;
      }

      btnSubmit.onClick.RemoveAllListeners();
      btnSubmit.onClick.AddListener(() =>
      {
         AnimateFade(false, () =>
         {
            SoundManager.Instance?.FadeInBgVolume(0.4f);
            if (invokeOnComplete) OnComplete?.Invoke();
            ModalController.Instance?.CloseModal(this.gameObject);
         });
      });
   }

   private void OnDestroy()
   {
      onAfterCloseModal?.Invoke(_Rewards ?? new List<Reward>());
      if (btnSubmit != null) btnSubmit.onClick.RemoveAllListeners();

      try
      {
         OnAfterDisplayReward?.Invoke(NV, _Rewards ?? new List<Reward>());
      }
      catch (Exception e)
      {
         UnityEngine.Debug.LogException(e);
      }
   }

   private void RenderDataByReward(Reward reward, string idNV = "")
   {
      try
      {
         if (reward == null || string.IsNullOrEmpty(reward.Id))
         {
            Logger.Warning("ModalMissionReward", $"Encountered empty reward entry for '{NV}'.");
            SetCloseButtonFallback(true);
            return;
         }

         SoundManager.Instance?.PlaySfx(SfxClips.ClaimRewardTutorial);

         if (idNV == "NV10" && _objChest != null)
         {
            //active template chest
            _objChest.SetActive(true);
            //set action button confirm -> RenderDataByReward(_Rewards[_currentIndexReward]);
            if (btnSubmit != null)
            {
               btnSubmit.onClick.RemoveAllListeners();
               btnSubmit.onClick.AddListener(() =>
               {
                  if (_objChest != null) _objChest.SetActive(false);
                  if (_Rewards == null || _currentIndexReward >= _Rewards.Count)
                  {
                     AnimateFade(false, () =>
                     {
                        OnComplete?.Invoke();
                        ModalController.Instance?.CloseModal(this.gameObject);
                     });
                     return;
                  }
                  StartCoroutine(SequendAnimateFadeInOut(afterFadeIn: () => //render new reward
                  {
                     if (_Rewards != null && _currentIndexReward < _Rewards.Count)
                     {
                        RenderDataByReward(_Rewards[_currentIndexReward]);
                     }
                     else
                     {
                        OnComplete?.Invoke();
                        ModalController.Instance?.CloseModal(this.gameObject);
                     }
                  }));
               });
            }
            return;
         }

         string typeID = SeparateCharacters(reward.Id);
         string numberPart = ExtractNumbers(reward.Id);
         Debug.Log("mission reward id :" + typeID + "/" + numberPart);

         switch (typeID)
         {
            case "BD": //building
               Debug.Log("mission reward case Building");
               ActiveObject(false);
               if (_objResources_Building != null)
               {
                  _objResources_Building.gameObject.SetActive(true);
                  _objResources_Building.SetDataBuilding(reward.Id, SetSortingLayerSpine() + 1);
               }
               break;
            case "MSLT": //building slot
               Debug.Log("mission reward SLOT");
               ActiveObject(false);
               if (_objResources_Item != null)
               {
                  _objResources_Item.gameObject.SetActive(true);
                  _objResources_Item.SetDataBuildingSLot("+1 " + LanguageKeys.AddBuildingSlot.Text());
               }
               break;
            case "R": //resource (iron . .. )
               Debug.Log("mission reward resources");
               ActiveObject(false);
               if (_objResources_Item != null)
               {
                  _objResources_Item.gameObject.SetActive(true);
                  _objResources_Item.SetDataItem(reward.Id, reward.Quantity, false);
               }
               break;
            case "GFTE": //UnLock Feature
               Debug.Log("mission reward UnLock Feature");
               ActiveObject(false);
               var FeatureUnLock = _DetailFeatureRewards?.FirstOrDefault(r => r != null && r.id == numberPart);
               if (FeatureUnLock != null && _objResources_Item != null)
               {
                  _objResources_Item.gameObject.SetActive(true);
                  _objResources_Item.SetDataItem(FeatureUnLock, 1);
               }
               else
               {
                  Logger.Warning("ModalMissionReward", $"Missing feature reward detail for '{reward.Id}'.");
               }
               break;
            default:
               Logger.Warning("ModalMissionReward", $"Unhandled tutorial reward id: {reward.Id}");
               break;
         }

         _currentIndexReward++;

         //Button event next reward || currentIndex>max -> close modal
         if (btnSubmit != null)
         {
            btnSubmit.onClick.RemoveAllListeners();
            btnSubmit.onClick.AddListener(() =>
            {
               SoundManager.Instance?.PlaySfx(SfxClips.ClaimResource);
               if (_Rewards == null || _currentIndexReward >= _maxRewardCount || _currentIndexReward >= _Rewards.Count)
               {
                  AnimateFade(false, () => //fade out -> close modal
                  {
                     Debug.Log("CLOSE MODAL MISSION REWARD");
                     OnComplete?.Invoke();
                     ModalController.Instance?.CloseModal(this.gameObject);
                  }); //fade out modal
               }
               else
               {
                  StartCoroutine(SequendAnimateFadeInOut(afterFadeIn: () => //render new reward
                  {
                     if (_Rewards != null && _currentIndexReward < _Rewards.Count)
                     {
                        RenderDataByReward(_Rewards[_currentIndexReward]);
                     }
                     else
                     {
                        OnComplete?.Invoke();
                        ModalController.Instance?.CloseModal(this.gameObject);
                     }
                  }));
               }
            });
         }
      }
      catch (Exception e)
      {
         SetCloseButtonFallback(true);
         UnityEngine.Debug.LogException(e);
      }
   }
   public string SeparateCharacters(string input)
   {
      if (string.IsNullOrEmpty(input)) return string.Empty;
      Regex regex = new Regex(@"^[A-Za-z]+");
      System.Text.RegularExpressions.Match match = regex.Match(input);
      return match.Value;
   }
   public string ExtractNumbers(string input)
   {
      if (string.IsNullOrEmpty(input)) return string.Empty;
      Regex regex = new Regex(@"\d+");
      System.Text.RegularExpressions.Match match = regex.Match(input);
      return match.Value;
   }

   private void ActiveObject(bool temp)
   {
      if (_objAccomplished != null) _objAccomplished.gameObject.SetActive(temp);
      if (_objResources_Building != null) _objResources_Building.gameObject.SetActive(temp);
      if (_objResources_Item != null) _objResources_Item.gameObject.SetActive(temp);
      if (_objResources_Chest != null) _objResources_Chest.gameObject.SetActive(temp);
   }

   private void Exit()
   {
      ModalController.Instance?.CloseModal();
   }

   private int SetSortingLayerSpine()
   {
      try
      {
         Canvas canvas = GetComponent<Canvas>();
         return canvas != null ? canvas.sortingOrder : 1;
      }
      catch (Exception e)
      {
         Debug.LogError(e.Message);
         return 1;
      }
   }

   private void SetDataToFeatureRewards()
   {
      try
      {
         var features = Common.BaseTutorialMissionContentData?.Features?.CurrentLang;
         if (features == null || _DetailFeatureRewards == null) return;

         foreach (var data in features)
         {
            if (data == null) continue;
            var featureReward = _DetailFeatureRewards.FirstOrDefault(i => i != null && int.TryParse(i.id, out var fid) && fid == data.id);
            if (featureReward != null) featureReward.contentData = data.content;
         }
      }
      catch (Exception e)
      {
         Debug.LogException(e);
      }
   }

   #region Animate

   public void AnimateFade(bool fadeIn = true, Action afterFadeOut = null, Action afterFadeIn = null)
   {
      RectTransform rectTran = this.GetComponent<RectTransform>();
      CanvasGroup canvasGr = this.GetComponent<CanvasGroup>();
      if (rectTran == null || canvasGr == null)
      {
         if (fadeIn) afterFadeIn?.Invoke();
         else afterFadeOut?.Invoke();
         return;
      }

      //creat sequence animation
      Sequence sequence = DOTween.Sequence();
      if (fadeIn) //xuat hien tu duoi len
      {
         canvasGr.alpha = 0f;
         rectTran.anchoredPosition = new Vector2(0, -120);

         afterFadeIn?.Invoke();

         sequence.Append(rectTran.DOAnchorPosY(0, 0.4f).SetEase(Ease.OutExpo));
         sequence.Join(canvasGr.DOFade(1f, 0.4f).SetEase(Ease.OutExpo));

         if (FXResource != null) FXResource.Play();
      }
      else //bien mat tu giua len
      {
         canvasGr.alpha = 1f;
         sequence.Append(canvasGr.DOFade(0f, 0.3f).SetEase(Ease.InExpo));

         sequence.Join(rectTran.DOAnchorPosY(100, 0.3f).SetEase(Ease.InExpo)).OnComplete(() =>
         {
            if (FXResource != null) FXResource.Stop();
            afterFadeOut?.Invoke();
         });
      }
      // Start the sequence
      sequence.Play();
   }

   public IEnumerator SequendAnimateFadeInOut(Action affterFadeOut=null,Action afterFadeIn=null)
   {

      AnimateFade(false,afterFadeOut:affterFadeOut); //close modal
      yield return new WaitForSeconds(0.5f);
      AnimateFade(afterFadeIn: afterFadeIn); //render new reward 
   }
   #endregion
   #region DEBUG
   [Button]
   public void DebugTypeAccomplished()
   {
      SetData(TypeMissionReward.Accomplished,NV);
   }
   [Button]
   public void DebugTypeRewards()
   {
      _maxRewardCount = 0;
      _currentIndexReward = 0;
      SetData(TypeMissionReward.Resources,NV);
   }

   [Button]
   public void RenderDebug()
   {
      SetData(RewardType, NV);
   }
   [Button]
   public void AnimateFaceIn()
   {
      AnimateFade();
   }
   [Button]
   public void AnimateFaceOut()
   {
      AnimateFade(false);
   }
   [Button]
   public void AnimateFaceInAndOut()
   {
      StartCoroutine(SequendAnimateFadeInOut());
   }
   #endregion
}


[Serializable]
public class DetailFeatureReward
{
   public string id;
   public Sprite icon;
   public string nameFeature;
   public string nameFeature_vi;
   public string contentData;
   public LocalizedString name = new();

   public string GetNameByLang()
   {
      // if (GameSettingsController.Instance.gameSettings.langCode == "vi") return nameFeature_vi;
      // else return nameFeature;
      return (name != null) ? name.GetLocalizedString() : nameFeature;
   }
   
}
