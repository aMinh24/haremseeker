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
           
           var building = Common.gameConfig?.ServerBuildings?.FirstOrDefault(b => b != null && b.Id == buildingId);
           if (building == null)
           {
               Logger.Warning("MissionBuilding", $"Building '{buildingId}' not found in ServerBuildings.");
               var fallbackCg = this.GetComponent<CanvasGroup>();
               if (fallbackCg != null) fallbackCg.alpha = 1;
               if (_title != null) _title.text = Common.GetBuildingName(buildingId);
               return;
           }
           Debug.Log("Reward Tutorial building:"+building.Id);
           if (star != null) star.SetActive(true); //default have 1*

           // Spine
           var config = Common.GetBuildingConfig(buildingId);
           if (config != null && skeletonAnimation != null)
           {
               StartCoroutine(Common.loadSkeleton(
                   config.skeletonAssetUri,
                   (asset, data, skeletonDataAsset) =>
                   {
                       if (this == null || gameObject == null || !isActiveAndEnabled) return;
                       StartCoroutine(IE_LoadSkeleton(skeletonDataAsset, buildingId));
                   }));

               await Task.Delay(200);
               if (this == null || gameObject == null) return;
               if (skeletonAnimation != null)
               {
                   skeletonAnimation.gameObject.transform.localScale = new Vector3(0.34f, 0.34f, 0.34f);
               }
           }

           if (this == null || gameObject == null) return;
           var canvasGroup = this.GetComponent<CanvasGroup>();
           if (canvasGroup != null) canvasGroup.DOFade(1, 0.2f).SetEase(Ease.InExpo);
           var sortingGroup = skeletonAnimation != null ? skeletonAnimation.gameObject.GetComponent<SortingGroup>() : null;
           if (sortingGroup != null) sortingGroup.sortingOrder = layerSpine;

           BuildingProperty property = null;
           var rawProperties = building.Properties?.Trim();
           if (!string.IsNullOrEmpty(rawProperties) && rawProperties.StartsWith("{"))
           {
               try
               {
                   property = JsonConvert.DeserializeObject<BuildingProperty>(rawProperties);
               }
               catch (Exception ex)
               {
                   Logger.Warning("MissionBuilding", $"Invalid JSON Properties for building '{buildingId}': {ex.Message}");
               }
           }

           if (_title != null) _title.text = Common.GetBuildingName(buildingId);
           // Element
           if (property != null && property.element > 0 && property.element <= ElementParticleSystems.Count)
           {
               _selectedElement = ElementParticleSystems[property.element - 1];
               if (_selectedElement != null) _selectedElement.gameObject.SetActive(true);
           }
           if (_contentFitterRefresh != null) _contentFitterRefresh.RefreshContentFitters();



          
       }
       catch (Exception e)
       {
           UnityEngine.Debug.LogException(e);
       }
   }
   
   private IEnumerator IE_LoadSkeleton(SkeletonDataAsset asset, string buildingId)
   {
       yield return new WaitForSeconds(0.01f);
       if (this == null || skeletonAnimation == null) yield break;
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
