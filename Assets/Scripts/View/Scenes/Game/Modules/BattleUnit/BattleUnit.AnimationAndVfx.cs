using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Game.Rougelike.Constants;
using NaughtyAttributes;
using Newtonsoft.Json;
using Spine.Unity;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using Color = UnityEngine.Color;

namespace Game
{
    

    public partial class BattleUnit : MonoBehaviour
    {
        private void OnSkeletonLoaded(string asset, string data, SkeletonDataAsset skeletonDataAsset)
        {
            _originalSkeletonDataAsset = skeletonDataAsset;
            _baseSA = new SpineAnimator(skeletonDataAsset, this.transform, this.MaxSpineSize, true)
            {
                skeletonAnimation =
                {
                    name = "BattleUnitSpine"
                }
            };
            _baseSA.SetAnimation("idle");
            _baseSA.setSkin(0);
            RefreshLayerSortingOrder();
            _baseSA.Reload();
            SpineInitialized = true;

            if (UnitConfig.unitInfo.id == "M-11") GameResources.Instance.GetFxPrefab(GameResourceFx.turtleEffect).SetActive(true);

            ResetSpineColor();
        }

        public void CleanUpSkillFx(bool shouldRelay = true)
        {
            Logger.Info("CleanUpSkillFx", UnitConfig.unitInfo.id);
            if (shouldRelay) game01.LogClearSkillFx(this);
            if (_skillEffectObject == null) return;
            Destroy(_skillEffectObject);
            _skillEffectObject = null;
        }

        private void RefreshLayerSortingOrder(string defaultLayerName = "Popup")
        {
            if (_baseSA == null) return;
            if (CurrentCell is null)
            {
                layerName = defaultLayerName;
                _baseSA.SetLayerSortingOrder(layerName, 0);
            }
            else
            {
                var isOddColumn = CurrentCell.location.X % 2 == 0;
                layerName = "Unit";
                layerName = isOddColumn switch
                {
                    true when CurrentCell.location.Y == 1 => "UnitT2",
                    true when CurrentCell.location.Y == -1 => "UnitB2",
                    false when CurrentCell.location.Y == 0 => "UnitT1",
                    _ => layerName
                };
                if (!isOddColumn && CurrentCell.location.Y == -1) layerName = "UnitB1";
                SetLayerSortingOrder(layerName, 0);
                 foreach(var e in _hangingFxObject.Values){
                    Common.SetSortingLayer(e, layerName, "10", null);
                }
                if(_skillEffectObject != null){
                     Common.SetSortingLayer(_skillEffectObject, layerName);
                }
            }
        }

        public void SetLayerSortingOrder(string layerName, int sortingOrder)
        {
            if (_baseSA == null) return;
            _baseSA.SetLayerSortingOrder(layerName, sortingOrder);

            var fxPrefabs = new List<GameResourceFx>()
            {
                GameResourceFx.waterEffect,
                GameResourceFx.turtleEffect,
                GameResourceFx.bearIceEffect,
                GameResourceFx.bearIceEffect2,
            };

            foreach (var fx in fxPrefabs)
            {
                var obj = GameResources.Instance.GetFxPrefab(fx);
                if(obj is null) continue; 
                if(fx == GameResourceFx.turtleEffect) Common.SetSortingLayer(obj, layerName, -1);
                else Common.SetSortingLayer(obj, layerName);
            }
        }

        public void SetRenderLayer(string layerName)
        {
            if (_baseSA == null) return;
            Common.setRenderLayer(gameObject, layerName);
        }

        public IEnumerator ToggleFadingAnimation(
            bool isFadeOut = true,
            SpineAnimatorFadeCompleteDelegate fadeCallback = null,
            Color? color = null,
            float duration = 0.5f)
        {
            if (_baseSA == null) yield break;
            yield return _baseSA.SetAnimateColor(isFadeOut, fadeCallback, color, duration);
        }

        public void SetSpineColor(Color color, float opacity)
        {
            _baseSA?.setFillColor(color, opacity);
        }

        public void Flip(int side = 0)
        {
            var scale = transform.localScale;
            switch (side)
            {
                case > 0:
                    scale.x = (scale.x > 0 ? 1 : -1) * scale.x;
                    break;
                case < 0:
                    scale.x = (scale.x > 0 ? -1 : 1) * scale.x;
                    break;
                default:
                    scale.x *= -1;
                    break;
            }

            transform.localScale = scale;

            if (_skillEffectObject is not null)
                _skillEffectObject.transform.localScale =
                    new Vector3(transform.localScale.x < 0 ? -0.85f : 0.85f, 0.85f, 0.85f);

            textAnim.transform.localScale =
                new Vector3((transform.localScale.x < 0 ? -1 : 1) * Math.Abs(textAnim.transform.localScale.x),
                    textAnim.transform.localScale.y, textAnim.transform.localScale.z);
            textAnimCritical.transform.localScale = new Vector3(
                (transform.localScale.x < 0 ? -1 : 1) * Math.Abs(textAnimCritical.transform.localScale.x),
                textAnimCritical.transform.localScale.y, textAnimCritical.transform.localScale.z);
            _debugHp.transform.localScale =
                new Vector3((transform.localScale.x < 0 ? -1 : 1) * Math.Abs(_debugHp.transform.localScale.x),
                    _debugHp.transform.localScale.y, _debugHp.transform.localScale.z);
            _debugBlock.transform.localScale =
                new Vector3((transform.localScale.x < 0 ? -1 : 1) * Math.Abs(_debugHp.transform.localScale.x),
                    _debugHp.transform.localScale.y, _debugHp.transform.localScale.z);


        }

        public IEnumerator ProcessStatusFxAnimation(SkeletonDataAsset skeletonDA)
        {
            
            // Logger.ConditionalInfo(skeletonDA, isTrue: skeletonDA == null);
            if (skeletonDA == null)
            {
                yield return game01.Helper.Delay(0.3f);
                yield break;
            }

            yield return Common.initEffectSpine(
                skeletonDA,
                transform,
                delayDestroy: 2,
                layerName: layerName.Replace("Unit", "Rune"),
                sortingOrder: 2,
                offsetY:0.5f,
                scale: new Vector3(isEnemy ? 1 : -1, 1, 1));

        }

        public void TogglePause(bool isPause)
        {
            if (IsDead) return;
            if (_baseSA == null) return;
            if (isPause) _baseSA.StopAnimation();
            else _baseSA.ResumeAnimation();
        }

        public IEnumerator DamageAnim(
            List<Dictionary<int, float>> dmgs,
            bool showDamage = true,
            DamageReason damageReason = DamageReason.PhysicalAttack,
            bool playSound = true,
            bool isDie = false,
            bool isEvaded = false,
            float delay = 0f,
            bool showText = true,
            bool isTriggerAttack = false,
            int? overrideDamageSound = null
        )
        {
            foreach (var item in dmgs)
            {
                var damage = item.Keys.First();
                delay = item.Values.First();

                if (damage >= 0)
                {
                    yield return ShowDamageEffect(
                        showDamageEffect: showDamage,
                        damageReason: damageReason,
                        playSound: playSound,
                        overrideDamageSound: overrideDamageSound
                    );
                    _baseSA.SetAnimation("damage", false);

                    if (!isDie) _baseSA.addAnimation("idle", true);
                    var isShaking = isEvaded ? true : false;
                    if (showText)
                    {
                        var hpText = isEvaded ? "MISS" : $"-{damage}";
                        var fontSize = isEvaded ? 40 : (dmgs.Count == 1 ? 60 : 55);
                        UnityThread.executeCoroutine(ShowText(
                            hpText,
                            randomPosition: true,
                            fontSize: fontSize,
                            isNum: hpText != "MISS",
                            isShaking: isShaking,
                            color: !isTriggerAttack ? Color.red : Color.gray
                        ));
                    }
                }

                if (delay > 0)
                {
                    if (game01?.Helper != null) yield return game01.Helper.Delay(delay);
                    else if (Application.isEditor)
                    {
                        yield return new WaitForSeconds(delay);
                    }
                }
            }
        }

