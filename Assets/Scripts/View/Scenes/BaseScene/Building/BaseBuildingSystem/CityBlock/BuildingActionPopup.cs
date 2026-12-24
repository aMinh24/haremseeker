using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using NaughtyAttributes;
using Newtonsoft.Json;
using HaremSeeker.Contracts;

public class BuildingActionPopup : MonoBehaviour
{
	[Button]
	private void TestAction()
	{
		// gameObject.SetActive(true);
		onSetBuildingVisible?.Invoke(selectedSlot.slotId, false);
	}

	[Serializable]
	public class FeatureButtonTemplate
	{
		public string iconName { get; set; }
		public string name { get; set; }

	}

	[SerializeField] private TextMeshProUGUI nameTMP;

	private Transform floor;
	[HideInInspector] public Transform floorArea;

	private Transform canvas;

	private BuildingConfig _buildingConfig;
	public BuildingConfig buildingConfig
	{
		get => _buildingConfig;
		set
		{
			_buildingConfig = value;
			nameTMP.text = value.buildingInfo.name;

		}
	}

	private Dictionary<string, List<FeatureButtonTemplate>> FeatureButtonDict = new Dictionary<string, List<FeatureButtonTemplate>>();
	public GameObject ButtonWrapperObject;
	public GameObject ButtonFeatureObject;
	public Transform buttonListTrans;
	public List<BuildingActionButton> featureButtonList;
	
	[Header("Info Button")]
	public Button buttonInfo;
	public GameObject buttonInfoWrapper;
	public Image buttonInfoIcon;
	public TextMeshProUGUI buttonInfoText;
	
	[Header("Assign Hero Button")]
	public Button buttonAssign;
	public GameObject buttonAssignWrapper;
	public Image buttonAssignIcon;
	public TextMeshProUGUI buttonAssignText;
	
	[Header("Remove Button")]
	public Button buttonRemove;
	public Image buttonRemoveIcon;
	public TextMeshProUGUI buttonRemoveText;
	
	[Header("NeedNotifyFeature")] 
	public List<GameFeature> GameFeaturesNeedNotify = new List<GameFeature>();

	public List<GameObject> buttonList;

	[HideInInspector]
	private BuildingSlotController _selectedSlot;

	public BuildingSlotController selectedSlot
	{
		get { return _selectedSlot; }

		set
		{
			_selectedSlot = value;
			if (value != null)
			{
				SetModalInfo(value.buildingData);
			}
		}
	}

	private readonly List<string> FeatureBuildings = new List<string>()
	{
		"BD-07", "BD-08", "BD-09", "BD-10", "BD-11", "BD-15", "BD-18"
	};

	[Header("Building Modal Prefabs")]
	public GameObject ArtworkConstructionModal;

	public GameObject ProductionBuildingModal;

	public GameObject IronManufactureModal;
	public GameObject OvergearedBlacksmithModal;
	public GameObject RefinedWorkshopModal;

	public GameObject FallenSacramentoModal;
	public GameObject HatchingEggModal;
	public GameObject WarfareBarrackModal;

	public GameObject BettingHouseModal;

	public GameObject CivicCentreModal;
	
	public Action onInfoButtonClick = null;
	public Action<int> onFeatureButtonClick = null;

	public delegate void BuildingVisibleDelegate(string slotId, bool isVisible);

	public BuildingVisibleDelegate onSetBuildingVisible;

	private readonly List<string> OpenAsScene = new List<string>()
	{
		"BD-18"
	};
	
	[Header("Modal")]
	public Action OnModalClose = null;
	public Action OnBeforeModalSpawned = null;

	public ClickOutsideDetector clickOutsideDetector;

