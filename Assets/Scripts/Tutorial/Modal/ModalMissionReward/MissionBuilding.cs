using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DG.Tweening;
using Newtonsoft.Json;
using Spine.Unity;
using TMPro;
using Unity.VisualScripting.Dependencies.NCalc;
using UnityEngine;
using UnityEngine.Rendering;

public class MissionBuilding : MonoBehaviour
{
   [Header("UI element")] 
   public SkeletonGraphic skeletonAnimation;
   [SerializeField] List<ParticleSystem> ElementParticleSystems = new List<ParticleSystem>() { };
   [SerializeField] private TMP_Text _title;
   private ParticleSystem _selectedElement; 
   [SerializeField] private ContentFitterRefresh _contentFitterRefresh;
   public GameObject star;
   //  private SkeletonDataAsset _spine;

   private void Start()
   {
    // SetDataBuilding("BD-15");
   }

   public async void SetDataBuilding(string buildingId, int layerSpine=1)
   {
   
       try
       {
           skeletonAnimation.gameObject.transform.localScale = new Vector3(0f, 0f, 0f);
           this.GetComponent<CanvasGroup>().alpha = 0;
           
           var building = Common.gameConfig.ServerBuildings.ToList().Find((building) => building.Id == buildingId);
           Debug.Log("Reward Tutorial building:"+building.Id);
           star.SetActive(true); //default have 1*

           // Spine
           var config = Common.GetBuildingConfig(buildingId);
           if (config != null)
           {
               StartCoroutine(Common.loadSkeleton(
                   config.skeletonAssetUri,
                   (asset, data, skeletonDataAsset) =>
                   {
                       StartCoroutine(IE_LoadSkeleton(skeletonDataAsset, buildingId));
                   }));

               await Task.Delay(200);
               skeletonAnimation.gameObject.transform.localScale = new Vector3(0.34f, 0.34f, 0.34f);
           }

           this.GetComponent<CanvasGroup>().DOFade(1, 0.2f).SetEase(Ease.InExpo);
           skeletonAnimation.gameObject.GetComponent<SortingGroup>().sortingOrder = layerSpine;
           var property = JsonConvert.DeserializeObject<BuildingProperty>(building.Properties);
          // Debug.Log("khoa Render building reward property2:" + property.element);
           _title.text = Common.GetBuildingName(buildingId);
           // Element
           if (property.element != 0)
           {
               _selectedElement = ElementParticleSystems.ElementAt(property.element - 1);
               _selectedElement.gameObject.SetActive(true);
           }
           _contentFitterRefresh.RefreshContentFitters();



          
       }
       catch (Exception e)
       {
           UnityEngine.Debug.LogException(e);
       }
   }
   
   private IEnumerator IE_LoadSkeleton(SkeletonDataAsset asset, string buildingId)
   {
       yield return new WaitForSeconds(0.01f);
      /*var sa = new SpineAnimator(skeletonAnimation);
      sa.skeletonAnimation.skeletonDataAsset = asset;
      sa.skeletonAnimation.AnimationState.TimeScale = 1f;
      sa.skeletonAnimation.AnimationState.SetAnimation(0, "animation", true);
      sa.skeletonAnimation.Initialize(true);*/
      skeletonAnimation.skeletonDataAsset = asset;
      skeletonAnimation.Initialize(true);
      skeletonAnimation.AnimationState.TimeScale = 1f;
      skeletonAnimation.AnimationState.SetAnimation(0, "animation", true);
      //adjust style
      switch (buildingId)
      {
         case "BD-02":
            var trans = skeletonAnimation.GetComponent<Transform>();
            trans.localPosition = new Vector3(trans.localPosition.x,-287f,trans.localPosition.z);
            break;
      }

      yield return new WaitForEndOfFrame();
   }
}