        private IEnumerator ShowDamageEffect(
            DamageReason damageReason = DamageReason.PhysicalAttack,
            bool playSound = true,
            bool showDamageEffect = true,
            int? overrideDamageSound = null)
        {
            var offsetY = 0.65f;
            var scaleXDirection = gameObject.transform.localScale.x > 0 ? 1 : -1;
            switch (damageReason)
            {
                case DamageReason.EldursEyes:
                {
                    if (showDamageEffect)
                    {
                        offsetY = 0;
                        StartCoroutine(ShowGameObjectFx(GameResourceFx.EldursEyeFx));
                        yield return game01.Helper.Delay(0.2f);
                    }

                    break;
                }
                case DamageReason.Spray:
                {
                    if (showDamageEffect)
                    {
                        offsetY = 0;
                        StartCoroutine(ShowGameObjectFx(GameResourceFx.SprayFx));
                        
                    }

                    if (playSound)
                    {
                        StartCoroutine(Common.delayCoroutine(0.08f, () =>
                        {
                            SoundManager.Instance.PlaySfx(SfxClips.ClickMain);
                        }));
                        // Repeat sound 3 times
                        for (var i = 0; i < 3; i++)
                        {
                            SoundManager.Instance.PlaySfx(SfxClips.SprayDown);
                            if (game01 != null) yield return game01.Helper.Delay(0.1f);
                        }
                    }
                    // if (game01 != null) yield return game01.Helper.Delay(0.2f);
                    // else yield return new WaitForSeconds(0.2f);

                    break;
                }
                case DamageReason.LightOut:
                {
                    if (showDamageEffect)
                    {
                        offsetY = 0.36f;
                        StartCoroutine(ShowGameObjectFx(GameResourceFx.LightOutFx, offsetY: offsetY, onAfterSpawn: (obj) =>{
                             _fxObj.Add(obj);
                        }));
                        yield return game01.Helper.Delay(0.7f);
                        if (playSound) SoundManager.Instance.PlaySfx(SfxClips.FireBallDrop);
                        yield return game01.Helper.Delay(0.3f);
                       
                    }

                    break;
                }
                case DamageReason.T_01_Atk:
                {
                    if (showDamageEffect)
                    {
                        offsetY = 0;
                        var fx = GetSubUnitFx("T-01");
                        StartCoroutine(ShowGameObjectFx(fx[2]));
                    }

                    yield return game01.Helper.Delay(0.6f);
                    if (playSound) SoundManager.Instance.PlaySfx(SfxClips.FireTornado);


                    break;
                }
                case DamageReason.T_02_Atk:
                {
                    if (showDamageEffect)
                    {
                        offsetY = 0;
                        var fx = GetSubUnitFx("T-02");
                        StartCoroutine(ShowGameObjectFx(fx[2]));
                    }
                    yield return game01.Helper.Delay(0.6f);
                    if (playSound) SoundManager.Instance.PlaySfx(SfxClips.FireTornado);

                    


                    break;
                }
                case DamageReason.T_03_Atk:
                {
                    if (showDamageEffect)
                    {
                        offsetY = 0;
                        var fx = GetSubUnitFx("T-03");
                        StartCoroutine(ShowGameObjectFx(fx[2]));
                    }
                    yield return game01 is null ? new WaitForSeconds(0.6f) : game01.Helper.Delay(0.6f);
                    if (playSound) SoundManager.Instance.PlaySfx(SfxClips.FireTornado);
                    
                    

                    break;
                }
                case DamageReason.T_04_Atk:
                {
                    if (showDamageEffect)
                    {
                        offsetY = 0;
                        var fx = GetSubUnitFx("T-04");
                        StartCoroutine(ShowGameObjectFx( fx[2] ));
                    }

                    yield return game01.Helper.Delay(0.6f);
                    
                    if (playSound) SoundManager.Instance.PlaySfx(SfxClips.FireTornado);


                    break;
                }
                case DamageReason.T_10_Atk:
                    {
                        if (showDamageEffect)
                        {
                            offsetY = 0;
                            var fx = GetSubUnitFx("T-10");
                            StartCoroutine(ShowGameObjectFx(fx[2]));
                        }

                        yield return game01.Helper.Delay(0.6f);
                        if (playSound) SoundManager.Instance.PlaySfx(SfxClips.FireTornado);


                        break;
                    }
                case DamageReason.T_11_Atk:
                    {
                        if (showDamageEffect)
                        {
                            offsetY = 0;
                            var fx = GetSubUnitFx("T-11");
                            StartCoroutine(ShowGameObjectFx(fx[2]));
                        }

                        yield return game01.Helper.Delay(0.6f);
                        if (playSound) SoundManager.Instance.PlaySfx(SfxClips.FireTornado);


                        break;
                    }
                case DamageReason.Poison:
                    offsetY = 0;
                    if (playSound) SoundManager.Instance.PlaySfx(SfxClips.Poison);

                    break;
                case DamageReason.QuickPoison:
                    offsetY = 0;
                    if (showDamageEffect)
                    {
                        StartCoroutine(game01.Helper.DelayCoroutine(0.1f,
                            () => { StartCoroutine(ShowGameObjectFx(GameResourceFx.QuickPoison)); }));
                    }

                    if (playSound) SoundManager.Instance.PlaySfx(SfxClips.Poison);
                    break;
                case DamageReason.WaterTerrain:
                    offsetY = 0;
                    if (showDamageEffect)
                    {
                        StartCoroutine(ShowGameObjectFx(GameResourceFx.waterEffect));
                        StartCoroutine(game01.Helper.DelayCoroutine(0.1f, () =>
                            StartCoroutine(ShowGameObjectFx(GameResourceFx.WaterDamage))
                        ));
                    }

                    if (playSound) SoundManager.Instance.PlaySfx(SfxClips.WaterImpact);
                    yield return game01.Helper.Delay(0.18f);

                    break;
                case DamageReason.Turtle:
                    //removed reason
                    break;
                case DamageReason.BearIce:
                case DamageReason.BearIce2:
                    if (showDamageEffect)
                    {
                        StartCoroutine(ShowGameObjectFx(damageReason == DamageReason.BearIce
                            ? GameResourceFx.bearIceEffect
                            : GameResourceFx.bearIceEffect2));
                    }

                    if (playSound) SoundManager.Instance.PlaySfx(SfxClips.BearIceDamage);

                    break;
                case DamageReason.FireBall:
                    if (showDamageEffect)
                    {
                        StartCoroutine(ShowGameObjectFx(GameResourceFx.fireBallEffect, scale: new Vector3(0.4f, 0.4f, 1)));
                        yield return game01.Helper.Delay(0.5f);
                        // yield return game01.ShakeCamera(0.2f, withStoneRain: false, maxAmplitude: 7);
                        StartCoroutine(game01.ShakeCamera(0.1f, withStoneRain: false, maxAmplitude: 15));
                        // yield return game01.Helper.Delay(0.35f);

                    }

                    if (playSound) SoundManager.Instance.PlaySfx(SfxClips.FireBallDrop);
                    break;
                case DamageReason.WindDamage:
                    if (showDamageEffect)
                    {
                        StartCoroutine(ShowGameObjectFx(GameResourceFx.tornadoEffect));
                    }

                    if (playSound) SoundManager.Instance.PlaySfx(SfxClips.WindSwoosh);

                    break;
                case DamageReason.FireDamage:
                    if (showDamageEffect)
                    {
                        StartCoroutine(ShowGameObjectFx(GameResourceFx.fireEffect));
                    }

                    if (playSound) SoundManager.Instance.PlaySfx(SfxClips.WandererFireDamage);
                    break;
                case DamageReason.QuickThunderFlash:
                    if (showDamageEffect)
                    {
                        StartCoroutine(ShowGameObjectFx(GameResourceFx.thunderRodEffect));
                    }

                    if (playSound)
                    {
                        yield return game01.Helper.Delay(0.1f);
                        SoundManager.Instance.PlaySfx(SfxClips.LightningBolt);
                    }

                    break;
                case DamageReason.ThunderRod:
                    if (showDamageEffect)
                    {
                        StartCoroutine(ShowGameObjectFx(GameResourceFx.thunderRodEffect));
                    }

                    if (playSound)
                    {
                        yield return game01.Helper.Delay(0.1f);
                        SoundManager.Instance.PlaySfx(SfxClips.LightningBolt);
                    }

                    break;
                case DamageReason.PoisonedBlock:
                    offsetY = 0;
                    if (showDamageEffect)
                    {
                        StartCoroutine(ShowGameObjectFx(GameResourceFx.poisonousEffect, 5f));
                        yield return game01.Helper.Delay(1.1f);
                    }

                    if (playSound) SoundManager.Instance.PlaySfx(SfxClips.Poison);

                    break;
                case DamageReason.U_67_Skill2:
                    if (showDamageEffect)
                    {
                        StartCoroutine(ShowGameObjectFx(GameResourceFx.U_67_Skill2));
                        yield return game01.Helper.Delay(0.2f);
                    }

                    break;
                case DamageReason.U_67_Skill3:
                    if (showDamageEffect)
                    {
                        StartCoroutine(ShowGameObjectFx(GameResourceFx.U_67_Skill3));
                        yield return game01.Helper.Delay(0.3f);
                    }

                    if (playSound) SoundManager.Instance.PlaySfx(SfxClips.ArrowHit);

                    break;
                case DamageReason.SlashAtk:
                    if (showDamageEffect)
                    {
                        StartCoroutine(ShowGameObjectFx(GameResourceFx.U_11_Skill2, scale: new Vector3(
                            scaleXDirection,
                            1f,
                            1f
                        ), shouldFlip: false));
                    }

                    if (playSound) SoundManager.Instance.PlaySfx(SfxClips.U_11_Cell_Skill2);

                    break;
                case DamageReason.CrawlAtk:
                    if (showDamageEffect)
                    {
                        StartCoroutine(ShowGameObjectFx(GameResourceFx.U_19_NormalAtk, scale: new Vector3(
                            scaleXDirection,
                            1f,
                            1f
                        )));
                    }

                    if (playSound) SoundManager.Instance.PlaySfx(SfxClips.U_19_Cell_NormalAtk);

                    break;
                case DamageReason.M_06_Atk:
                    if (showDamageEffect)
                    {
                        StartCoroutine(ShowGameObjectFx(GameResourceFx.M_06_NormalAtk, scale: new Vector3(
                            scaleXDirection,
                            1f,
                            1f
                        )));
                    }

                    if (playSound) SoundManager.Instance.PlaySfx(SfxClips.M_06_Cell_NormalAtk);
                    break;
                case DamageReason.FireTornado:
                  
                    if (showDamageEffect)
                    {
                        StartCoroutine(ShowGameObjectFx(GameResourceFx.FireTornado, offsetY: 0.14f));
                    }

                    if (playSound) SoundManager.Instance.PlaySfx(SfxClips.FireTornado);
                    break;
                case DamageReason.RedBlash:
                    if (showDamageEffect)
                    {
                        StartCoroutine(ShowGameObjectFx(GameResourceFx.RedBlash));
                    }

                    if (playSound)
                    {
                        SoundManager.Instance.PlaySfx(SfxClips.ClickMain);
                        yield return game01.Helper.Delay(0.3f);
                    }
                    break;
                case DamageReason.WhiteBlash:
                    if (showDamageEffect)
                    {
                        StartCoroutine(ShowGameObjectFx(GameResourceFx.WhiteBlash));
                    }

                    if (playSound)
                    {
                        SoundManager.Instance.PlaySfx(SfxClips.ClickMain);
                        yield return game01.Helper.Delay(0.3f);
                    }
                    break;
                case DamageReason.YellowBlash:
                    if (showDamageEffect)
                    {
                        StartCoroutine(ShowGameObjectFx(GameResourceFx.YellowBlash));
                    }

                    if (playSound)
                    {
                        SoundManager.Instance.PlaySfx(SfxClips.PhoenixExplodeCell);
                        yield return game01.Helper.Delay(0.3f);
                         
                    }
                    break;
                case DamageReason.GreenBlash:
                    if (showDamageEffect)
                    {
                        StartCoroutine(ShowGameObjectFx(GameResourceFx.GreenBlash));
                    }

                    if (playSound)
                    {
                        SoundManager.Instance.PlaySfx(SfxClips.Poison);
                        yield return game01.Helper.Delay(0.3f);
                    }
                    break;
                case DamageReason.WindSkillFX:
                    
                    if (showDamageEffect)
                    {
                        StartCoroutine(ShowGameObjectFx(GameResourceFx.WindSkillFX));
                    }

                    if (playSound) SoundManager.Instance.PlaySfx(SfxClips.WandererFireDamage);

                    yield return game01.Helper.Delay(0.6f);
                    break;
                case DamageReason.FireSwoosh:
                    offsetY = 0;
                    if (showDamageEffect)
                    {
                        StartCoroutine(ShowGameObjectFx(GameResourceFx.FireSwoosh));
                    }

                    if (playSound) SoundManager.Instance.PlaySfx(SfxClips.FireBallDrop);

                    yield return game01.Helper.Delay(0.3f);
                    break;
                case DamageReason.JungleTieUpFX:
                    offsetY = 0;
                    if (showDamageEffect)
                    {
                        StartCoroutine(ShowGameObjectFx(GameResourceFx.JungleTieUpFX));
                    }

                    if (playSound) SoundManager.Instance.PlaySfx(SfxClips.NaturalGrowth);

                    yield return game01.Helper.Delay(0.6f);
                    break;
                case DamageReason.WhirlwindFX:
                    offsetY = 0;
                    if (showDamageEffect)
                    {
                        StartCoroutine(ShowGameObjectFx(GameResourceFx.WhirlwindFX));
                    }

                    if (playSound) SoundManager.Instance.PlaySfx(SfxClips.FireTornado);

                    yield return game01.Helper.Delay(0.6f);
                    break;
                case DamageReason.PowerBash:
                    {
                        if (showDamageEffect)
                        {
                            offsetY = 0.36f;
                            StartCoroutine(ShowGameObjectFx(GameResourceFx.PowerBashFX, offsetY: offsetY,layerName:"RuneB2",sortingOrder:"10", onAfterSpawn: (obj) => {
                                _fxObj.Add(obj);
                            }));
                           
                            yield return game01.Helper.Delay(0.6f);
                            if (playSound) SoundManager.Instance.PlaySfx(SfxClips.FireBallDrop);
                        }

                        break;
                    }
                default:
                    if (playSound)
                    {
                        if (overrideDamageSound != null)
                        {
                            SoundManager.Instance.PlaySfx((SfxClips)overrideDamageSound.Value);
                        }
                        else
                        {
                            SoundManager.Instance.PlaySfx(SfxClips.Damage);
                        }
                    }
                    break;
            }

            // Run spine fx if not prefab
            var damageSDA = GameResources.Instance.GetDamageEffectDataAsset(damageReason);
            if (damageSDA is null || !showDamageEffect) yield break;
            
            Logger.Info("ShowDamageEffect", "Showing spine dmg fx" + damageReason);
            StartCoroutine(Common.initEffectSpine(
                damageSDA,
                parentTransform: transform,
                layerName: layerName,
                sortingOrder: 100,
                offsetY: offsetY
            ));
        }

