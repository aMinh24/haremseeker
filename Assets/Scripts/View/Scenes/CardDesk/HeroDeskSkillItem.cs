using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class HeroDeskSkillItem : MonoBehaviour,
	IPointerDownHandler,
	IPointerUpHandler
	// IPointerExitHandler,
	// IPointerEnterHandler
{
	[SerializeField] private GameObject tooltipPrefab;

	[HideInInspector] 
	public GameObject tooltipObj;

	private RectTransform rt;
	public UnitSkill Skill;
	
	[Header("Background")] 
	public Image bgImg;
	public Image skillImg;
	public Image skillTypeImg;

	[Header("Frames")] 
	public Sprite StarDialFrame;
	public Sprite MoonDialFrame;
	public Sprite SunDialFrame;
	
	public Sprite ActiveSkillFrame;
	public Sprite PassiveSkillFrame;
	[Header("UI text")]
	public TMP_Text textSkill;

	public Action<UnitSkill, Transform> ShowTooltip;
	Color32 active_top = new Color32(255, 244, 196, 255);
	Color32 active_bottom = new Color32(255, 145, 52, 255);
	Color32 passive_top = new Color32(255, 255, 236, 255);
	Color32 passive_bottom = new Color32(0, 102, 255, 255);


	private void Start()
    {
		rt = transform.GetComponent<RectTransform>();
		
	
	
    }
	
	public void RenderSkill(UnitSkill skill, int index) {
		Skill = skill;
		// bgImg.sprite = skill.active ? bgActive : bgPassive;
		
		// frame
		Common.setObjOpacity(bgImg.gameObject,0);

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
		
		// skill type
		Common.setObjOpacity(skillTypeImg.gameObject,0);

		if (skill.active)
		{
			skillTypeImg.sprite = ActiveSkillFrame;
			textSkill.text = LanguageKeys.SkillActive.Text();
			textSkill.colorGradient= new VertexGradient(active_top, active_top, active_bottom, active_bottom);
			
		}
		else
		{
			skillTypeImg.sprite = PassiveSkillFrame;
			textSkill.text = LanguageKeys.SkillPassive.Text();
			textSkill.colorGradient = new VertexGradient(passive_top, passive_top, passive_bottom, passive_bottom);
		}
		
		Common.setObjOpacity(skillTypeImg.gameObject,1);

		// skill avatar
		Common.setObjOpacity(skillImg.gameObject,0);

		StartCoroutine(Common.RenderUnitSkill(Skill, skillImg, cb:OnImageDoneRendering));
	}

	private void OnImageDoneRendering(Sprite sprite)
	{
		Common.setObjOpacity(skillImg.gameObject,1);
	}
	
	public void OnPointerUp(PointerEventData eventData)
	{
		//if (tooltipObj != null) Destroy(tooltipObj);
	}
	
	public void OnPointerDown(PointerEventData eventData)
	{
		SoundManager.Instance.PlaySfx(SfxClips.Click);
		ShowTooltip?.Invoke(Skill,gameObject.transform);
	}
	
}