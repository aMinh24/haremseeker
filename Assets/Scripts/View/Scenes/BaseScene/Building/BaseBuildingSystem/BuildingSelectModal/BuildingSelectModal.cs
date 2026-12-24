using System;
using System.Collections;
using DG.Tweening;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.EventSystems;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine.UI;
using HaremSeeker.Contracts;

public class BuildingSelectModal : MonoBehaviour
{
	private BuildingSlotController _selectedSlot;
	public BuildingSlotController selectedSlot
	{
		get { return _selectedSlot; }
		set
		{
			_selectedSlot = value;
			print("In Main Modal " + value.slotId);
		}
	}

	public List<BuildingSelectGroupItem> buildingItemList = new List<BuildingSelectGroupItem>();

	[Header("UI")] 
	public ScrollRect scrollRect;
	public RectTransform groupListTransform;
	public ContentFitterRefresh cfRefresher;
	public GameObject Loader;
	public Button CloseButton;
	
	[Header("Data")]
	private List<BuildingGroup> _buildingGroupList;
	private List<string> _buildingOnMapIds;

	[Header("Prefab")]
	public GameObject BuildingSelectGroupPrefab;

	[Header("Action")]
	public Action OnModalClose;

	private void Awake()
	{
		SetLoaderState(false);

		gameObject.TryGetComponent<ClickOutsideDetector>(out var clickOutsideDetector);
		if (clickOutsideDetector != null)
		{
			clickOutsideDetector.OnClickOutside = CloseModal;
		}
	}

	private void Start()
	{
		ReloadData();
	}

	public async void ReloadData(bool refresh = false)
	{
		SetLoaderState(true);
		if (refresh)
		{
			await GameStorage.ReloadResourceByCategories(new List<ResourceCategories>()
			{
				ResourceCategories.Building,
				ResourceCategories.BuildingOnMap,
			});
		}

		// var buildingResourceDict = Common.gameConfig.GameStorage.Buildings;
		// var buildingResourceList = buildingResourceDict?.Values?.ToList();

		// var BuildingsOnMapf = Common.gameConfig.GameStorage.BuildingsOnMap;
		// var buildingMapResponse = await GetBuildingMapData();
		
		// Logger.Info("BuildingsOnMapf " , JsonConvert.SerializeObject(BuildingsOnMapf));
		// Logger.Info("buildingMapResponse " , JsonConvert.SerializeObject(buildingMapResponse));

		// _buildingOnMapIds = buildingMapResponse.Select(building => building.Id).ToList();

		if (Common.gameConfig.GameStorage.Buildings != null)
		{
			_buildingGroupList = CategorizeBuildings(Common.gameConfig.GameStorage.Buildings);

			print("Categorized Buildings " + JsonConvert.SerializeObject(_buildingGroupList));

			if (_buildingGroupList != null)
			{
				RenderBuildingGroup();
			}
		}
		SetLoaderState(false);
	}

	public List<BuildingGroup> CategorizeBuildings( Dictionary<string,RpcResource> buildingDict)
	{
		var buildingGroupList = new List<BuildingGroup>() { };

		// TODO IF Ranh : Optimize this nested loop block
		foreach (string buildingType in Enum.GetNames(typeof(BuildingType)))
		{
			var buildingTypeValue = buildingType.ToLower();
			var tempBuildingList = new List<RpcResource>();

			foreach (var buildingKeyValue in buildingDict)
			{
				// skip if building is on map
				if (Common.gameConfig.GameStorage.BuildingsOnMap != null)
				{
					if (Common.gameConfig.GameStorage.BuildingsOnMap.ContainsKey(buildingKeyValue.Key))
					{
						continue;
					}
				}

				if (buildingKeyValue.Value.ItemSets.ToList().IndexOf(buildingTypeValue) != -1)
				{
					tempBuildingList.Add(buildingKeyValue.Value);
				}
			}

			var buildingGroupInstance = new BuildingGroup(buildingTypeValue, tempBuildingList);
			buildingGroupList.Add(buildingGroupInstance);
		}
		return buildingGroupList;
	}

	public void RenderBuildingGroup()
	{
		foreach (var buildingGroup in _buildingGroupList)
		{
			Debug.Log("RenderBuildingGroup:"+buildingGroup.name);
			if (buildingGroup.name == "feature") return;
			GameObject buildingGroupObject = Instantiate(BuildingSelectGroupPrefab, groupListTransform);

			// buildingGroup.transform.SetParent(transform);
			buildingGroupObject.transform.localScale = new Vector3(1f, 1f, 1f);
			
			var buildingGroupController = buildingGroupObject.GetComponent<BuildingSelectGroup>();
			buildingGroupController.onToggle = OnGroupItemToggle;
			buildingGroupController.buildingSelectModal = this;
			buildingGroupController.buildingGroupData = buildingGroup;
		}
	}

	public void SetLoaderState(bool isActive = false)
	{
		Loader.TryGetComponent<Canvas>(out var canvas);
		if (!canvas.overrideSorting)
		{
			canvas.overrideSorting = true;
			canvas.sortingLayerName = "Modals";
			canvas.sortingOrder = 10;
		}
		
		Loader.SetActive(isActive);
	}
	
	public void OnGroupItemToggle()
	{
		// StartCoroutine(RefreshLayout());
		LayoutRebuilder.ForceRebuildLayoutImmediate(groupListTransform);

	}

	public void ToggleScroll(bool isActive)
	{
		scrollRect.enabled = isActive;
	}
	
	public void CloseModal()
	{
		if (OnModalClose != null)
		{
			OnModalClose.Invoke();
		}

		ModalController.Instance.CloseModal();
	}
}
