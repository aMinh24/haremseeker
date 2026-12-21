using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public enum CardDeckTabType {
	Units,
	Runes
}

public class TabGroups : MonoBehaviour
{
	public CardDesk cardDesk;
	public HeroDesk heroDesk;
	public CardDeskCanvas cardDeskCanvas;
	public List<TabButton> tabButtons;
	public Action<int> OnTabChanged = null;
	public GameObject _btnReceive;
	public TabButton selectedTab;

	public List<GameObject> objectsToSwap;

	[HideInInspector] 
	public int selectedTabIndex = -1;


	// public void Start()
	// {
	// 	foreach (Transform child in gameObject.transform)
	// 	{
	// 		Subscribe(child.GetComponent<TabButton>());
	// 	}
	// }
	//
	// public void Subscribe(TabButton button)
	// {
	// 	if (tabButtons == null)
	// 	{
	// 		tabButtons = new List<TabButton>();
	// 	}
	// 	tabButtons.Add(button);
	// }
	
	public void OnTabSelected(TabButton button)
	{
		if (button == null) return;
		var tabIndex = button.transform.GetSiblingIndex();

		if (tabIndex == selectedTabIndex) return;

		if (tabIndex == 0 && cardDesk != null)
		{
			if (!cardDesk.IsValidCardEql())
			{
				ModalController.Instance?.ShowAlert(LanguageKeys.CardDeskDialogErrorEqlLimitTitle.Text(), LanguageKeys.CardDeskDialogErrorEqlLimitMsg.Text(), shouldAnimate: false);
				return;	
			}
		}

		Logger.Info($"Tab selected {tabIndex}");

        selectedTabIndex = tabIndex;
        
		SoundManager.Instance?.PlaySfx(SfxClips.Click);

		selectedTab = button;
		ResetTabs();
		// ChangeAlpha(button, tabActive);
		button.SetSelectStatus(true);


		if (_btnReceive != null) _btnReceive.SetActive(tabIndex == 1);
		
		if (objectsToSwap != null)
		{
			for (int i = 0; i < objectsToSwap.Count; i++)
			{
				if (objectsToSwap[i] == null) continue;
				if (selectedTabIndex == i)
				{
					objectsToSwap[i].SetActive(true);
				}
				else
				{
					objectsToSwap[i].SetActive(false);
					if (cardDeskCanvas != null) cardDeskCanvas.HiddenInfoCard();
				}
			}
		}

		OnTabChanged?.Invoke(selectedTabIndex);
	}

	public void changeTab(int index)
	{
		if (tabButtons == null || index < 0 || index >= tabButtons.Count) return;
		OnTabSelected(tabButtons[index]);
	}

	public void ChangeAlpha(TabButton button, float alpha)
	{
		Image btnImg = button.transform.GetComponent<Image>();
		var color = btnImg.color;
		color.a = alpha;
		btnImg.color = color;
	}

	public void ResetTabs()
	{
		if (tabButtons == null) return;
		foreach (TabButton button in tabButtons)
		{
			if (button == null || (selectedTab != null && button == selectedTab)) continue;
			// ChangeAlpha(button, tabIdle);
			button.SetSelectStatus(false);
		}
	}
}