        private IEnumerator ProcessRevivingAnimation(bool hasReviveAnimation = false)
        {
            // UnityThread.executeCoroutine(showInfoText("Revival", Common.hexColor("0AAB00"), isShaking: false, isNum: false));
            StartCoroutine(ToggleFadingAnimation(false));
            StartCoroutine(Common.initEffectObject(GameResources.Instance.GetFxPrefab(GameResourceFx.revivalPrefab), transform, layerName: layerName,
                delayDestroy: 2.75f, offsetY: 0.15f));

            if (hasReviveAnimation)
            {
                _baseSA.SetAnimation("revival", false);
                _baseSA.addAnimation("idle");
            }
            else
            {
                _baseSA.SetAnimation("idle");
            }

            yield return null;
        }

        public IEnumerator ProcessRecoveringAnimation(
            int hp,
            bool allowExceedMaxHp = false,
            bool showFx = true,
            bool playSound = true,
            bool isRevival = false)
        {


            var isWolf = UnitConfig.unitInfo.id == "U-19";
            if (isRevival)
            {
                _deathType = null;
                yield return ( ProcessRevivingAnimation(isWolf));
            }

         
            if (IsFullyDead) yield break;
            var liveDt = LiveData();
            LiveHP += hp;
            if (!allowExceedMaxHp) LiveHP = Math.Clamp(LiveHP, 0, liveDt.MaxHP);
            StartCoroutine(game01.Helper.DelayCoroutine(0.5f,
                () =>
                {
                    UnityThread.executeCoroutine(ShowText("+" + hp, Common.hexColor("0AAB00"), isShaking: false,
                        isNum: true));
                }));
      
            if (showFx)
            {
                var delay = 1f;
                var soundFx = SfxClips.Healing;
                switch (isRevival)
                {
                    case true:
                        delay = 1.8f;
                        soundFx = SfxClips.Revival;
                        break;
                    // if (fxPrefab != null) StartCoroutine(showObjectEffect(fxPrefab, 5f));
                    // else
                    case false:
                        StartCoroutine(ProcessStatusFxAnimation( GameResources.Instance.GetEffectDataAsset("UC-06") ));
                        break;
                }

                if (playSound) SoundManager.Instance.PlaySfx(soundFx);
                yield return game01.Helper.Delay(delay);
            }
        
            RefreshHpCircleBar();
        }

        public IEnumerator ProcessPoisonBombAnimation()
        {
            StartCoroutine(SpawnPoisonBomb());
            yield return game01.Helper.Delay(1f);
        }

        private IEnumerator SpawnPoisonBomb()
        {
            yield return DamageAnim(new List<Dictionary<int, float>>()
                {
                    new() { { 0, 0 } }
                },
                damageReason: DamageReason.PoisonedBlock,
                showDamage: true,
                showText: false,
                playSound: true);
            TogglePoisonFx();
        }

        private void TogglePoisonFx(bool isShown = true)
        {
            _baseSA?.setFillShader();
            _baseSA?.setMaterialColor("_FillColor", isShown ? Common.hexColor("#440db6") : Color.white);
            _baseSA?.setMaterialFloat("_FillAlpha", 0);

            GameResources.Instance.GetFxPrefab(GameResourceFx.poisonEffectPrefab).SetActive(isShown);
            if (isShown) Common.SetSortingLayer(GameResources.Instance.GetFxPrefab(GameResourceFx.poisonEffectPrefab), layerName, 10);
            StartCoroutine(TogglePoisonBlinkingAnimation(true));
        }

