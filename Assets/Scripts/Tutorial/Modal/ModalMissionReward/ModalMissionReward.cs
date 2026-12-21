using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using BaseTutorial;
using Constants;
using DG.Tweening;
using HaremSeeker.Offline;
using NaughtyAttributes;
using Newtonsoft.Json;
using Spine.Unity;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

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
   public async void SetData(TypeMissionReward TypeModal,string  idMission)
   {

      NV = idMission;
      
      try
      {
          var rewardAchivement = Common.gameConfig.GameStorage.QuestDictionary[QuestCategories.tutorial.ToString()].Achievements.ToList().Find(Achievement=>Achievement.Id==idMission);
          SetDataToFeatureRewards();
         
         switch (TypeModal)
         {
            case TypeMissionReward.Accomplished:
               //sound fx complete mission
               SoundManager.Instance.PlaySfx(SfxClips.CompleteMission);
               
               ActiveObject(false);
               _objAccomplished.gameObject.SetActive(true);
               _objAccomplished.SetData(NV);
               _titleModal.text =LanguageKeys.TutorialMissonAccomplished.Text();
            
               if (SceneManager.GetActiveScene().name == "BaseScene")
               {
                  btnSubmit.onClick.AddListener(() =>
                  {
                     AnimateFade(false,(() =>
                     {
                        SoundManager.Instance.FadeInBgVolume(0.4f); //open again soundBr when close modal
                        OnComplete?.Invoke();
                        ModalController.Instance.CloseModal(this.gameObject);
                     })); //fade out modal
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
                  
                  btnSubmit.gameObject.GetComponentInChildren<TMP_Text>().text = LanguageKeys.CommonBackBtn.Text();
               }
             
               break;
            case TypeMissionReward.Resources:
               if (NV == "NV7")
               {
                //  AnimateFade();
                  ActiveObject(false);
                  _titleModal.text =LanguageKeys.TutorialMissonReward.Text();
                  _objResources_Chest.gameObject.SetActive(true);
                  _Rewards = JsonConvert.DeserializeObject<List<Reward>>(rewardAchivement.Rewards);
                  _objResources_Chest.rewards = _Rewards;
                  // _objResources_Chest.RenderReward(_Rewards);
                  
                 
                  //event
                  _objResources_Chest.OnComplete += () =>
                  {
                     OnComplete?.Invoke();
                     ModalController.Instance.CloseModal(this.gameObject);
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
                 // await ServerController.Instance.Rpc.ClaimAchievement(Common.gameConfig.Session, NV);
               }
               
               else
               {
                // await ServerController.Instance.Rpc.ClaimAchievement(Common.gameConfig.Session, NV);
                 SoundManager.Instance.PlaySfx(SfxClips.ClaimRewardTutorial);
                  ActiveObject(false);
                  _titleModal.text = LanguageKeys.TutorialMissonReward.Text();
                  if (!rewardAchivement.Rewards.Any()) return;
                  _Rewards = JsonConvert.DeserializeObject<List<Reward>>(rewardAchivement.Rewards);
                  _maxRewardCount = _Rewards.Count();

                  RenderDataByReward(_Rewards[_currentIndexReward],NV);
                  
           
               }
               break;
            default:
               Debug.LogError("SOME THING WRONG IN SET DATA");
               break;
         }
      }
      catch (Exception e)
      {
         //in casebug => set event close modal in button reward
         btnSubmit.onClick.RemoveAllListeners();
         btnSubmit.onClick.AddListener(() =>
         {
            ModalController.Instance.CloseModal(this.gameObject);
         });
         UnityEngine.Debug.LogException(e);
      }
   }

   private async void OnDestroy()
   {
      onAfterCloseModal?.Invoke(_Rewards);
      btnSubmit.onClick.RemoveAllListeners();

      OnAfterDisplayReward?.Invoke(NV,_Rewards);
   }
   
   private void RenderDataByReward(Reward reward,string idNV="" )
   {
      try
      {
         SoundManager.Instance.PlaySfx(SfxClips.ClaimRewardTutorial);

         if (idNV=="NV10")
         {
            //active template chest
            _objChest.SetActive(true);
            //set action button confirm -> RenderDataByReward(_Rewards[_currentIndexReward]);
            btnSubmit.onClick.RemoveAllListeners();
            btnSubmit.onClick.AddListener(() =>
            {
               _objChest.SetActive(false);
                  StartCoroutine(SequendAnimateFadeInOut(afterFadeIn:() => //render new reward
                  {
                     RenderDataByReward(_Rewards[_currentIndexReward]);
                  }));
                  
            });
            return;
         }
         
         
         
         string typeID = SeparateCharacters(reward.Id);
         string numberPart = ExtractNumbers(reward.Id);
         Debug.Log("mission reward id :"+typeID+"/"+numberPart);
         
        // if (typeID == "CURS") return; //rsc use to server
        
         switch (typeID)
         {
            case "BD" : //building
               Debug.Log("mission reward case Building");
               ActiveObject(false);
               _objResources_Building.gameObject.SetActive(true);
               _objResources_Building.SetDataBuilding(reward.Id,SetSortingLayerSpine()+1);
               break;
            case "MSLT" : //building slot
               Debug.Log("mission reward SLOT");
               ActiveObject(false);
               _objResources_Item.gameObject.SetActive(true);
               _objResources_Item.SetDataBuildingSLot( "+1 "+LanguageKeys.AddBuildingSlot.Text());
               break;
            case "R" : //resource (iron . .. )
               Debug.Log("mission reward resources");
               ActiveObject(false);
               _objResources_Item.gameObject.SetActive(true);
               _objResources_Item.SetDataItem(reward.Id,reward.Quantity,false);
               break;
            case "GFTE" : //UnLock Feature
               Debug.Log("mission reward UnLock Feature");
               ActiveObject(false);
               _objResources_Item.gameObject.SetActive(true);
                var  FeatureUnLock =_DetailFeatureRewards.Find(reward => reward.id == numberPart);
               _objResources_Item.SetDataItem(FeatureUnLock,1);
               break;
            default:
               /*Debug.Log("CLOSE MODAL MISSION REWARD");
               OnComplete?.Invoke();
               ModalController.Instance.CloseModal(this.gameObject);
               return;*/
               Debug.LogError("SOME THING WRONG >:"+reward.Id);
               break;
         }

         _currentIndexReward++;
         
         //Button event next reward || currentIndex>max -> close modal
         btnSubmit.onClick.RemoveAllListeners();
         btnSubmit.onClick.AddListener(() =>
         {
            SoundManager.Instance.PlaySfx(SfxClips.ClaimResource);
            if (_currentIndexReward >= _maxRewardCount) //nếu là phần quà cuối cùng
            {
               AnimateFade(false,(() => //fade out -> close modal
               {
                  Debug.Log("CLOSE MODAL MISSION REWARD");
                  OnComplete?.Invoke();
                  ModalController.Instance.CloseModal(this.gameObject);
               })); //fade out modal
            }
            else
            {
               StartCoroutine(SequendAnimateFadeInOut(afterFadeIn:() => //render new reward
               {
                  RenderDataByReward(_Rewards[_currentIndexReward]);
               }));

            }
         }); 
      }
      catch (Exception e)
      {
         //in casebug => set event close modal in button reward
         btnSubmit.onClick.RemoveAllListeners();
         btnSubmit.onClick.AddListener(() =>
         {
            OnComplete?.Invoke();
            ModalController.Instance.CloseModal(this.gameObject);
         });
         UnityEngine.Debug.LogException(e);
      }
   }
   public  string SeparateCharacters(string input)
   {
      // Regular expression to match alphabetic characters before numbers
      Regex regex = new Regex(@"^[A-Za-z]+");
      System.Text.RegularExpressions.Match match = regex.Match(input);

      return match.Value;
   }
   public  string ExtractNumbers(string input)
   {
      // Regular expression to match numeric characters
      Regex regex = new Regex(@"\d+");
      System.Text.RegularExpressions.Match match = regex.Match(input);

      return match.Value;
   }
   
   
   
   private void ActiveObject(bool temp)
   {
      _objAccomplished.gameObject.SetActive(temp);
      _objResources_Building.gameObject.SetActive(temp);
      _objResources_Item.gameObject.SetActive(temp);
      _objResources_Chest.gameObject.SetActive(temp);
   }

   private void Exit()
   {
      
      ModalController.Instance.CloseModal();
   }

   private int  SetSortingLayerSpine()
   {
      try
      {
         Canvas canvas = GetComponent<Canvas>();
         return canvas.sortingOrder;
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
         foreach (var data in Common.BaseTutorialMissionContentData.Features.CurrentLang)
         {
            var featureReward = _DetailFeatureRewards.FirstOrDefault(i => int.Parse(i.id) == data.id);
            if (featureReward != null) featureReward.contentData = data.content;
         }
      }
      catch (Exception e)
      {
         Debug.LogException(e);
      }
   }

   #region Animate

   public void AnimateFade(bool fadeIn=true,Action afterFadeOut=null,Action afterFadeIn=null)
   {
      //creat sequence animation
      Sequence sequence = DOTween.Sequence();
      RectTransform rectTran = this.GetComponent<RectTransform>();
      CanvasGroup canvasGr = this.GetComponent<CanvasGroup>();
      if (fadeIn) //xuat hien tu duoi len
      {
         canvasGr.alpha = 0f;
         rectTran.anchoredPosition = new Vector2(0, -120);
         
         afterFadeIn?.Invoke();
         
         sequence.Append(rectTran.DOAnchorPosY(0 , 0.4f).SetEase(Ease.OutExpo));

         sequence.Join(canvasGr.DOFade(1f, 0.4f).SetEase(Ease.OutExpo));
         
       //  rectTran.DOScale()
            
         FXResource.Play();
      }
      else //bien mat tu giua len
      {
         canvasGr.alpha = 1f;
         sequence.Append(canvasGr.DOFade(0f, 0.3f).SetEase(Ease.InExpo));

         sequence.Join(rectTran.DOAnchorPosY(100, 0.3f).SetEase(Ease.InExpo)).OnComplete(() =>
         {
            FXResource.Stop();
            afterFadeOut?.Invoke();
             
         });;;
         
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
