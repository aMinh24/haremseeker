using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Spine.Unity;
using UnityEngine;
using UnityEngine.Serialization;


namespace Game
{
    public class BattleSpirit : MonoBehaviour
    {
        public List<SkeletonDataAsset> spiritDataAsset;
        public SkeletonDataAsset initLightSDA;
        public SkeletonDataAsset lightSDA;

        public SkeletonDataAsset explodeDA;
        public SkeletonDataAsset damageDA;

        [Header("Fx prefabs")] public GameObject HealingFx;
        public GameObject PoisonFx;
        public GameObject ImpactFx;


        public BattleCard Card { get; private set; }


        [HideInInspector] public BattleCell Cell { get; private set; }
        [HideInInspector] public SpiritType Type;
        [HideInInspector] public bool IsEnemy = false;
        [HideInInspector] public int PhaseTurnLeft = 1;

        private SpineAnimator _baseSA, _lightSA, _initLightSA;
        public Game01 game01;


        //=========

        public IEnumerator ApplyCard(BattleCard card, BattleCell cell)
        {
            Card = card;
            Cell = cell;
            Cell.Spirit = this;
            this.transform.position = cell.transform.position;

            Type = (SpiritType)cell.Element;

            PhaseTurnLeft = Type == SpiritType.Phoenix ? 2 : 1;

            var skeletonDA = spiritDataAsset.ElementAtOrDefault(((int)cell.Element) - 1);
            if (skeletonDA == null)
            {
                Cell.Spirit = null;
                yield break;
            }

            _baseSA = new SpineAnimator(skeletonDA, this.transform);
            _baseSA.SetLayerSortingOrder(GetLayerName(), 2);
            _baseSA.setSkin(0);
            _baseSA.SetAnimation("idle");
            _baseSA.Reload();
            StartCoroutine(_baseSA.SetAnimateColor(false, duration: 0.6f));
            StartCoroutine(InitLight());

            yield return game01.Helper.Delay(0.7f);

        }

        private string GetLayerName()
        {
            return Cell.LayerName.Replace("Cell", "Unit");
        }

        private IEnumerator InitLight()
        {
            _lightSA = new SpineAnimator(lightSDA, this.transform);
            _lightSA.setSkin(0);
            _lightSA.SetLayerSortingOrder(GetLayerName(), 3);
            _lightSA.SetAnimation(0, false);
            _lightSA.skeletonAnimation.gameObject.transform.localPosition = new Vector3(0, -0.071f);
            _lightSA.skeletonAnimation.gameObject.transform.localScale = new Vector3(0.1096348f, 0.1096348f);
            _lightSA.alpha = 0;
            _lightSA.Reload();

            _initLightSA = new SpineAnimator(initLightSDA, this.transform);
            _initLightSA.setSkin(0);
            _initLightSA.SetLayerSortingOrder(GetLayerName(), 4);
            _initLightSA.SetAnimation(0, false);
            _initLightSA.skeletonAnimation.gameObject.transform.localPosition = new Vector3(0, 0.75f);
            _initLightSA.skeletonAnimation.gameObject.transform.localScale = new Vector3(0.24f, 0.24f);
            _initLightSA.Reload();
            yield return game01.Helper.Delay(1.0f);
            if (_initLightSA != null)
            {
                _initLightSA.Destroy();
                _initLightSA = null;
            }
        }

        // private void OnDestroy()
        // {
        //     spiritDataAsset.ForEach(Resources.UnloadAsset);
        //     Resources.UnloadAsset(initLightSDA);
        //     Resources.UnloadAsset(lightSDA);
        //     Resources.UnloadAsset(explodeDA);
        //     Resources.UnloadAsset(damageDA);
        // }

        public void Flip()
        {
            var scale = transform.localScale;
            scale.x *= -1;
            transform.localScale = scale;
        }

        //================

        private void Start()
        {
            Flip();
        }