        [Button]
        private void TestBlinkingPoison()
        {
            _shouldBlinking = !_shouldBlinking;
            StartCoroutine(TogglePoisonBlinkingAnimation(true, true));
        }

        private IEnumerator TogglePoisonBlinkingAnimation(bool isShow, bool force = false)
        {
            while (_shouldBlinking || !isShow)
            {
                var poisonAnim = new AnimateHelper(1.0f, isShow ? 0 : 0.5f, isShow ? 0.5f : 0);
                var poisonColor = Common.hexColor("#440db6");
                while (poisonAnim.update())
                {
                    _baseSA.setFillColor(poisonColor, poisonAnim.value);
                    yield return null;
                }
                
                _baseSA.setFillColor(poisonColor, poisonAnim.endValue);

                if (!ApplyingStatusFxs.ContainsKey(UnitStatusFXs.Poison) && !force)
                {
                    Logger.Info("ProcessPoisonBlinkingAnimation", "No poison anymore");
                    _baseSA.setFillColor(Color.white, 0);
                    GameResources.Instance.GetFxPrefab(GameResourceFx.poisonEffectPrefab).SetActive(false);
                    yield break;
                }

                isShow = !isShow;
            }
        }

        public void ToggleStatusFxs(bool isShown = true)
        {
            foreach (var unitStatusFX in ApplyingStatusFxs.Keys.ToList())
            {
                ToggleStatusFx(unitStatusFX, isShown);
            }
        }

        public void ToggleStatusFx(UnitStatusFXs status, bool isShown)
        {
            switch (status)
            {
                case UnitStatusFXs.Poison:
                    TogglePoisonFx(isShown);
                    break;
                case UnitStatusFXs.DarkFlame:
                {
                  
                    if (isShown && !_hangingFxObject.ContainsKey(status))
                    {
                        // Apply fx and save object to dict for future use

                        //comment code because don't have FX darkFlame
                        /*StartCoroutine(ShowGameObjectFx(DarkFlameFx, isLooped: true, onInitialized: (objectFx) =>
                    {
                        _hangingFxObject.Add(status, objectFx);
                    }));*/
                    }
                    else if (!isShown)
                    {
                        // DestroyInGame hanging fx
                        if (!_hangingFxObject.ContainsKey(status)) return;
                        Destroy(_hangingFxObject[status]);
                    }

                    break;
                }
                case UnitStatusFXs.HpConnection:
                {
                    if (isShown && !_hangingFxObject.ContainsKey(status))
                    {
                        // Apply fx and save object to dict for future use
                        StartCoroutine(ShowGameObjectFx(GameResourceFx.HpConnectionFx, isLooped: true,
                            onInitialized: (objectFx) => { _hangingFxObject.Add(status, objectFx); }));
                    }
                    else if (!isShown)
                    {
                        // DestroyInGame hanging fx
                        if (!_hangingFxObject.ContainsKey(status)) return;
                        Destroy(_hangingFxObject[status]);
                    }

                    break;
                }
                case UnitStatusFXs.Confused:
                    if (isShown && !_hangingFxObject.ContainsKey(status))
                    {
                        // Apply fx and save object to dict for future use
                        StartCoroutine(ShowGameObjectFx(GameResourceFx.ConfusingFx, isLooped: true,
                            onInitialized: (objectFx) => { _hangingFxObject.Add(status, objectFx); },
                            offsetY: UnitConfig.unitInfo.height * 1.5f));
                    }
                    else if (!isShown)
                    {
                        // DestroyInGame hanging fx
                        if (!_hangingFxObject.ContainsKey(status)) return;
                        Destroy(_hangingFxObject[status]);
                    }

                    break;
                case UnitStatusFXs.Staggered:
                    ToggleStatusFxSpine(StatusEffectAssetType.Staggered, isShown);
                    break;
                case UnitStatusFXs.Isolation:
                {
                    if (isShown && !_hangingFxObject.ContainsKey(status))
                    {
                        // Apply fx and save object to dict for future use
                        StartCoroutine(ShowGameObjectFx(GameResourceFx.IsolationFx, isLooped: true,
                            onInitialized: (objectFx) => { _hangingFxObject.Add(status, objectFx); }));
                    }
                    else if (!isShown)
                    {
                        // DestroyInGame hanging fx
                        if (!_hangingFxObject.ContainsKey(status)) return;
                        Destroy(_hangingFxObject[status]);
                    }

                    break;
                }
                case UnitStatusFXs.Invincible:
                    if (isShown && !_hangingFxObject.ContainsKey(status))
                    {
                        // Apply fx and save object to dict for future use
                        StartCoroutine(ShowGameObjectFx(GameResourceFx.shieldEffectPrefab, isLooped: true,
                            onInitialized: (objectFx) => { _hangingFxObject.Add(status, objectFx); }));
                    }
                    else if (!isShown)
                    {
                        // DestroyInGame hanging fx
                        if (!_hangingFxObject.ContainsKey(status)) return;
                        Destroy(_hangingFxObject[status]);
                    }

                    break;
                case UnitStatusFXs.Sleep:
                    ToggleStatusFxSpine(StatusEffectAssetType.Sleep, isShown);
                    break;
            }

            if (!isShown) _hangingFxObject.ForceRemove(status);
        }

        private IEnumerator ShowBattleAction(IEnumerator onComplete = null,
            AttackActionType attackActionType = AttackActionType.Normal)
        {
            game01.LogUnitBattle(UniqueId, new List<string>(), (int)attackActionType, null);
            // yield return game01.PlayVideoBattle(this, null, attackIndex: (int) attackActionType, null);

            yield return this.ToggleBattleAction(null, (int)attackActionType, null);
            yield return game01.Helper.Delay(0.07f);
            
            if (onComplete != null)
            {
                yield return onComplete;
            }

            // Turn off cell highlighter
            game01?.PostVideoBattle();
        }

        public IEnumerator ToggleBattleAction(List<BattleUnit> targets, int attackIndex, RSCheckDamageDie damageData)
        {
            if (GameConfig.ShouldSkipVisual)
                yield break;
            
            if (this.IsSubUnit)
            {
                if (firstActionBattle.ContainsKey(this.UnitConfig.unitInfo.id))
                {
                    yield return SetSubUnitAction(firstActionBattle[this.UnitConfig.unitInfo.id]);
                }
                yield break;
            }
            Debug.Log("ToggleBattleAction:" + UnitConfig.unitInfo.id);
            yield return HandleToggleBattleAction(targets, attackIndex,damageData);
          
            
        }
        /// <summary>
        /// Handle các trường hợp đặc biệt để thi triển process animation HOẶC  PlayVideoBattle
        /// <param name="targets"></param>
        /// <param name="attackIndex"></param>
        /// <param name="damageData"></param>
        /// <returns></returns>
        public IEnumerator HandleToggleBattleAction(List<BattleUnit> targets, int attackIndex, RSCheckDamageDie damageData)
        {
            #region Handle process hoạt ảnh các skill unit 
            if (game01?.Helper.config.EXCEPTION_SKILL.Any(pair => pair.UnitID == UnitConfig.unitInfo.id && pair.AttackIndex == attackIndex)==true)
            {
                yield return PreProcess(targets);
               
                var skillData = GetSkillDataSafe(attackIndex);
              
                if (skillData != null && skillData.active)
                {
                    CleanUpSkillFx(false);
                }
                
                yield return new WaitForSeconds(0.1f);
                yield return PostProcess();
                var keyValuePair = (UnitConfig.unitInfo.id, attackIndex);
                Logger.Info("HandleExceptionSkill :", $"{"In Process"+UnitConfig.unitInfo.id+"/"+ attackIndex}" );
                yield return HandleCaseUnitSkillException(keyValuePair,attackIndex);
                yield break;
            }

            #endregion
            
            yield return game01.PlayVideoBattle(this, targets, attackIndex, damageData);
        }

