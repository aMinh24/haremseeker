

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using EditorCools;
using UnityEngine;

namespace Game
{
    public enum TriggerUnitActionType
    {
        Attack,
        Damage,
        Heal,
        ApplyStatuses
    }

    public class TriggerUnitAction
    {
        public TriggerUnitActionType type;
        public List<TriggerGameAction> gameActions;
        public TriggerUnitAttackData unitAttackData;
        public TriggerUnitHealData unitHealData;
        public TriggerUnitDamageData unitDamageData;
    }

    public class TriggerUnitHealData
    {
        public int amount = 0;
        public RSPoint targetLocation;
    }

    public class TriggerUnitDamageData
    {
        public DamageReason reason;
        public int amount = 0;
        public RSPoint targetLocation;
    }

    public class TriggerUnitAttackData
    {
        public List<int> triggeredCellLocation;
        public UnitAttackAction attackAction;
        public int amount = 0;
        public DamageReason reason;
        public RSPoint actorLocation;
    }

    public enum TriggerGameActionType
    {
        Delay,
        ShowFx,
        ShowText,
        SpawnSubUnit,
        Astronomy
    }

    [Serializable]
    public class TriggerDelayActionData
    {
        public float amount;
    }

    [Serializable]
    public class TriggerSpawnSubUnitActionData
    {
        public string unitId;
        public RSPoint location;
    }

    [Serializable]
    public class TriggerAstronomyActionData
    {
        public RSPoint location;
    }

    [Serializable]
    public class TriggerShowFxActionData
    {
        public int fxIndex;
        public RSPoint actorLocation;
    }

    [Serializable]
    public class TriggerShowTextActionData
    {
        public string text;
        public Color color;
        public RSPoint actorLocation;
    }

    [Serializable]
    public class TriggerGameAction
    {
        public TriggerGameActionType type;
        public TriggerDelayActionData delayActionData = null;
        public TriggerShowFxActionData showFxActionData = null;
        public TriggerShowTextActionData showTextActionData = null;
        public TriggerSpawnSubUnitActionData spawnSubUnitData = null;
        public TriggerAstronomyActionData astronomyActionData = null;
    }

    /// <summary>
    /// Sandbox mode (test only)
    /// </summary>
    public partial class Game01
    {
        private GameMode? _previousGameMode = null;
        public bool IsInSandbox => (Mode == GameMode.Sandbox);

        [Button]
        public void ToggleSandbox()
        {
            if (IsInSandbox)
            {
                Mode = _previousGameMode.Value;
                TogglePause(false);
                return;
            }

            _previousGameMode = Mode;
            Mode = GameMode.Sandbox;
            TogglePause(true);
        }

        public IEnumerator RunGameScript(TriggerGameAction data)
        {
            switch (data.type)
            {
                case TriggerGameActionType.Delay:
                {
                    yield return new WaitForSeconds(data.delayActionData.amount);
                    break;
                }
                case TriggerGameActionType.ShowText:
                {
                    var unit = units.FirstOrDefault(
                        x => x.CurrentCell.location == data.showTextActionData.actorLocation);
                    if (unit == null) break;
                    unit.ShowText(data.showTextActionData.text, data.showTextActionData.color);
                    break;
                }
                case TriggerGameActionType.Astronomy:
                {
                    var cell = battleCells.FirstOrDefault(x => x.location == data.astronomyActionData.location);
                    if (cell == null) break;
                    yield return ProcessAstronomyTowerOnCell(cell);
                    break;
                }
            }

            yield return null;
        }
    }
}