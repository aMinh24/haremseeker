using System;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class HeroDeskSkill : MonoBehaviour
{
	public Image imgRune;
	[FormerlySerializedAs("_unitSkill")] 
	public UnitSkill Skill;
	
	[Header("Background")] 
	public Image bgImg;
	public Image skillTypeImg;

	[Header("Frames")] 
	public Sprite StarDialFrame;
	public Sprite MoonDialFrame;
	public Sprite SunDialFrame;
	
	public Sprite ActiveSkillFrame;
	public Sprite PassiveSkillFrame;
	
	public void RenderSkill(UnitSkill skill, int index) {
		Skill = skill;
		// bgImg.sprite = skill.active ? bgActive : bgPassive;
		
		// frame
		Common.setObjOpacity(bgImg.gameObject,0);

		if (skill.active)
		{
			switch (index)
			{
				case 0:
					bgImg.sprite = StarDialFrame;
					break;
				case 1:
					bgImg.sprite = MoonDialFrame;
					break;
				case 2:
					bgImg.sprite = SunDialFrame;
					break;
			}
			Common.setObjOpacity(bgImg.gameObject,1);
		}
		else
		{
			Common.setObjOpacity(bgImg.gameObject, 0);
		}
		
		// skill type
		Common.setObjOpacity(skillTypeImg.gameObject,0);
		skillTypeImg.sprite = skill.active ? ActiveSkillFrame : PassiveSkillFrame;
		Common.setObjOpacity(skillTypeImg.gameObject,1);

		// skill avatar
		Common.setObjOpacity(imgRune.gameObject,0);

		StartCoroutine(Common.RenderUnitSkill(Skill, imgRune, cb:OnImageDoneRendering));
	}

	private void OnImageDoneRendering(Sprite sprite)
	{
		Common.setObjOpacity(imgRune.gameObject,1);
	}
}