        public IEnumerator  HandleCaseUnitSkillException((string UnitID, int AttackIndex) keyValuePair, int attackIndex)
        {
                SfxClips audioClip;
                switch (keyValuePair)
                {
                    case ("U-76", 4): 
                    {
                        string sortingLayer = GetLayerNameCell(CurrentCell);
                        Vector2 localPositionOffset = new Vector2(-0.04f, 1.23f);
                        GameObject objectEffect = null;
                        yield return SpawnBattleEffect(
                            GameBattleEffect.U76_Buff,
                            transform,
                            this.isEnemy,
                            localPositionOffset,
                            sortingLayer,
                            1,
                            (objEffect) =>
                            {
                                if (objEffect != null)
                                {
                                    objectEffect = objEffect;
                                }
                            });
                        SoundManager.Instance.PlaySfx((SfxClips)52, 0.4f);
                        ProcessAttackAnimation(true, attackIndex);
                        if(objectEffect!=null)Destroy(objectEffect,2.3f);
                        break;
                    } //bạch tuột buff
                    case ("U-76", 3): 
                    {
                        string sortingLayer = GetLayerNameCell(CurrentCell);
                        Vector2 localPositionOffset = new Vector2(-0.26f, 1.66f);
                        GameObject objectEffect = null;
                        yield return SpawnBattleEffect(
                            GameBattleEffect.U76_Skill3,
                            transform,
                            this.isEnemy,
                            localPositionOffset,
                            sortingLayer,
                            1,
                            (objEffect) =>
                            {
                                if (objEffect != null)
                                {
                                    objectEffect = objEffect;
                                }
                            });
                      
                        ProcessAttackAnimation(true, attackIndex);
                        
                        SoundManager.Instance.PlaySfx((SfxClips)28 ,0.1f);
                        SoundManager.Instance.PlaySfx((SfxClips)28 ,0.3f);
                        SoundManager.Instance.PlaySfx((SfxClips)28 ,0.6f);
                        SoundManager.Instance.PlaySfx((SfxClips)28 ,0.9f);
                        
                        yield return new WaitForSeconds(0.4f);
                        StartCoroutine(game01.ShakeCamera(0.8f, withStoneRain: false, maxAmplitude: 15));
                        yield return new WaitForSeconds(0.7f);
                        if(objectEffect!=null)Destroy(objectEffect,2.3f);
                        break;
                    } //bạch tuột chết 
                    case ("U-68", 4): // ông già
                    {
                        string sortingLayer = GetLayerNameCell(CurrentCell);
                        Vector2 localPositionOffset = new Vector2(-1.136f, 1.138f);
                        GameObject objectEffect = null;
                        yield return SpawnBattleEffect(
                            GameBattleEffect.U68_Buff,
                            transform,
                            this.isEnemy,
                            localPositionOffset,
                            sortingLayer,
                            0,
                            (objEffect) =>
                            {
                                if (objEffect != null)
                                {
                                    objectEffect = objEffect;
                                }
                            });
                        SoundManager.Instance.PlaySfx((SfxClips)52, 0.4f);
                        ProcessAttackAnimation(true, attackIndex);
                      
                        if(objectEffect!=null)Destroy(objectEffect,2.3f);
                        break;
                    }
                    case ("U-76", 2):
                    {
                        string sortingLayer = GetLayerNameCell(CurrentCell);
                        Vector2 localPositionOffset = new Vector2(-0.02f, 1.03f);
                        GameObject objectEffect = null;
                        SoundManager.Instance.PlaySfx((SfxClips)64, 1.1f);
                        StartCoroutine(IE_ProcessAttackAnimation(true, attackIndex,preDelay:0f));
                        
                        yield return SpawnBattleEffect(
                            GameBattleEffect.U76_Buff,
                            transform,
                            this.isEnemy,
                            localPositionOffset,
                            sortingLayer,
                            1,
                            (objEffect) =>
                            {
                                if (objEffect != null)
                                {
                                    objectEffect = objEffect;
                                }
                            });

                        
                        // Animate and destroy the effect
                        if (objectEffect != null)
                        {
                            StartCoroutine(ProcessAnimateObject(objectEffect,preDelay:1.7f));
                        }
                        yield return new WaitForSeconds(0.19f);
                        break;
                    }
                    case ("U-79", 2): // nightfall ranger
                    {
                        string sortingLayer = GetLayerNameCell(CurrentCell);
                        Vector2 localPositionOffset = new Vector2(-0.01f, 1.29f);
                        GameObject objectEffect = null;
                        yield return SpawnBattleEffect(
                            GameBattleEffect.U79_Skill2,
                            transform,
                            this.isEnemy,
                            localPositionOffset,
                            sortingLayer,
                            0,
                            (objEffect) =>
                            {
                                if (objEffect != null)
                                {
                                    objectEffect = objEffect;
                                }
                            });
                        SoundManager.Instance.PlaySfx((SfxClips)7, 0.3f);
                        ProcessAttackAnimation(true, attackIndex);
                        
                        // Animate and destroy the effect
                        if (objectEffect != null)
                        {
                            StartCoroutine(ProcessAnimateObject(objectEffect,preDelay:1.5f));
                        }
                        break;
                    }
                    case ("U-72", 2): // 4 tay
                    {
                        string sortingLayer = GetLayerNameCell(CurrentCell);
                        Vector2 localPositionOffset = new Vector2(-0.186f, 1.634f);
                        GameObject objectEffect = null;
                        yield return SpawnBattleEffect(
                            GameBattleEffect.U72_Skill2,
                            transform,
                            this.isEnemy,
                            localPositionOffset,
                            sortingLayer,
                            0,
                            (objEffect) =>
                            {
                                if (objEffect != null)
                                {
                                    objectEffect = objEffect;
                                }
                            });
                        SoundManager.Instance.PlaySfx((SfxClips)52, 0.4f);
                        ProcessAttackAnimation(true, attackIndex);
                        // Animate and destroy the effect
                        if (objectEffect != null)
                        {
                            StartCoroutine(ProcessAnimateObject(objectEffect,preDelay:1f));
                        }
                        break;
                    }
                    case ("U-82", 2):
                    {
                        string sortingLayer = GetLayerNameCell(CurrentCell);
                        Vector2 localPositionOffset = new Vector2(0.02f, 1.24f);
                        GameObject objectEffect = null;
                        yield return SpawnBattleEffect(
                            GameBattleEffect.U82_Skill2,
                            transform,
                            this.isEnemy,
                            localPositionOffset,
                            sortingLayer,
                            0,
                            (objEffect) =>
                            {
                                if (objEffect != null)
                                {
                                    objectEffect = objEffect;
                                }
                            });
                        SoundManager.Instance.PlaySfx((SfxClips)20, 0.4f);
                        ProcessAttackAnimation(true, attackIndex);
                        // Animate and destroy the effect
                        if (objectEffect != null)
                        {
                            StartCoroutine(ProcessAnimateObject(objectEffect,preDelay:0.9f));
                        }
                        break;
                    }
                    case ("U-52", 3):
                    {
                        string sortingLayer = GetLayerNameCell(CurrentCell);
                        Vector2 localPositionOffset = new Vector2(-0.041f, 1.24f);
                        GameObject objectEffect = null;
                        yield return SpawnBattleEffect(
                            GameBattleEffect.U52_Skill3,
                            transform,
                            this.isEnemy,
                            localPositionOffset,
                            sortingLayer,
                            0,
                            (objEffect) =>
                            {
                                if (objEffect != null)
                                {
                                    objectEffect = objEffect;
                                }
                            });
                        SoundManager.Instance.PlaySfx((SfxClips)40, 0.2f);
                        SoundManager.Instance.PlaySfx((SfxClips)43, 0.2f);
                        SoundManager.Instance.PlaySfx((SfxClips)20, 0.2f);
                        ProcessAttackAnimation(true, attackIndex);
                        // Animate and destroy the effect
                        if (objectEffect != null)
                        {
                            StartCoroutine(ProcessAnimateObject(objectEffect,preDelay:0.9f));
                        }
                        yield return new WaitForSeconds(0.8f);
                        break;
                    } 
                    case ("U-52", 2):
                    {
                        string sortingLayer = GetLayerNameCell(CurrentCell);
                        Vector2 localPositionOffset = new Vector2(0, 1.63f);
                        GameObject objectEffect = null;
                        yield return SpawnBattleEffect(
                            GameBattleEffect.U52_Skill2,
                            transform,
                            this.isEnemy,
                            localPositionOffset,
                            sortingLayer,
                            0,
                            (objEffect) =>
                            {
                                if (objEffect != null)
                                {
                                    objectEffect = objEffect;
                                }
                            });
                        SoundManager.Instance.PlaySfx((SfxClips)11, 0.1f);
                        SoundManager.Instance.PlaySfx((SfxClips)16, 0.5f);
                        ProcessAttackAnimation(true, attackIndex);
                        // Animate and destroy the effect
                        if (objectEffect != null)
                        {
                            StartCoroutine(ProcessAnimateObject(objectEffect,preDelay:1.8f));
                        }
                        yield return new WaitForSeconds(1f);
                        break;
                    }
                    case ("U-05", 1):
                    {
                        string sortingLayer = GetLayerNameCell(CurrentCell);
                        Vector2 localPositionOffset = new Vector2(0.09f, 1.674f);
                        GameObject objectEffect = null;
                        yield return SpawnBattleEffect(
                            GameBattleEffect.U05_Skill1,
                            transform,
                            this.isEnemy,
                            localPositionOffset,
                            sortingLayer,
                            0,
                            (objEffect) =>
                            {
                                if (objEffect != null)
                                {
                                    objectEffect = objEffect;
                                }
                            });
                        SoundManager.Instance.PlaySfx((SfxClips)52, 0.1f);
                        ProcessAttackAnimation(true, attackIndex);
                        // Animate and destroy the effect
                        if (objectEffect != null)
                        {
                            StartCoroutine(ProcessAnimateObject(objectEffect,preDelay:1.5f));
                        }
                        yield return new WaitForSeconds(1f);
                        break;
                    }
                    case ("U-18", 1):
                    {
                        string sortingLayer = GetLayerNameCell(CurrentCell);
                        Vector2 localPositionOffset = new Vector2(0f, 0f);
                        GameObject objectEffect = null;
                        yield return SpawnBattleEffect(
                            GameBattleEffect.U18_Skill1,
                            transform,
                            this.isEnemy,
                            localPositionOffset,
                            sortingLayer,
                            0,
                            (objEffect) =>
                            {
                                if (objEffect != null)
                                {
                                    objectEffect = objEffect;
                                }
                            });
                        SoundManager.Instance.PlaySfx((SfxClips)40, 0.1f);
                        SoundManager.Instance.PlaySfx((SfxClips)40, 0.45f);
                        ProcessAttackAnimation(true, attackIndex);
                        // Animate and destroy the effect
                        if (objectEffect != null)
                        {
                            StartCoroutine(ProcessAnimateObject(objectEffect,preDelay:2f));
                        }
                        yield return new WaitForSeconds(2.5f);
                        break;
                    }
                    case ("U-18", 2):
                    {
                        string sortingLayer = GetLayerNameCell(CurrentCell);
                        Vector2 localPositionOffset = new Vector2(0f, 0.639f);
                        GameObject objectEffect = null;
                        yield return SpawnBattleEffect(
                            GameBattleEffect.U18_Skill2,
                            transform,
                            this.isEnemy,
                            localPositionOffset,
                            sortingLayer,
                            0,
                            (objEffect) =>
                            {
                                if (objEffect != null)
                                {
                                    objectEffect = objEffect;
                                }
                            });
                        SoundManager.Instance.PlaySfx((SfxClips)40, 0.1f);
                        SoundManager.Instance.PlaySfx((SfxClips)40, 0.4f);
                        SoundManager.Instance.PlaySfx((SfxClips)40, 0.7f);
                        SoundManager.Instance.PlaySfx((SfxClips)40, 1f);
                        SoundManager.Instance.PlaySfx((SfxClips)40, 1.3f);
                        ProcessAttackAnimation(true, attackIndex);
                        // Animate and destroy the effect
                        if (objectEffect != null)
                        {
                            StartCoroutine(ProcessAnimateObject(objectEffect,preDelay:2f));
                        }
                        yield return new WaitForSeconds(1.9f);
                        break;
                    }
                    case ("U-51", 1):
                    {
                        string sortingLayer = GetLayerNameCell(CurrentCell);
                        Vector2 localPositionOffset = new Vector2(0f, 0.5f);
                        GameObject objectEffect = null;
                        yield return SpawnBattleEffect(
                            GameBattleEffect.U51_Skill1,
                            transform,
                            this.isEnemy,
                            localPositionOffset,
                            sortingLayer,
                            0,
                            (objEffect) =>
                            {
                                if (objEffect != null)
                                {
                                    objectEffect = objEffect;
                                }
                            });
                        SoundManager.Instance.PlaySfx((SfxClips)45, 0.25f);
                        ProcessAttackAnimation(true, attackIndex);
                        // Animate and destroy the effect
                        if (objectEffect != null)
                        {
                            StartCoroutine(ProcessAnimateObject(objectEffect,preDelay:2f));
                        }
                        yield return new WaitForSeconds(1.8f);
                        break;
                    } //cần rechkec skill
                    case ("U-51", 2):
                    {
                        string sortingLayer = GetLayerNameCell(CurrentCell);
                        Vector2 localPositionOffset = new Vector2(-0.17f, 1.5f);
                        GameObject objectEffect = null;
                        yield return SpawnBattleEffect(
                            GameBattleEffect.U72_Skill2,
                            transform,
                            this.isEnemy,
                            localPositionOffset,
                            sortingLayer,
                            0,
                            (objEffect) =>
                            {
                                if (objEffect != null)
                                {
                                    objectEffect = objEffect;
                                }
                            });
                        SoundManager.Instance.PlaySfx((SfxClips)27, 1f);
                        ProcessAttackAnimation(true, attackIndex);
                        // Animate and destroy the effect
                        if (objectEffect != null)
                        {
                            StartCoroutine(ProcessAnimateObject(objectEffect,preDelay:1.5f));
                        }
                        yield return new WaitForSeconds(1.5f);
                        break;
                    } 
                    case ("U-71", 1):
                    {
                        string sortingLayer = GetLayerNameCell(CurrentCell);
                        Vector2 localPositionOffset = new Vector2(-0.546f, 1.735f);
                        GameObject objectEffect = null;
                        yield return SpawnBattleEffect(
                            GameBattleEffect.U71_Buff,
                            transform,
                            this.isEnemy,
                            localPositionOffset,
                            sortingLayer,
                            0,
                            (objEffect) =>
                            {
                                if (objEffect != null)
                                {
                                    objectEffect = objEffect;
                                }
                            });
                        SoundManager.Instance.PlaySfx((SfxClips)52, 0f);
                        SoundManager.Instance.PlaySfx((SfxClips)20, 0.3f);
                        ProcessAttackAnimation(true, 4);
                        // Animate and destroy the effect
                        if (objectEffect != null)
                        {
                            StartCoroutine(ProcessAnimateObject(objectEffect,preDelay:1.5f));
                        }
                        yield return new WaitForSeconds(0.15f);
                        break;
                    }
                    case ("U-71", 2):
                    {
                        string sortingLayer = GetLayerNameCell(CurrentCell);
                        Vector2 localPositionOffset = new Vector2(0f, 0.87f);
                        GameObject objectEffect = null;
                        yield return SpawnBattleEffect(
                            GameBattleEffect.U72_U71_Skill2,
                            transform,
                            this.isEnemy,
                            localPositionOffset,
                            sortingLayer,
                            0,
                            (objEffect) =>
                            {
                                if (objEffect != null)
                                {
                                    objectEffect = objEffect;
                                }
                            });
                        SoundManager.Instance.PlaySfx((SfxClips)52, 0f);
                        SoundManager.Instance.PlaySfx((SfxClips)20, 0.3f);
                        ProcessAttackAnimation(true, attackIndex);
                        // Animate and destroy the effect
                        if (objectEffect != null)
                        {
                            StartCoroutine(ProcessAnimateObject(objectEffect,preDelay:1.5f));
                        }
                        yield return new WaitForSeconds(0.8f);
                        break;
                    }
                    case ("U-81", 3):
                    {
                        string sortingLayer = GetLayerNameCell(CurrentCell);
                        Vector2 localPositionOffset = new Vector2(0f, 0.8f);
                        GameObject objectEffect = null;
                        yield return SpawnBattleEffect(
                            GameBattleEffect.U81_Skill3,
                            transform,
                            this.isEnemy,
                            localPositionOffset,
                            sortingLayer,
                            0,
                            (objEffect) =>
                            {
                                if (objEffect != null)
                                {
                                    objectEffect = objEffect;
                                }
                            });
                        SoundManager.Instance.PlaySfx((SfxClips)40, 0.85f);
                        SoundManager.Instance.PlaySfx((SfxClips)30, 0f);
                        ProcessAttackAnimation(true, attackIndex);
                        // Animate and destroy the effect
                        if (objectEffect != null)
                        {
                            StartCoroutine(ProcessAnimateObject(objectEffect,preDelay:1.5f));
                        }
                        yield return new WaitForSeconds(0.8f);
                        break;
                    }
                    case ("U-86", 2):
                    {
                        string sortingLayer = GetLayerNameCell(CurrentCell);
                        Vector2 localPositionOffset = new Vector2(-0.21f, 1.27f);
                        GameObject objectEffect = null;
                        yield return SpawnBattleEffect(
                            GameBattleEffect.U86_Skill2,
                            transform,
                            this.isEnemy,
                            localPositionOffset,
                            sortingLayer,
                            0,
                            (objEffect) =>
                            {
                                if (objEffect != null)
                                {
                                    objectEffect = objEffect;
                                }
                            });
                        SoundManager.Instance.PlaySfx((SfxClips)66, 0.2f);
                        ProcessAttackAnimation(true, attackIndex);
                        // Animate and destroy the effect
                        if (objectEffect != null)
                        {
                            StartCoroutine(ProcessAnimateObject(objectEffect,preDelay:1.5f));
                        }
                        yield return new WaitForSeconds(0.8f);
                        break;
                    }
                    case ("U-47", 3):
                    {
                        string sortingLayer = GetLayerNameCell(CurrentCell);
                        Vector2 localPositionOffset = new Vector2(-1.237f, 1.45f);
                        GameObject objectEffect = null;
                        yield return SpawnBattleEffect(
                            GameBattleEffect.U47_Skill3,
                            transform,
                            this.isEnemy,
                            localPositionOffset,
                            sortingLayer,
                            0,
                            (objEffect) =>
                            {
                                if (objEffect != null)
                                {
                                    objectEffect = objEffect;
                                }
                            });
                        SoundManager.Instance.PlaySfx((SfxClips)27, 0f);
                        ProcessAttackAnimation(true, attackIndex);
                        // Animate and destroy the effect
                        if (objectEffect != null)
                        {
                            StartCoroutine(ProcessAnimateObject(objectEffect,preDelay:1.5f));
                        }
                        yield return new WaitForSeconds(0.8f);
                        break;
                    }
                    case ("U-73", 3):
                    {
                        string sortingLayer = GetLayerNameCell(CurrentCell);
                        Vector2 localPositionOffset = new Vector2(0f, 0.559f);
                        GameObject objectEffect = null;
                        yield return SpawnBattleEffect(
                            GameBattleEffect.U73_Skill3,
                            transform,
                            this.isEnemy,
                            localPositionOffset,
                            sortingLayer,
                            0,
                            (objEffect) =>
                            {
                                if (objEffect != null)
                                {
                                    objectEffect = objEffect;
                                }
                            });
                        SoundManager.Instance.PlaySfx((SfxClips)20, 0.2f);
                        SoundManager.Instance.PlaySfx((SfxClips)20, 0.7f);
                        SoundManager.Instance.PlaySfx((SfxClips)20, 1.2f);
                        SoundManager.Instance.PlaySfx((SfxClips)20, 1.7f);
                        ProcessAttackAnimation(true, attackIndex);
                        // Animate and destroy the effect
                        if (objectEffect != null)
                        {
                            StartCoroutine(ProcessAnimateObject(objectEffect,preDelay:1.5f));
                        }
                        yield return new WaitForSeconds(0.8f);
                        break;
                    }
                    case ("U-74", 3): 
                    {
                        string sortingLayer = GetLayerNameCell(CurrentCell);
                        Vector2 localPositionOffset = new Vector2(0f, 0.8f);
                        GameObject objectEffect = null;
                        yield return SpawnBattleEffect(
                            GameBattleEffect.U74_Skill3,
                            transform,
                            this.isEnemy,
                            localPositionOffset,
                            sortingLayer,
                            0,
                            (objEffect) =>
                            {
                                if (objEffect != null)
                                {
                                    objectEffect = objEffect;
                                }
                            });
                        SoundManager.Instance.PlaySfx((SfxClips)64, 0.4f);
                        SoundManager.Instance.PlaySfx((SfxClips)29, 1.1f);
                        SoundManager.Instance.PlaySfx((SfxClips)30, 0.4f);
                        ProcessAttackAnimation(true, attackIndex);
                        // Animate and destroy the effect
                        if (objectEffect != null)
                        {
                            StartCoroutine(ProcessAnimateObject(objectEffect,preDelay:1.5f));
                        }
                        yield return new WaitForSeconds(0.8f);
                        break;
                    }
                    case ("U-83", 3):
                    {
                        string sortingLayer = GetLayerNameCell(CurrentCell);
                        Vector2 localPositionOffset = new Vector2(-2f, 1.5f);
                        GameObject objectEffect = null;
                        yield return SpawnBattleEffect(
                            GameBattleEffect.U83_Skill3,
                            transform,
                            this.isEnemy,
                            localPositionOffset,
                            sortingLayer,
                            0,
                            (objEffect) =>
                            {
                                if (objEffect != null)
                                {
                                    objectEffect = objEffect;
                                }
                            });
                        SoundManager.Instance.PlaySfx((SfxClips)52, 0.1f);
                        ProcessAttackAnimation(true, attackIndex);
                        // Animate and destroy the effect
                        if (objectEffect != null)
                        {
                            StartCoroutine(ProcessAnimateObject(objectEffect,preDelay:1.5f));
                        }
                        yield return new WaitForSeconds(0.8f);
                        break;
                    }
                    case ("U-84", 3):
                    {
                        string sortingLayer = GetLayerNameCell(CurrentCell);
                        Vector2 localPositionOffset = new Vector2(0f, 1.25f);
                        GameObject objectEffect = null;
                        yield return SpawnBattleEffect(
                            GameBattleEffect.U84_Skill3,
                            transform,
                            this.isEnemy,
                            localPositionOffset,
                            sortingLayer,
                            0,
                            (objEffect) =>
                            {
                                if (objEffect != null)
                                {
                                    objectEffect = objEffect;
                                }
                            });
                        SoundManager.Instance.PlaySfx((SfxClips)52, 0.1f);
                        ProcessAttackAnimation(true, attackIndex);
                        // Animate and destroy the effect
                        if (objectEffect != null)
                        {
                            StartCoroutine(ProcessAnimateObject(objectEffect,preDelay:1.5f));
                        }
                        yield return new WaitForSeconds(0.8f);
                        break;
                    }
                    default:
                    Debug.LogError($"No matching logic for UnitID: {UnitConfig.unitInfo.id}, AttackIndex: {attackIndex}");
                    break;
                }
        }
        private IEnumerator ProcessAnimateObject(GameObject objectEffect,float fromOpacity=1f,float endOpacity=0f,float duration=0.5f,float destroyTimer=1f,float preDelay=1f)
        {
            yield return new WaitForSeconds(preDelay);
            yield return  Common.AnimateOpacityObject(objectEffect, fromOpacity, endOpacity, duration);
            Destroy(objectEffect, destroyTimer);
        }