	private void Awake()
	{
		// Overgeared Blacksmith
		FeatureButtonDict.Add("BD-07", new List<FeatureButtonTemplate>()
		{
			new FeatureButtonTemplate(){iconName = "icon-blacksmith-2", name = LanguageKeys.OvergeardBlacksmithBlueprintTab.Text()},
			new FeatureButtonTemplate(){iconName = "icon-blacksmith-1", name = LanguageKeys.OvergeardBlacksmithHammerTab.Text()},
		});
		// Sacrificial Altar
		FeatureButtonDict.Add("BD-08", new List<FeatureButtonTemplate>()
		{
			new FeatureButtonTemplate(){iconName = "icon-egg-2", name = LanguageKeys.SacrAltaEggEggHatchingTab.Text()},
			new FeatureButtonTemplate(){iconName = "icon-egg-1", name = LanguageKeys.SacrAltaEggEggProductionTab.Text()},
		});
		// Refined Workshop
		FeatureButtonDict.Add("BD-09", new List<FeatureButtonTemplate>()
		{
			new FeatureButtonTemplate(){iconName = "BD-11-a", name = "aaa"},
		});
		// Iron Manufacturer
		FeatureButtonDict.Add("BD-10", new List<FeatureButtonTemplate>()
		{
			new FeatureButtonTemplate(){iconName = "icon-iron-1", name = LanguageKeys.HomeProductIronMenu.Text()},
		});
		// Artwork Construction
		FeatureButtonDict.Add("BD-11", new List<FeatureButtonTemplate>()
		{
			new FeatureButtonTemplate(){iconName = "icon-building-1", name = LanguageKeys.BaseProduceTitle.Text()},
			new FeatureButtonTemplate(){iconName = "icon-building-2", name = LanguageKeys.ArtworkFrameProductionTab.Text()},
			new FeatureButtonTemplate(){iconName = "icon-building-3", name = "Building\n Merge"},
		});
		// Fallen Sacramento
		FeatureButtonDict.Add("BD-15", new List<FeatureButtonTemplate>()
		{
			new FeatureButtonTemplate(){iconName = "icon-fallen-1", name = LanguageKeys.FallenSacramentoRuneManifestationTab.Text()},
			new FeatureButtonTemplate(){iconName = "icon-fallen-2", name = LanguageKeys.FallenSacramentoTalismanProductionTab.Text()},
		});
		// Luckyloot Chamber
		FeatureButtonDict.Add("BD-18", new List<FeatureButtonTemplate>(){
			new FeatureButtonTemplate(){iconName = "icon-bet", name = "Predict"},
		});

		buttonInfo.gameObject.name = "info";
		buttonRemove.gameObject.name = "remove";

		if (clickOutsideDetector != null)
		{
			clickOutsideDetector.OnClickOutside = CloseModal;
		}
	}

	private void Start()
	{
		buttonRemove.onClick.AddListener(async () =>
		{
			await KeepInChestBox();
		});
		
		// Tutorial
		CheckGameFeatureNotifyStatus();
	}

	public void SetModalInfo(RpcResource buildingData)
	{
		nameTMP.text = Common.GetBuildingName(buildingData.ResourceId);

		var isFeatureBuilding = IsFeatureBuilding(buildingData.ResourceId);

		if (isFeatureBuilding)
		{
			buttonListTrans.gameObject.SetActive(true);

			var featureButtons = Common.GetValueOrDefault(FeatureButtonDict, buildingData.ResourceId);
			if (featureButtons == null) return;

			for (int index = 0; index < featureButtons.Count; index++)
			{
				var fButton = featureButtons[index];

				var buttonWrapper = Instantiate(ButtonWrapperObject, buttonListTrans);
				buttonWrapper.SetActive(true);

				var button = Instantiate(ButtonFeatureObject, buttonWrapper.transform).GetComponent<BuildingActionButton>();
				button.transform.localPosition = new Vector3(0, 0, 0);
				button.gameObject.name = fButton.name;

				button.gameObject.SetActive(true);
				button.RenderButton(fButton.name, fButton.iconName);

				var tabIndex = index;

				button.GetComponent<Button>().onClick.AddListener(() =>
				{
					SetButtonAction(buildingData, tabIndex);
				});

				featureButtonList.Add(button);
				buttonList.Add(button.gameObject);
				
				//Tutorial
				button.TryGetComponent(out GameFeature gameFeature);
				if (gameFeature != null)
				{
					GameFeaturesNeedNotify.Add(gameFeature);
				}
			}
		}
		else
		{
			buttonListTrans.gameObject.SetActive(false);
			
			buttonList.Add(buttonInfo.gameObject);
			buttonList.Add(buttonAssign.gameObject);
		}

		buttonList.Add(buttonRemove.gameObject);

		buttonInfoWrapper.SetActive(!isFeatureBuilding);
		buttonInfo.gameObject.SetActive(!isFeatureBuilding);
		
		buttonAssignWrapper.SetActive(!isFeatureBuilding);
		buttonAssign.gameObject.SetActive(!isFeatureBuilding);

		LayoutRebuilder.ForceRebuildLayoutImmediate(buttonListTrans.GetComponent<RectTransform>());

		StartCoroutine(IE_Animate());
	}

