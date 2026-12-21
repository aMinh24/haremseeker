using System.Collections.Generic;
using UnityEngine;

public class TabLists : MonoBehaviour
{
    public List<TabListsItem> tabLists;

	public TabListsItem selectedTab;

	[HideInInspector] public int selectedTabIndex = 0;

	[HideInInspector] public Marketplace marketplace;


	public void OnTabSelected(TabListsItem button)
	{
		if (selectedTab != null && button == selectedTab)
        {
			SrcollViewRenderer();
			return;
		}

		SoundManager.Instance.PlaySfx(SfxClips.Click);
		selectedTab = button;
		int index = button.transform.GetSiblingIndex();
		selectedTabIndex = index;
		
		foreach (TabListsItem child in tabLists)
		{
			if (child != button)
			{
				child.isSelect = false;
			}
		}

		//Debug.Log(selectedTabIndex);
		tabLists[selectedTabIndex].isSelect = true;

		SrcollViewRenderer();
	}

	private void SrcollViewRenderer()
    {
		switch (selectedTabIndex)
		{
			case 0:
				Destroy(marketplace.scrollView);
				marketplace.RenderUnits();
				break;
			case 1:
				Destroy(marketplace.scrollView);
				marketplace.RenderRunes();
				break;
			case 2:
				//Disable
				Destroy(marketplace.scrollView);
				marketplace.RenderBuildings();
				break;
			case 3:
				//Disable
				Destroy(marketplace.scrollView);
				marketplace.RenderSkins();
				break;
			case 4:
				//Disable
				Destroy(marketplace.scrollView);
				marketplace.RenderStore();
				break;
			default:
				break;
		}
	}

}
