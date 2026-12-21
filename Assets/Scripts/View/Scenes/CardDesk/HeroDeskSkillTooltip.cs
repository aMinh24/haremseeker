using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Spine;
using TMPro;
using UnityEngine;

public class HeroDeskSkillTooltip : MonoBehaviour
{
    [SerializeField] public TextMeshProUGUI textName;
    [SerializeField] public TextMeshProUGUI textDesc;
    [SerializeField] private GameObject _active;

    public Transform arrow;

    public ClickOutsideDetector clickOutsideDetector;

    public Transform WrapperTrans;
    public Transform UIObjectTrans;

    public Transform StatusBlocksTrans;
    public GameObject StatusBlock;
    private List<GameObject> _statusBlockList = new List<GameObject>();

    public UnitSkill skillData;

    public void Render(UnitSkill skill)
    {
        skillData = skill;

        textName.text = skill.LocaleDisplayData.name;
        _active.SetActive(skill.active);
        if (skill.active)
        {
            textDesc.text = $"{GetRuneNameBySkillSlotIndex(skill.slot)} \n{skill.LocaleDisplayData.desc}";
        }
        else
        {
            textDesc.text = skill.LocaleDisplayData.desc;
        }
        RenderStatusFxBlock(Common.GetStatusFxsFromText(skill.desc));
    }

    public void RenderStatusFxBlock(List<UnitStatus> statusFxs)
    {
        List<UnitStatus> unitStatusList = new List<UnitStatus>(statusFxs);

            unitStatusList = unitStatusList.GroupBy(u => u.id)
                                           .Select(g => g.First())
                                           .ToList();
        foreach (var statusFx in unitStatusList)
        {
            var statusBlock = Instantiate(StatusBlock, StatusBlocksTrans);
            statusBlock.SetActive(true);
            statusBlock.TryGetComponent<CardDeskDetailDescText>(out var statusDetail);
            if (statusDetail)
            {
                statusDetail.Render(statusFx.id, $"<color=#E88931>{statusFx.LocaleDisplayData.name}</color>: {statusFx.LocaleDisplayData.desc}", false);
            }
            _statusBlockList.Add(statusBlock);
        }
    }

    private string GetRuneNameBySkillSlotIndex(int slotIndex)
    {
        switch (slotIndex)
        {
            case 1:
                return LanguageKeys.TypeSkillUnitStart.Text();
            case 2:
                return LanguageKeys.TypeSkillUnitMoon.Text();
            case 3:
                return LanguageKeys.TypeSkillUnitSun.Text();
            default: return "";
        }
    }
}