	private IEnumerator IE_Animate()
	{
		// Building name
		nameTMP.DOColor(new Color(nameTMP.color.r, nameTMP.color.g, nameTMP.color.b, 0f), .2f).From();

		// Button list
		// var basePos = -25;
		var basePos = -50;
		var interval = 10;
		for (var i = 0; i < buttonList.Count; i++)
		{
			var button = buttonList[i];
			var deltaPos = basePos * (i + 1) + (interval * i);

			button.GetComponent<RectTransform>().DOLocalMoveY(deltaPos, .2f).From();

			var colorTransitionDuration = 0.2f;

			switch (button.name)
			{
				case "feature":
					var fbutton = button.GetComponent<BuildingActionButton>();
					var fButtonImage = fbutton.GetComponent<Image>();

					fButtonImage.DOColor(new Color(fButtonImage.color.r, fButtonImage.color.g, fButtonImage.color.b, 0f), colorTransitionDuration).From();
					fbutton.label.DOColor(new Color(fbutton.label.color.r, fbutton.label.color.g, fbutton.label.color.b, 0f), colorTransitionDuration).From();
					fbutton.icon.DOColor(new Color(fbutton.icon.color.r, fbutton.icon.color.g, fbutton.icon.color.b, 0f), colorTransitionDuration).From();

					break;
				case "info":
					var buttonInfoImage = button.GetComponent<Image>();
					buttonInfoImage.DOColor(new Color(buttonInfoImage.color.r, buttonInfoImage.color.g, buttonInfoImage.color.b, 0f), colorTransitionDuration).From();
					buttonInfoText.DOColor(new Color(buttonInfoText.color.r, buttonInfoText.color.g, buttonInfoText.color.b, 0f), colorTransitionDuration).From();
					buttonInfoIcon.DOColor(new Color(buttonInfoIcon.color.r, buttonInfoIcon.color.g, buttonInfoIcon.color.b, 0f), colorTransitionDuration).From();

					break;
				case "remove":
					var buttonRemoveImage = button.GetComponent<Image>();
					buttonRemoveImage.DOColor(new Color(buttonRemoveImage.color.r, buttonRemoveImage.color.g, buttonRemoveImage.color.b, 0f), colorTransitionDuration).From();
					buttonRemoveText.DOColor(new Color(buttonRemoveText.color.r, buttonRemoveText.color.g, buttonRemoveText.color.b, 0f), colorTransitionDuration).From();
					buttonRemoveIcon.DOColor(new Color(buttonRemoveIcon.color.r, buttonRemoveIcon.color.g, buttonRemoveIcon.color.b, 0f), colorTransitionDuration).From();

					break;
			}
		}

		yield return new WaitForEndOfFrame();
	}