        private IEnumerator SpawnBattleEffect(
            GameBattleEffect effectType,
            Transform parentTransform,
            bool isEnemy,
            Vector2 localPositionOffset,
            string sortingLayer,
            int sortingOrder,
            Action<GameObject> onComplete)
        {
            // Retrieve the prefab asynchronously
            GameObject prefabObj = null;
            yield return Common.Run<GameObject>(GameResources.Instance.RetrieveGameBattleEffect(effectType), (output) => prefabObj = output);

            if (prefabObj == null)
            {
                Debug.LogError($"Failed to retrieve battle effect: {effectType}");
                onComplete?.Invoke(null); // Invoke callback with null
                yield break;
            }

            Debug.Log("RetrieveGameBattleEffect: " + prefabObj.name);

            // Duplicate the object and configure its properties
            var objEffect = Common.duplicateObject(prefabObj);

            if (objEffect == null)
            {
                Debug.LogError("Failed to duplicate prefab object.");
                onComplete?.Invoke(null); 
                yield break;
            }

            Common.setSortingLayerOffset(objEffect, sortingLayer, sortingOrder);
            objEffect.transform.SetParent(parentTransform);

            // Rotate if the object belongs to an enemy
            if (isEnemy)
            {
                objEffect.transform.rotation = Quaternion.Euler(0, 180.0f, 0.0f);
            }

            // Set local position with offset
            objEffect.transform.localPosition = localPositionOffset;

            // Invoke callback with the created object
            onComplete?.Invoke(objEffect);
        }

