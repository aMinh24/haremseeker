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
		var tabIndex = button.transform.GetSiblingIndex();

		if (tabIndex == selectedTabIndex) return;

		if (tabIndex == 0)
		{
			if (!cardDesk.IsValidCardEql())
			{
				ModalController.Instance.ShowAlert(LanguageKeys.CardDeskDialogErrorEqlLimitTitle.Text(), LanguageKeys.CardDeskDialogErrorEqlLimitMsg.Text(), shouldAnimate: false);
				return;	
			}
		}

		Logger.Info($"Tab selected {tabIndex}");

        selectedTabIndex = tabIndex;
        
		SoundManager.Instance.PlaySfx(SfxClips.Click);

		selectedTab = button;
		ResetTabs();
		// ChangeAlpha(button, tabActive);
		button.SetSelectStatus(true);


		_btnReceive.SetActive(tabIndex == 1);
		
		for (int i = 0; i < objectsToSwap.Count; i++)
		{
			if (selectedTabIndex == i)
			{
				objectsToSwap[i].SetActive(true);
			}
			else
			{
				objectsToSwap[i].SetActive(false);
				cardDeskCanvas.HiddenInfoCard();
			}
		}

		OnTabChanged?.Invoke(selectedTabIndex);
	}

	public void changeTab(int index)
	{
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
		foreach (TabButton button in tabButtons)
		{
			if (selectedTab != null && button == selectedTab) continue;
			// ChangeAlpha(button, tabIdle);
			button.SetSelectStatus(false);
		}
	}
}