	public void SetButtonAction(RpcResource buildingData, int tabIndex)
	{
		if (OpenAsScene.Contains(buildingData.ResourceId))
		{
			switch (buildingData.ResourceId)
			{
				case "BD-18":
					NetworkGuard.Default.RecordBlocked("BuildingActionPopup.OpenBettingHouseModal", "BettingHouse disabled offline");
					break;

				default: break;
			}

			return;
		}

		GameObject modalPrefab = null;
		Action<GameObject> onBeforeModalSpawned = null;
		TabViewModal modalTabController;
		
		switch (buildingData.ResourceId)
		{
			case "BD-07":
				modalPrefab = OvergearedBlacksmithModal;
				onBeforeModalSpawned = modal =>
				{
					modal.TryGetComponent<OvergearedBlacksmithController>(out var overgearedBlacksmithController);
					overgearedBlacksmithController.productionBuildingController.BuildingInstanceId = buildingData.Id;

					modal.TryGetComponent(out modalTabController);
					SelectTab(tabIndex, modalTabController.headerController);
					
					modalTabController.OnModalClose = OnModalClose;
					
					OnBeforeModalSpawned?.Invoke();
					
				};
				break;
			case "BD-08":
				// Common.LoadScene(
				// 	GameScenes.HatchingEggUI,
				// 	onAfterLoad: () =>
				// 	{
				// 		var controllerGO = GameObject.Find("Canvas");
				// 		if (controllerGO != null)
				// 		{
				// 			var controller = controllerGO.GetComponent<HachingEggController>();
				// 			controller.BuildingInstanceId = buildingData.Id;
				// 			TabControllerFlexible modalTabController = controller.tabController;
				// 			CheckingSelectTab(tabIndex,modalTabController);
				// 		}
				// 	}
				// );
				modalPrefab = HatchingEggModal;
				onBeforeModalSpawned = modal =>
				{
					modal.TryGetComponent<TabViewModal>(out var tabController);

					tabController.OnModalClose = OnModalClose;

					if (tabIndex > -1)
					{
						modal.TryGetComponent<TabViewModal>(out var tabViewModal);

						if (tabIndex <= tabViewModal.headerController.tabs.Count)
						{
							tabController.SelectTabByIndex(tabIndex);
						}
					}

					modal.TryGetComponent<HachingEggController>(out var modalController);
					modalController.BuildingInstanceId = buildingData.Id;
					
					modalController.OnRewardModalSpawned = ()=>{
						// ModalController.Instance.CloseModal(modal);
						ModalController.Instance.HidePool();
					};
					modalController.OnRewardModalCompleted = ()=>{
						ModalController.Instance.ShowPool();

						// OpenBuildingModal(
						// 	modalPrefab,
						// 	onBeforeModalSpawned,
						// 	showAnimation: false
						// );
					};
					
					OnBeforeModalSpawned?.Invoke();
					
				};
				break;
			case "BD-09":
				modalPrefab = RefinedWorkshopModal;
				onBeforeModalSpawned = modal =>
				{
					var modalController = modal.GetComponent<RefinedWorkshopController>();
					modalController.BuildingInstanceId = buildingData.Id;

					modalController.OnModalClose = () =>
					{
						// BaseBuildingController.Reload();
						OnModalClose?.Invoke();
					};
					
					OnBeforeModalSpawned?.Invoke();
					
				};
				break;
			case "BD-10":
				modalPrefab = IronManufactureModal;
				onBeforeModalSpawned = modal =>
				{
					modal.TryGetComponent<IronManufactureController>(out var ironManufactureController);
					ironManufactureController.productionBuildingController.BuildingInstanceId = buildingData.Id;

					modal.TryGetComponent(out modalTabController);
					SelectTab(tabIndex, modalTabController.headerController);
					
					modalTabController.OnModalClose = OnModalClose;
					
					OnBeforeModalSpawned?.Invoke();
					
				};
				break;
			case "BD-11":
				modalPrefab = ArtworkConstructionModal;
				onBeforeModalSpawned = modal =>
				{
					modal.TryGetComponent<TabViewModal>(out var tabController);

					tabController.OnModalClose = OnModalClose;

					if (tabIndex > -1)
					{
						modal.TryGetComponent<TabViewModal>(out var tabViewModal);

						if (tabIndex <= tabViewModal.headerController.tabs.Count)
						{
							tabController.SelectTabByIndex(tabIndex);
						}
					}

					modal.TryGetComponent<ArtworkConstructionController>(out var modalController);
					modalController.BuildingInstanceId = buildingData.Id;
					
					OnBeforeModalSpawned?.Invoke();
					
				};
				break;
			case "BD-12":
				modalPrefab = WarfareBarrackModal;
				break;
			case "BD-15":
				modalPrefab = FallenSacramentoModal;
				onBeforeModalSpawned = modal =>
				{
					modal.TryGetComponent<FallenSacramentoModal>(out var fallenSacramentoModal);
					fallenSacramentoModal.productionBuildingController.BuildingInstanceId = buildingData.Id;
					fallenSacramentoModal.runeManifestation.BuildingData = buildingData;
					
					modal.TryGetComponent(out modalTabController);
					SelectTab(tabIndex, modalTabController.headerController);
					
					modalTabController.OnModalClose = OnModalClose;
					
					OnBeforeModalSpawned?.Invoke();
					
				};
				break;
			default:
				break;
		}

		OpenBuildingModal(
			modalPrefab,
			onBeforeModalSpawned
		);

	}
	
