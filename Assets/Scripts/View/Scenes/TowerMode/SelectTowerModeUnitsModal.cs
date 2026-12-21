using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System;

public class SelectTowerModeUnitsModal : MonoBehaviour
{
    public Button saveBtn;
    public UnitCardList listController;
    public Action<List<UnitConfig>> OnSave;
    public List<UnitConfig> _selectedUnitConfigs;
    const int MAX_UNIT_CAN_SELECT= 3;
    private readonly Throttle _throttle = new Throttle(1);

    public void Start() {
        listController.OnCardChanged = HandleCardSelect;
    }
    public void RenderUnits(List<UnitConfig> units) {
        _selectedUnitConfigs = units;
        listController.RenderUnits(_selectedUnitConfigs);
        listController.CanSelect = !(_selectedUnitConfigs.Count >= MAX_UNIT_CAN_SELECT);
    }
    public void HandleCardSelect(UnitConfig selectedUnit, bool isSelected = false) {
        if (isSelected && _selectedUnitConfigs.Count >= MAX_UNIT_CAN_SELECT) return;
        if (isSelected) {
            _selectedUnitConfigs.Add(selectedUnit);
        }else {
            var index = _selectedUnitConfigs.FindIndex(u => u.unitInfo.id == selectedUnit.unitInfo.id);
            if (index > -1)
            {
                _selectedUnitConfigs.RemoveAt(index);
            }
        }

        // ReValidate card amount
        listController.CanSelect = !(_selectedUnitConfigs.Count >= MAX_UNIT_CAN_SELECT);
    }
    public void Exit()
    {
        ModalController.Instance.CloseModal();
    }
    public void Save() {
        _throttle.Run(() =>
        {
            OnSave?.Invoke(_selectedUnitConfigs);
        
            var unitConfigList = Tracker.Utility.GetUnitConfigListTrack(_selectedUnitConfigs);

            Tracker.Instance.TrackActionEvent(EventName.pvpTowerUnitsReady.ToString(), new Dictionary<string, object>()
            {
                {
                    "units",unitConfigList
                },
            });
        
            Exit();    
        });
    }
}
