using System;
using System.Collections.Generic;
using UnityEngine;

public class ArenaSpineList : MonoBehaviour
{
        [SerializeField] private List<ArenaModeLayoutItem> unitSpineControllers = new List<ArenaModeLayoutItem>(3);
        public Action<UnitConfig> OnUnitRemoved = null;

        public void Render(List<UnitConfig> unitConfigs)
        {
                for (int index = 0; index < unitSpineControllers.Count; index++)
                {
                        // Logger.Info("RenderUnits", $"Current unit config count={unitConfigs.Count}");
                        // Logger.Info("RenderUnits", $"Current index={index}");
                        // If current pos not containing any unit
                        if (index > unitConfigs.Count - 1)
                        {
                                Logger.Warning("RenderUnits", $"No config found at pos={index}");
                                unitSpineControllers[index].unitConfig = null;
                                continue;
                        };
                        var config = unitConfigs[index];
                        // If config existed at current index => no need to render 
                        if (unitSpineControllers[index].unitConfig?.unitInfo?.id == config.unitInfo.id) continue;
                        // Render unit info & spine
                        unitSpineControllers[index].unitConfig = config;
                        unitSpineControllers[index].onDeselect = OnUnitRemoved;
                }
        }
}