	private void CheckingSelectTab(int tabIndex, TabControllerFlexible modalTabController)
	{
		if (tabIndex > -1)
		{
			if (tabIndex > 0 && tabIndex <= modalTabController.tabs.Count)
			{
				modalTabController.SelectTabByIndex(tabIndex);
			}
		}
	}

	private void SelectTab(int tabIndex, HeaderController modalTabController)
	{
		if (tabIndex > -1)
		{
			if (tabIndex > 0 && tabIndex <= modalTabController.tabs.Count)
			{
				modalTabController.SelectTabByIndex(tabIndex);
			}
		}
	}

	public Task KeepInChestBox()
	{
		// Check if producing is in progress
		if (selectedSlot?.buildingData?.ItemSets != null && selectedSlot.buildingData.ItemSets.Contains("produce"))
		{
			var isProducing = Common.ProductionTaskValid(selectedSlot.buildingData);
			if (isProducing)
			{
				OnBeforeModalSpawned?.Invoke();

				ModalController.Instance.ShowAlert(
					LanguageKeys.RoguelikeDialogLeaveWarningTitle.Text(),
					LanguageKeys.RemoveProductionBuildingAlert2.Text()
				);

				return Task.CompletedTask;
			}
		}
		
		// Check if producing building has unclaimed item
		if (selectedSlot?.buildingData?.ItemSets != null && selectedSlot.buildingData.ItemSets.Contains("produce"))
		{
			if (selectedSlot.buildingData.PendingResources.Any())
			{
				ModalController.Instance.ShowAlertButCloseBeforeExecuteOK(
					LanguageKeys.RoguelikeDialogLeaveWarningTitle.Text(),
					LanguageKeys.RemoveProductionBuildingAlert1.Text(),
					onOk: () =>
					{
						Action<GameObject> onBeforeModalSpawned = null;
						Action<GameObject> onAfterModalSpawned = null;
						GameObject modalPrefab = null;
						
						switch (selectedSlot.buildingData.ResourceId)
						{
							case "BD-08":
								modalPrefab = HatchingEggModal;
								onBeforeModalSpawned = (modal) =>
								{
									modal.TryGetComponent<TabViewModal>(out var tabController);

									tabController.OnModalClose = OnModalClose;

									modal.TryGetComponent<HachingEggController>(out var modalController);
									modalController.BuildingInstanceId = selectedSlot.buildingData.Id;

									modalController.OnRewardModalSpawned = () =>
									{
										// ModalController.Instance.CloseModal(modal);
										ModalController.Instance.HidePool();
									};
									modalController.OnRewardModalCompleted = () =>
									{
										// OpenBuildingModal(
										// 	modalPrefab,
										// 	onBeforeModalSpawned,
										// 	showAnimation: false
										// );
										
										ModalController.Instance.ShowPool();
									};
									
									OnBeforeModalSpawned?.Invoke();
								};
								
								OpenBuildingModal(
									modalPrefab,
									onBeforeModalSpawned
								);
								break;
						}
					}
				);
				
				return Task.CompletedTask;
			}
		}
		

		//remove building without confirmation
		ModalController.Instance.CloseModal();
		RemoveBuilding(selectedSlot, selectedSlot.buildingData);
		return Task.CompletedTask;

		// ModalController.Instance.ShowConfirm(
		// 	LanguageKeys.HomeRemoveHouseMenuRemoveBuildingTitle.Text(),
		// 	LanguageKeys.HomeRemoveHouseMenuRemoveBuildingMsg.Text().Replace("[BUILDING NAME]", selectedSlot.buildingData.Name),
		// 	onOk: async () =>
		// 	{
		// 		ModalController.Instance.CloseModal();
		// 		await RemoveBuilding(selectedSlot, selectedSlot.buildingData);
		// 	}, shouldAnimate: false
		// );		return Task.CompletedTask;

	}

	public void OpenInfoModal()
	{
		if (onInfoButtonClick != null)
		{
			onInfoButtonClick();
		}
	}
	
	public void OpenAssignUnitModal()
	{
		ModalController.Instance.OpenModal(
			CivicCentreModal,
			showPopupAnimation: false,
			onModalSpawned: modal =>
			{
				var controller = modal.GetComponent<CivicCentreController>();
				controller.SelectTab(1, selectedSlot.buildingData.Id);
				controller.OnModalClose = OnModalClose;
				
				OnBeforeModalSpawned?.Invoke();
			});
	}

