using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using HaremSeeker.Contracts;

public class BuildingMergeCategory : MonoBehaviour
{
    [HideInInspector]
    public string id;
    public TextMeshProUGUI label;

    public Transform parentTrans;
    public GameObject BuildingMergeGroup;
    
    public List<BuildingMergeGroup> BuildingMergeGroupList;

    public Func<string,Task> Reload = null;
    
    public void InitCategory(string name)
    {
        id = name;
        
        string capitalizedName = Common.capitalizeFirstWord(name ?? "");
        string baseTitle;

        switch (capitalizedName)
        {
            case "Mining":
                baseTitle = LanguageKeys.BaseMiningTitle.Text();
                break;
            case "Produce":
                baseTitle = LanguageKeys.BaseProduceTitle.Text();
                break;
            case "Feature":
                baseTitle = LanguageKeys.BaseFeatureTitle.Text();
                break;
            default:
                baseTitle = "???";
                break;
        }

        label.text = $"{baseTitle}";
    }

    public void CreateOrUpdateGroup(RpcResource buildingData)
    {
        var existedGroup = BuildingMergeGroupList.Find(item => item.id == buildingData.ResourceId);

        if (existedGroup == null)
        {
            var buildingMergeGroup = Instantiate(BuildingMergeGroup, parentTrans).GetComponent<BuildingMergeGroup>();
            buildingMergeGroup.gameObject.SetActive(true);

            buildingMergeGroup.Reload = Reload;
            
            buildingMergeGroup.InitGroup(buildingData);
            buildingMergeGroup.CreateOrUpdateItem(buildingData);
            
            BuildingMergeGroupList.Add(buildingMergeGroup);
        }
        else
        {
            existedGroup.CreateOrUpdateItem(buildingData); 
        }
        
    }
}