        public IEnumerator ToggleBattleAction(List<BattleUnit> targets)
        {
            // Clean up arrows (indicators)
            this.ToggleForAction(true, false);
            foreach (var u in targets)
            {
                u.ToggleForAction(false, false);
            }

            if (this.IsSubUnit)
            {
                if (secondActionBattle.ContainsKey(this.UnitConfig.unitInfo.id))
                {
                    yield return SetSubUnitAction(secondActionBattle[this.UnitConfig.unitInfo.id]);
                }
                yield return SetSubUnitAction(UnitActionFx.Idle);
                yield break;
            }

            game01.PostVideoBattle();
        }

        public IEnumerator ShowGameObjectFx(GameResourceFx gameResourceFx,
            float waitDelay = 2.0f,
            float offsetY = 0,
            float offsetX = 0,
            Vector3? scale = null,
            string layerName = null,
            string sortingOrder = null,
            bool isLooped = false,
            Action<GameObject> onInitialized = null,
            Action<GameObject> onAfterSpawn = null,
            float fadeInDuration = 0.2f,
            float fadeOutDuration = 0.2f,
            bool shouldFlip = true)
        {
            var obj = GameResources.Instance.GetFxPrefab(gameResourceFx);

            if (obj is null)
            {
                yield return Common.Run<GameObject>( GameResources.Instance.RetrieveFxPrefab(gameResourceFx) , (output) => obj = output);
            }

            yield return ShowGameObjectFx(obj, waitDelay, offsetY, offsetX, scale, layerName, sortingOrder, isLooped, onInitialized,onAfterSpawn, fadeInDuration, fadeOutDuration, shouldFlip);
        }
        public IEnumerator ShowGameObjectFx(
            GameObject obj,
            float waitDelay = 2.0f,
            float offsetY = 0,
            float offsetX = 0,
            Vector3? scale = null,
            string layerName = null,
            string sortingOrder = null,
            bool isLooped = false,
            Action<GameObject> onInitialized = null,
            Action<GameObject> onafterSpawn = null,
            float fadeInDuration = 0.2f,
            float fadeOutDuration = 0.2f,
            bool shouldFlip = true)
        {
            var finalScale = (scale ?? new Vector3(1, 1, 1));
            if (shouldFlip) finalScale.x *= isEnemy ? 1 : -1;
            yield return Common.initEffectObject(
                obj,
                this.transform,
                delayDestroy: waitDelay,
                layerName: layerName ?? this.layerName,
                sortingOrder: sortingOrder,
                scale: finalScale,
                isLooped: isLooped,
                offsetX: offsetX,
                offsetY: offsetY,
                onInitialized: onInitialized, // Only run if looped, 
                onAfterSpawn: onafterSpawn,
                fadeInDuration: fadeInDuration,
                fadeOutDuration: fadeOutDuration
            );

            // obj.SetActive(true);
            // yield return game01.Helper.Delay(waitDelay);
            // obj.SetActive(false);
        }

