using System.Collections;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;

namespace Game
{
    public partial

    class BattleUnit : MonoBehaviour
    {
        public IEnumerator SetProtector(BattleUnit unit, bool shouldRelay = true)
        {
            if (shouldRelay) game01.LogProtectTarget(ProtectTargetActionType.Set, this, unit);
            Protector = unit;
            unit.ProtectingTarget = this;

            game01?.ActionLogger.Info(
                $"[{unit.UnitConfig.unitInfo.id}][PROTECT][TARGET_SELECTED] -> {this.UnitConfig.unitInfo.id}");
            game01?.ActionLogger.Info(
                $"[{UnitConfig.unitInfo.id}][PROTECT][WILL BE PROTECTED] (by {Protector.UnitConfig.unitInfo.id})");
            yield return null;
        }

        public List<GameObject> GetSubUnitFx(string unitId = null)
        {
            var id = unitId ?? UnitConfig.unitInfo.id;
            GameObject inFx = null;
            GameObject outFx = null;
            GameObject attackingFx = null;
            GameObject idleFx = null;
            GameObject attackedFx = null;

            switch (id)
            {
                // Fire
                case "T-01":
                {
                    inFx = GameResources.Instance.GetSubUnitFx(0);
                    outFx = GameResources.Instance.GetSubUnitFx(1);
                    attackingFx = GameResources.Instance.GetSubUnitFx(4);
                    idleFx = GameResources.Instance.GetSubUnitFx(2);
                    attackedFx = GameResources.Instance.GetSubUnitFx(3);
                    break;
                }
                // Earth
                case "T-03":
                {
                    inFx = null;
                    outFx = null;
                    attackingFx = null;
                    idleFx = GameResources.Instance.GetSubUnitFx(5);
                    attackedFx = GameResources.Instance.GetSubUnitFx(6);
                    break;
                }
                // Wind
                case "T-02":
                {
                    idleFx = GameResources.Instance.GetSubUnitFx(14);
                    inFx = GameResources.Instance.GetSubUnitFx(12);
                    outFx = GameResources.Instance.GetSubUnitFx(13);
                    attackingFx = GameResources.Instance.GetSubUnitFx(16);
                    attackedFx = GameResources.Instance.GetSubUnitFx(15);
                    break;
                }
                // Water
                case "T-04":
                {
                    idleFx = GameResources.Instance.GetSubUnitFx(9);
                    inFx = GameResources.Instance.GetSubUnitFx(7);
                    outFx = GameResources.Instance.GetSubUnitFx(8);
                    attackingFx = GameResources.Instance.GetSubUnitFx(11);
                    attackedFx = GameResources.Instance.GetSubUnitFx(10);
                    break;
                }
                //WaterHeal
                case "T-05":
                {
                    idleFx = GameResources.Instance.GetSubUnitFx(17);
                    inFx = null;
                    outFx = null;
                    attackingFx = GameResources.Instance.GetSubUnitFx(18);
                    attackedFx = null;
                    break;
                }
                //Sol Altar
                case "T-06":
                    {
                        idleFx = null;
                        inFx = null;
                        outFx = null;
                        attackingFx = null;
                        attackedFx = null;
                        break;
                    }
                case "T-07":
                    {
                        idleFx = null;
                        inFx = null;
                        outFx = null;
                        attackingFx = null;
                        attackedFx = null;
                        break;
                    }
                case "T-08":
                    {
                        idleFx = null;
                        inFx = null;
                        outFx = null;
                        attackingFx = null;
                        attackedFx = null;
                        break;
                    }
                //Yam altar
                case "T-09":
                    {
                        idleFx = null;
                        inFx = null;
                        outFx = null;
                        attackingFx = null;
                        attackedFx = null;
                        break;
                    }
                //Sol
                case "T-10":
                    {
                        idleFx = null;
                        inFx = GameResources.Instance.GetSubUnitFx(20);
                        outFx = GameResources.Instance.GetSubUnitFx(221);
                        attackingFx = GameResources.Instance.GetSubUnitFx(22);
                        attackedFx = null;
                        break;
                    }
                //Shu
                case "T-11":
                    {
                        idleFx = null;
                        inFx = null;
                        outFx = null;
                        attackingFx = GameResources.Instance.GetSubUnitFx(23);
                        attackedFx = null;
                        break;
                    }
                //Pan
                case "T-12":
                    {
                        idleFx = null;
                        inFx = null;
                        outFx = null;
                        attackingFx = null;
                        attackedFx = null;
                        break;
                    }
                //Yam
                case "T-13":
                    {
                        idleFx = null;
                        inFx = null;
                        outFx = null;
                        attackingFx = GameResources.Instance.GetSubUnitFx(19);
                        attackedFx = null;
                        break;
                    }
            }

            return new List<GameObject> { inFx, outFx, attackingFx, attackedFx, idleFx };
        }


        public IEnumerator SetSubUnitAction(UnitActionFx action)
        {
            HashSet<string> fxAttackOnYourSelf = new HashSet<string> { "T-05", "T-13"};
            switch (action)
            {
                case UnitActionFx.Idle:
                {
                    _baseSA.addAnimation("idle");
                    var obj = Common.GetValueOrDefault(_hangingActionFxObject, action);
                    if (obj != null)
                    {
                        if (obj.activeSelf == true) break;
                        obj.SetActive(true);
                        yield return Common.AnimateOpacityObject(obj, 0, 1, 0.2f);
                        break;
                    }

                    var idleFx = GetSubUnitFx()[4];
                    yield return ShowGameObjectFx(idleFx, isLooped: true, onInitialized: initObj =>
                    {
                        _hangingActionFxObject.ForceAdd(action, initObj, false);
                        obj = initObj;
                    });
                    break;
                }
                case UnitActionFx.In:
                {
                    var fx = GetSubUnitFx();
                    var inFx = fx[0];
                    var outFx = fx[1];
                    _baseSA.SetAnimation("in", false);
                    StartCoroutine(ShowGameObjectFx(inFx));
                    yield return game01.Helper.Delay(0.2f);
                    break;
                }
                case UnitActionFx.Out:
                {
                    // Clean up idle fx
                    var idleFx = Common.GetValueOrDefault(_hangingActionFxObject, UnitActionFx.Idle);
                    if (idleFx != null)
                    {
                        yield return Common.AnimateOpacityObject(idleFx, 1, 0, 0.2f);
                        idleFx.SetActive(false);
                    }

                    var fx = GetSubUnitFx();
                    var inFx = fx[0];
                    var outFx = fx[1];
                    var attackingFx = fx[2];

                    _baseSA.SetAnimation("out", false);
                    StartCoroutine(ShowGameObjectFx(outFx));
                    SoundManager.Instance.PlaySfx(SfxClips.NinjaMoving);
                    yield return game01.Helper.Delay(0.2f);
                    break;
                }
                case UnitActionFx.Damage:
                {
                    break;
                }
                case UnitActionFx.Attack:
                    {
                        _baseSA.SetAnimation("attack", false);
                        if (fxAttackOnYourSelf.Contains(UnitConfig.unitInfo.id))
                        {
                            var fx = GetSubUnitFx();
                            var attackingFx = fx[2];
                            if (attackingFx != null)
                            {
                                yield return ShowGameObjectFx(attackingFx);
                            }
                        }
                        yield return game01.Helper.Delay(0.2f);
                        break;
                    }
            }
        }
    }
}