	public void OpenFeatureModal()
	{
		// if (onFeatureButtonClick != null)
		// {
		// 	onFeatureButtonClick();
		// }
	}

	private void OpenBuildingModal(
		GameObject modalPrefab,
		Action<GameObject> onBeforeModalSpawned,
		int customX = 0,
		int customY = 0,
		bool showAnimation = true
	)
	{
		ModalController.Instance?.OpenModal(
			modalPrefab,
			backdropType: ModalBackdropType.Blur,
			customX: customX,
			customY: customY,
			onBeforeModalSpawn: onBeforeModalSpawned,
			// onModalSpawned: onBeforeModalSpawned,
			isOverlap: false,
			isActionPopup: false,
			showPopupAnimation: showAnimation,
			canDismissByClickingBackdrop: true
		);

	}
	
	public async Task RemoveBuilding(BuildingSlotController selectedSlot, RpcResource buildingData)
	{
		if (selectedSlot is null) return;
		
		try
		{
			onSetBuildingVisible?.Invoke(selectedSlot.slotId, false);

			// Check for pending resource
			var claimRs = await BuildingController.Instance.ClaimResource(buildingData);

			if (!claimRs)
			{
				onSetBuildingVisible?.Invoke(selectedSlot.slotId, true);
				return;
			}

			var rs = await ServerController.Instance.RpcClient.DeleteResourceToMap(Common.gameConfig.Session, buildingData.Id, selectedSlot.slotId);


			if (rs)
			{
				// remove target building slot data
				selectedSlot.buildingData = null;
				
				await GameStorage.ReloadResourceByCategories(new List<ResourceCategories>()
				{
					ResourceCategories.Building,
					ResourceCategories.BuildingOnMap,
					ResourceCategories.Resource
				});
			}
			else
			{
				ModalController.Instance.ShowAlert(
					"Error",
					"Please try again"
				);

				onSetBuildingVisible?.Invoke(selectedSlot.slotId, true);
			}
		}
		catch (Exception e)
		{
			Logger.Info("Exception", "Remove building from slot ERROR " + e);

			onSetBuildingVisible?.Invoke(selectedSlot.slotId, true);

			ModalController.Instance.ShowAlert(
				"Error",
				"Please try again"
			);
		}
	}

	private bool IsFeatureBuilding(string resourceId)
	{
		return FeatureBuildings.Contains(resourceId);
	}
	
	private void CheckGameFeatureNotifyStatus()
	{
		// Logger.Info("current mission ", JsonConvert.SerializeObject(Common.gameConfig.Tutorial.Data.Progress));

		var progress = Common.gameConfig.Tutorial.Data.Progress.FirstOrDefault(progress =>
			progress.Id == Common.gameConfig.Tutorial.Data.CurrentMissionId);

		if (progress == null) return;
        
		var mission = Common.BaseTutorialMissionContentData.Mission
			.FirstOrDefault(m => m.Id == Common.gameConfig.Tutorial.Data.CurrentMissionId);
        
		var currentTaskIndex = progress.GetUnFinishedTaskIndex();
		var task = mission?.CurrentLang.Tasks.ElementAtOrDefault(currentTaskIndex);

		// Reset if current task null
		if (
			task == null
		)
		{
			ValidateGameFeatureNotify(new List<string>(){""});
			return;
		}
        
		ValidateGameFeatureNotify(task.GameFeaturesNeedNotify);
	}
	
	public void ValidateGameFeatureNotify(List<string> needNotifyGameObjects)
	{
		GameFeaturesNeedNotify.ForEach(gameFeature =>
		{
			// print("needNotifyGameObjects " + JsonConvert.SerializeObject(needNotifyGameObjects));
			// print("gameFeature.gameObject.name " + gameFeature.gameObject.name);
               
			gameFeature.SetNotifier(needNotifyGameObjects.Contains(gameFeature.gameObject.name));
		});
	}

	public void CloseModal()
	{
		ModalController.Instance.CloseModal();
		if (OnModalClose != null)
		{
			OnModalClose.Invoke();
		}
	}

}