        public IEnumerator StartPhase(List<RSUnitDamageData> unitDamageData = null, bool shouldRelay = true)
        {

            var data = BattleCell.GetAOECells(Cell.location, new List<int>() { 1, 3, 5, 7, 9, 11 },
                Cell.game01.battleCells);
            var cellInfo = Common.cellInfoData.cells.First(x => x.id == "H-01");
            foreach (var item in data.Keys)
            {
                print(item + " - " + data[item].Info.id + " - " + data[item].location.X + "," + data[item].location.Y +
                      ": " + (data[item].Unit == null ? "N/A" : data[item].Unit.UnitConfig.unitInfo.id));
            }

            Cell.ToggleForAction(true, true, false);
            yield return game01.Helper.Delay(0.3f);



            //log damage
            if (unitDamageData is null && shouldRelay)
            {
                var unitDamages = new List<RSUnitDamageData>();

                if (Type == SpiritType.Phoenix)
                {
                    foreach (var item in data.Values)
                    {
                        if (!item.HasValidUnit) continue;
                        var rs = item.Unit.CalculateDamageToDie(40, null);
                        unitDamages.Add(RSUnitDamageData.Init(item.Unit.UniqueId, rs));

                    }
                }

                Cell.game01.LogSpiritAction(Cell.location, unitDamages);
            }

            switch (Type)
            {
                // damage all nearby => OK
                case SpiritType.Phoenix:
                {
                    _baseSA.SetAnimation("attack", false);
                    _baseSA.addAnimation("idle", true);
                    SoundManager.Instance.PlaySfx(SfxClips.PhoenixSkill);
                    yield return game01.Helper.Delay(0.35f);
                    StartCoroutine(Cell.game01.ShakeCamera(1.25f, maxAmplitude: 15, withStoneRain: false));
                    yield return game01.Helper.Delay(0.5f);

                    print("Number of cell: " + data.Count);
                    var shouldWait = false;
                    foreach (var item in data.Values)
                    {
                        StartCoroutine(Common.initEffectSpine(explodeDA, item.transform));

                        if (!item.HasValidUnit)
                        {
                            StartCoroutine(Common.initEffectSpine(damageDA, this.transform,
                                customPosition: item.transform));
                            SoundManager.Instance.PlaySfx(SfxClips.PhoenixExplodeCell);
                        }
                        else
                        {
                            if (shouldRelay)
                            {
                                if (item.Unit.CanBlockAllSpiritEffect()) continue;
                                StartCoroutine(item.Unit.Damage(35, null, DamageReason.FireTornado));
                            }

                            shouldWait = true;
                        }

                        yield return game01.Helper.Delay(0.08f);
                    }

                    if (shouldWait) yield return game01.Helper.Delay(0.75f);
                    break;
                }
                // turn all cell to plain => OK
                case SpiritType.Golem:
                {
                    _baseSA.SetAnimation("attack", false);
                    _baseSA.addAnimation("idle", true);
                    // SoundManager.Instance.PlaySfx(SfxClips.PhoenixSkill);
                    // yield return game01.Helper.Delay(1f);

                    StartCoroutine(game01.Helper.DelayCoroutine(0.13f,
                        () => { StartCoroutine(ShowGameObjectFx(ImpactFx, 5f)); }));

                    yield return game01.Helper.Delay(0.58f);
                    StartCoroutine(game01.Helper.DelayCoroutine(0.05f,
                        () => { StartCoroutine(Cell.game01.ShakeCamera(0.3f, 1.25f, maxAmplitude: 20)); }));
                    foreach (var item in data.Values)
                    {

                        if (item.IsLocked) continue;
                        if (item.Cell3 != null) continue;
                        if (item.Spirit != null) continue;
                        // if (item.location.Equals(Cell.location)) continue;

                        if (item.HasValidUnit && !item.location.Equals(Cell.location))
                        {
                            if (item.Unit.CanBlockAllSpiritEffect()) continue;
                            Logger.Info("StartPhase/Golem", item.Unit.UnitConfig.unitInfo.LocaleDisplayData.name);

                            if (shouldRelay)
                            {
                                StartCoroutine(item.Unit.ApplyStatusFxsByChance(
                                    item.Unit,
                                    35,
                                    new List<RSGameSocketActionUnitApplyStatusFx>()
                                    {
                                        new RSGameSocketActionUnitApplyStatusFx()
                                            { status = UnitStatusFXs.Confused, turn = 1 }
                                    },
                                    showDamage: true));
                            }

                            continue;
                        }

                        item.ClearCellCachedData();
                        item.Transform(cellInfo);
                    }

                    Cell.Transform(cellInfo);
                    yield return game01.Helper.Delay(1f);
                    break;
                }
                //upgrade to level 2 near by cells => OK
                case SpiritType.Hydra:
                {
                    _baseSA.SetAnimation("attack", false);
                    _baseSA.addAnimation("idle", true);
                    // SoundManager.Instance.PlaySfx(SfxClips.PhoenixSkill);
                    StartCoroutine(ShowGameObjectFx(HealingFx, 5f));
                    // yield return game01.Helper.Delay(1f);

                    yield return game01.Helper.Delay(0.3f);
                    foreach (var item in
                             from item in data.Values
                             where !item.IsLocked
                             where item.Cell3 == null
                             where item.Spirit == null
                             where !item.location.Equals(Cell.location)
                             select item)
                    {
                        //unit xung quanh tang 25% mau con lai
                        if (shouldRelay)
                        {
                            if (item.HasValidUnit)
                            {
                                var liveData = item.Unit.LiveData();
                                var value = Common.round(liveData.LiveHP * 0.25f);
                                StartCoroutine(item.Unit.Recover(value));
                                continue;
                            }
                        }

                        var transformData = new Dictionary<string, string>()
                        {
                            { "H-02", "H-03" },
                            // {"H-04", "H-05"},
                            { "H-06", "H-07" },
                            // {"H-08", "H-09"},
                            { "H-10", "H-11" },
                            { "H-12", "H-13" },
                            { "H-03", "" },
                            // {"H-05", ""},
                            { "H-07", "" },
                            // {"H-09", ""},
                            { "H-11", "" },
                            { "H-13", "" },
                            { "H-01", "" }
                        };

                        var cellId = transformData[item.Info.id];
                        if (cellId == "") continue;
                        cellInfo = Common.cellInfoData.cells.First(x => x.id == cellId);
                        item.ClearCellCachedData();
                        item.Transform(cellInfo, skipDuplicate: true);
                    }

                    yield return game01.Helper.Delay(1f);
                    break;
                }
                //apply poison on unit nearyby => OK
                case SpiritType.Sylph:
                {
                    // Run spirit attack animation
                    _baseSA.SetAnimation("attack", false);
                    _baseSA.addAnimation("idle", true);
                    // SoundManager.Instance.PlaySfx(SfxClips.PhoenixSkill);
                    StartCoroutine(ShowGameObjectFx(PoisonFx, 5f));

                    yield return game01.Helper.Delay(0.2f);
                    // Trigger spirit skill effect
                    foreach (var item in
                             from item in data.Values
                             where item.Unit != null
                             where item.Cell3 == null
                             where item.Spirit == null
                             where !item.Unit.IsDead
                             where !item.location.Equals(Cell.location)
                             where item.HasValidUnit
                             where !item.Unit.CanBlockAllSpiritEffect()
                             select item)
                    {
                        if (shouldRelay)
                        {
                            yield return game01.Helper.DelayCoroutine(0.3f, () =>
                            {
                                StartCoroutine(item.Unit.ApplyPoisonBomb(
                                    3,
                                    null,
                                    showTitle: true));
                            });
                        }
                        else
                        {
                            yield return game01.Helper.Delay(0.3f);
                        }
                    }

                    var BASE_DELAY = 0.7f;
                    var SEQUENCE_DELAY = 0.15f;
                    yield return game01.Helper.Delay(BASE_DELAY + SEQUENCE_DELAY * data.Values.Count);
                    break;
                }
            }

            Cell.ToggleForAction(true, false, false);
        }


        private IEnumerator ShowGameObjectFx(GameObject prefab, float delayBeforeDestroy)
        {
            yield return Common.initEffectObject(prefab, this.transform, delayDestroy: delayBeforeDestroy,
                layerName: GetLayerName());
        }

        public IEnumerator EndPhase(Action onSpiritKill = null, bool force = false)
        {
            // Calc spirit available turn
            // DestroyInGame spirit when out of turn
            if (force) PhaseTurnLeft = 0;
            else PhaseTurnLeft--;

            if (PhaseTurnLeft != 0) yield break;

            onSpiritKill?.Invoke();
            yield return KillSpirit();
        }

        public IEnumerator KillSpirit()
        {
            // Fade out GO and DestroyInGame itself
            var anim = new AnimateHelper(0.5f, 1.0f, 0);
            SoundManager.Instance.PlaySfx(SfxClips.UnitDead);
            while (anim.update())
            {
                _baseSA.alpha = anim.value;
                yield return null;
            }

            _baseSA.alpha = 0;

            Cell.Spirit = null;
            gameObject.SetActive(false);
            Destroy(gameObject);
        }



    }
}