        public IEnumerator ProcessDyingAnimation(bool forceProcessAnimate=true)
        {
            if (forceProcessAnimate)
            {
                switch (UnitConfig.unitInfo.id)
                {
                    case "U-76":
                        ProcessAttackAnimation(true, 3);
                        var keyValuePair = ("U-76", 3);
                        yield return HandleCaseUnitSkillException(keyValuePair, 3);
                        yield return game01.Helper.Delay(1f);
                        break;

                    // Bạn có thể thêm các case khác nếu cần
                    default:
                        // Xử lý trường hợp mặc định nếu cần
                        break;
                }
            }

           
            yield return game01.Helper.Delay(0.15f);
            SoundManager.Instance.PlaySfx(SfxClips.UnitDead);
            StartCoroutine(Common.initEffectSpine(GameResources.Instance.lightEffectDataAsset, transform,
                scale: new Vector3(0.13f, 0.13f, 0.13f)));
            yield return ToggleFadingAnimation(true, duration: 0.3f);

            var turtleEffect = GameResources.Instance.GetFxPrefab(GameResourceFx.turtleEffect);
            turtleEffect?.SetActive(false);
   
        }



        // private IEnumerator FixSpineColorAfterDead()
        // {
        //     yield return game01.Helper.Delay(0.6f);
        //     ResetSpineColor();
        // }

        public void ResetSpineColor()
        {
            if (_baseSA == null) return;
            _baseSA.setMaterialFloat("_FillAlpha", 0);
            _baseSA.setMaterialColor("_FillColor", Color.white, false);
        }

        public void Toggle(bool isShown, float duration = 0.3f)
        {
            if (isShown)
            {
                SetSpineColor(Color.white, 0);
                StartCoroutine(
                    Common.initEffectSpine(GameResources.Instance.lightEffectDataAsset, transform, new Vector3(0.13f, 0.13f, 0.13f)));
                // StartCoroutine(ToggleFadingAnimation(true, duration: duration));
                StartCoroutine(Common.AnimateOpacityObject(this.gameObject, 0, 1, duration));
                return;
            }

            StartCoroutine(Common.AnimateOpacityObject(this.gameObject, 1, 0, duration));
        }

        public void ProcessAttackAnimation(bool backToIdle = true, int attackIndex = 0)
        {
            if (_baseSA == null) return;
            string animationName = null;
            switch ((AttackActionType)attackIndex)
            {
                case (AttackActionType.Skill1):
                    animationName = "attack1";
                    break;
                case (AttackActionType.Skill2):
                    animationName = "attack2";
                    break;
                case (AttackActionType.Skill3):
                    animationName = "attack3";
                    break;
                case (AttackActionType.Buff):
                    animationName = "buff";
                    break;
                default:
                    animationName = "attack";
                    break;
            }

            _baseSA.SetAnimation(animationName, false);
            if (backToIdle) _baseSA.addAnimation("idle", true);
        }

        public void LogProcessUnitAninmation(bool backToIdle = true, int attackIndex = 0, bool shouldRelay=true)
        {
            ProcessAttackAnimation(backToIdle,attackIndex);
            if(shouldRelay) game01?.LogUnitAnimation(this.UniqueId,attackIndex);
        }

        public IEnumerator IE_ProcessAttackAnimation(bool backToIdle = true, int attackIndex = 0, float preDelay = 0f)
        {
            yield return new WaitForSeconds(preDelay);
            ProcessAttackAnimation(backToIdle,attackIndex);
        }

        public void ProcessSkillFx(
            string cardId = null,
            bool failed = true,
            bool shouldRelay = false)
        {
            if (shouldRelay) game01.LogUnitApplySkillRuneFx(this.UniqueId, cardId, failed);
            if (string.IsNullOrEmpty(cardId))
            {
                UnitAttackAction = UnitAttackAction.DefaultAction;
               CleanUpSkillFx(shouldRelay);
                return;
            }

            UnitAttackAction = cardId switch
            {
                "UC-07" => UnitAttackAction.RuneAction2,
                "UC-09" => UnitAttackAction.RuneAction3,
                "UC-05" => UnitAttackAction.RuneAction1,
                _ => UnitAttackAction.DefaultAction
            };

            if (UnitAttackAction != UnitAttackAction.DefaultAction && failed)
            {
                StartCoroutine(ShowText("FAIL RUNE", Color.red));
                // Reset unit attack action
                ApplyingUnitShard = null;
                UnitAttackAction = UnitAttackAction.DefaultAction;
                return;
            }

            GameObject skillFxGO = null;
            switch (UnitAttackAction)
            {
                case UnitAttackAction.RuneAction1:
                    skillFxGO = GameResources.Instance.GetFxPrefab(GameResourceFx.skillEffect1Prefab);
                    break;
                case UnitAttackAction.RuneAction2:
                    skillFxGO = GameResources.Instance.GetFxPrefab(GameResourceFx.skillEffect2Prefab);
                    break;
                case UnitAttackAction.RuneAction3:
                    skillFxGO = GameResources.Instance.GetFxPrefab(GameResourceFx.skillEffect3Prefab);
                    break;
                default:
                    return;
            }

            if (_skillEffectObject is not null)
            {
                Destroy(_skillEffectObject);
                _skillEffectObject = null;
            }

            if (skillFxGO == null) return;
            _skillEffectObject = Common.duplicateObject(skillFxGO, parent: transform);
        
            // Flip the fx if needed
            _skillEffectObject.transform.localScale = new Vector3(
                isEnemy ? 1 : -1,
                1, 1
            );
            Common.SetSortingLayer(_skillEffectObject, layerName);
        }

        private void ToggleStatusFxSpine(
            StatusEffectAssetType type,
            bool isShown = true,
            string animationName = null,
            bool shouldLoop = true)
        {
            switch (isShown)
            {
                case false when _hangingFxSA.ContainsKey(type):
                    foreach (var animator in _hangingFxSA[type])
                    {
                        animator.Destroy();
                    }

                    _hangingFxSA.Remove(type);
                    break;
                case true when !(_hangingFxSA.GetValueOrDefault(type)?.Any() ?? false):
                {
                    var skeletonDA = GameResources.Instance.statusEffectDataAssets[(int)type];
                    var animator = new SpineAnimator(skeletonDA, this.transform);
                    animator.setupDefault(shouldLoop, animationName);
                    StartCoroutine(Common.AnimateOpacityObject(animator.skeletonAnimation.gameObject, 0, 1, 0.3f));
                    animator.SetLayerSortingOrder(layerName.Replace("Unit", "Rune"), 2);

                    if (!_hangingFxSA.ContainsKey(type))
                    {
                        _hangingFxSA.Add(type, new List<SpineAnimator>() { animator });
                    }
                    else
                    {
                        _hangingFxSA[type].Add(animator);
                    }

                    break;
                }
            }
        }

        public string GetLayerNameCell(BattleCell currentCell)
        {
            // Kiểm tra xem cột hiện tại là chẵn hay lẻ
            bool isOddColumn = currentCell.location.X % 2 == 0;

            // Xác định tên lớp dựa trên điều kiện
            return isOddColumn switch
            {
                true when currentCell.location.Y == 1 => "UnitT2",
                true when currentCell.location.Y == -1 => "UnitB2",
                false when currentCell.location.Y == 0 => "UnitT1",
                _ => !isOddColumn && currentCell.location.Y == -1 ? "UnitB1" : "Unit"
            };
        }

        public void ShowSlowFx()
        {
            StartCoroutine(ShowGameObjectFx(GameResourceFx.slowEffectPrefab));
        }

        public IEnumerator ShowBlockFx()
        {
            StartCoroutine(Common.delayCoroutine(0.2f, () =>
            {
                SoundManager.Instance.PlaySfx(SfxClips.Healing);

            }));
            StartCoroutine(ShowGameObjectFx(GameResourceFx.BuffShieldFx, 1.2f));
            // yield return game01.Helper.Delay(0.5f);
            yield return null;
        }
    }
}
