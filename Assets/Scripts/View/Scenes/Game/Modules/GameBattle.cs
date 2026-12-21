using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using NaughtyAttributes;
using Newtonsoft.Json;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

namespace Game
{
    public enum GameBattleEffect
    {
        M02_Attack = 0,
        M05_Attack = 1,
        SkillEffect = 6,
        M28_Attack = 15,
        M11_M29_Attack = 16,
        M30_Attack = 17,
        M10_Attack = 18,
        M01_T1234_Attack = 19,
        M07_Attack = 20,
        M04_Attack = 21,
        M06_Attack = 22,
        M03_Attack = 23,
        M08_Attack = 24,
        U19_Attack = 25,
        U19_Skill2 = 26,
        U19_Skill3 = 27,
        U50_Attack = 28,
        U50_Skill2 = 29,
        U50_Skill3 = 30,
        U06_Attack = 32,
        U06_Skill2 = 33,
        U06_Skill3 = 34,
        U47_U01_Skill2 = 35,
        U47_U01_Skill3 = 36,
        U17_Attack = 37,
        U17_Skill2 = 38,
        U17_Skill3 = 39,
        U03_Skill2 = 40,
        U03_Skill3 = 41,
        U11_Attack = 42,
        U11_Skill2 = 43,
        U11_Skill3 = 44,
        U12_Attack = 45,
        U12_Skill2 = 46,
        U12_Skill3 = 47,
        U02_Skill2 = 48,
        U02_Skill3 = 49,
        U56_Skill2 = 51,
        U56_Skill3 = 53,
        U56_Attack = 54,
        U67_Skill2 = 55,
        U67_Skill3 = 57,
        U68_Skill3 = 59,
        M12_Attack = 60,
        M12_Skill2 = 61,
        M12_Buff = 62,
        U68_Buff = 63,
        M16_Attack = 64,
        M19_Attack = 65,
        M25_Attack = 66,
        M23_Attack = 67,
        M17_Attack = 68,
        M21_Attack = 69,
        M24_Attack = 70,
        M27_Attack = 71,
        M26_Attack = 72,
        M34_Attack = 73,
        M39_Attack = 74,
        M38_Attack = 75,
        M33_Attack = 76,
        M36_Attack = 77,
        U51_Attack = 78,
        U51_Skill1 = 79,
        U69_Attack = 81,
        U69_Skill2 = 82,
        U14_Attack = 84,
        U14_Skill1 = 85,
        U14_Skill2 = 86,
        U14_Skill3 = 87,
        U07_Attack = 88,
        U07_Skill1 = 89,
        U07_Skill2 = 90,
        U07_Skill3 = 91,
        U47_Attack = 92,
        U47_Skill2 = 93,
        U47_Skill3 = 94,
        U18_Attack = 95,
        U18_Skill1 = 96,
        U18_Skill2 = 97,
        U18_Skill3 = 98,
        U52_Skill2 = 100,
        U52_Skill3 = 101,
        U05_Skill1 = 102,
        U05_Attack = 103,
        M52_Attack = 104,
        M53_Attack = 106,
        M58_Attack = 107,
        M54_Attack = 108,
        M42_Attack = 109,
        M43_Attack = 110,
        M59_Attack = 111,
        M44_Attack = 112,
        M48_Attack = 113,
        M51_Attack = 114,
        M57_Attack = 115,
        U74_Attack = 116,
        U74_Skill3 = 117,
        U73_Attack = 118,
        U73_Skill3 = 119,
        U77_Attack = 120,
        U77_Skill3 = 121,
        U71_Attack = 123,
        U70_Attack = 124,
        U70_Skill3 = 125,
        U81_Attack = 126,
        U81_Skill3 = 128,
        U79_Attack = 129,
        U83_Attack = 130,
        U87_Attack = 131,
        U84_Attack = 132,
        U72_Skill2 = 133,
        U80_Attack = 134,
        U72_U71_Skill2 = 136,
        U82_Attack = 137,
        U82_Skill2 = 138,
        U83_Skill3 = 139,
        U75_Attack = 140,
        U75_Skill3 = 141,
        U79_Skill2 = 142,
        M01_U88_Skill1 = 143,
        U76_Buff = 144,
        U76_Attack = 145,
        U76_Skill2 = 146,
        U76_Skill3 = 147,
        U86_Attack = 148,
        U86_Skill2 = 149,
        U86_Skill3 = 150,
        U91_U90_Attack = 151,
        U91_Skill1 = 152,
        U91_Skill3 = 153,
        U90_Skill1 = 154,
        U89_Skill2 = 155,
        U87_Skill2 = 156,
        U87_Skill3 = 157,
        U80_Skill3 = 158,
        U84_Skill3 = 159,
        U89_Skill3 =160,
        U78_Skill3 =161,
        U71_Buff=162
    }

    public class GameBattle : MonoBehaviour
    {
        public List<GameObject> bgs;
        private Camera _BattleCamera;
        
        [Header("Element Infor Unit")]
      
        public TextMeshProUGUI leftHp;
        public TextMeshProUGUI rightHp;
        public Image leftAvatar;
        public Image rightAvatar;
        public Image leftHpBarRTF;
        public Image rightHpBarRTF;
        
        public GameObject leftInfo;
        public GameObject rightInfo;

       
        public GameObject battleScene;
        
        public Image skillBg;

        [HideInInspector] public BlurCameras blurCameras;
        [HideInInspector] public Game01 game01;
        [HideInInspector] public int mapIndex = 0;


        [HideInInspector] public bool loadDebugJson;


        private BattleUnit lUnit, rUnit, leftUnit, rightUnit, attackUnit, targetUnit;
        private bool isLeftUnitAttack = true;
        private UnitLiveData leftLiveDt, rightLiveDt;
        private bool isFollowCamera = false;
        private int attackIndex = 0;
        private RSCheckDamageDie damageDie = null;

        private GameBattleUnitLog gbLog = new GameBattleUnitLog();
        private GameBattleUnitLog battleData;
        private GameBattleUnitLog enemyBattleData;

        [Header("[Object Animate]")] [SerializeField]
        private SpriteRenderer _BackDrop;
        [SerializeField] private RectTransform _mainBattle;
        [SerializeField] private GameObject _objUltimate;
        [Header("[Debug value Animate]")] 
        
        [SerializeField]private float _durationBackDrop = 0.3f;
        [SerializeField]private float _durationAlphaINMainObject = 0.3f;
        [SerializeField]private float _durationAlphaOUTMainObject = 0.15f;
        [SerializeField]private float _durationMoveMainObject = 0.3f;

        [SerializeField]private float _initPostionBattle = -120f;
        public IEnumerator InitBattle(
            BattleUnit leftUnit, 
            BattleUnit rightUnit, 
            bool isLeftUnitAttack,
            int attackIndex,
            RSCheckDamageDie damageDie, 
            bool shouldLoadExternal = false,
            Camera BattleCamera=null)
        {

            _BattleCamera = BattleCamera;
            UpdateBackground();
            StartCoroutine(DoFadeInBattleUnit());
            var allBattleData = GameResources.Instance.getGameBattleData(shouldLoadExternal);

            print(
                $"{(leftUnit is null ? "x" : leftUnit.UniqueId)} vs ${(rightUnit is null ? "x" : rightUnit.UniqueId)}");

            var attackerId = isLeftUnitAttack ? leftUnit.UnitConfig.unitInfo.id : rightUnit.UnitConfig.unitInfo.id;
            var attackerConfig =( isLeftUnitAttack ? allBattleData[attackerId]?.left : allBattleData[attackerId]?.right).Clone();

            //for enemy has no config get from U-01
            if (attackIndex == (int)AttackActionType.Skill3)
            {
                // Skill 3
                battleData = attackerConfig.attack3;
            }
            else if (attackIndex == (int)AttackActionType.Skill2)
            {
                // Skill 2
                battleData = attackerConfig.attack2;
            }
            else if (attackIndex == (int)AttackActionType.Skill1)
            {
                // Skill 1
                battleData = attackerConfig.attack1;
            }
            else if (attackIndex == (int)AttackActionType.Buff)
            {
                // Buff
                battleData = attackerConfig.buff;
            }
            else
            {
                // Normal attack
                battleData = attackerConfig.attack;
            }

            if ((isLeftUnitAttack && rightUnit is not null) || (!isLeftUnitAttack && leftUnit is not null))
            {
                var targetId = !isLeftUnitAttack ? leftUnit.UnitConfig.unitInfo.id : rightUnit.UnitConfig.unitInfo.id;
                var targetConfig = (!isLeftUnitAttack ? allBattleData[targetId]?.left : allBattleData[targetId]?.right).Clone();
                //for enemy has no config get from U-01
                if (targetConfig is null)
                    targetConfig = (!isLeftUnitAttack ? allBattleData["U-01"].left : allBattleData["U-01"].right).Clone();

                var hasSpecifiedTargetPos = battleData.targetLocalPosition != null;
                Logger.Info("initBattle/hasSpecifiedTargetPos", hasSpecifiedTargetPos.ToString(), "cyan");
                Logger.Info("initBattle/hasTargetAttack", $"{targetConfig.attack != null}", "red");

                enemyBattleData = targetConfig.attack;
                enemyBattleData.localPosition.x =
                    (hasSpecifiedTargetPos ? battleData.targetLocalPosition.x : enemyBattleData.localPosition.x) +
                    battleData.positionDifference;
                battleData.localPosition.x += battleData.positionDifference;
            }

            Logger.Info("After");
            Logger.Info("initBattle/targetPos", enemyBattleData?.localPosition.ToString());
            Logger.Info("initBattle/unitPos", battleData?.localPosition.ToString());

            if (battleData.attackAlone)
            {
                if (isLeftUnitAttack) rightUnit = null;
                else leftUnit = null;
            }

            this.isLeftUnitAttack = isLeftUnitAttack;
            this.damageDie = damageDie;
            this.rightUnit = rightUnit;
            this.leftUnit = leftUnit;
            this.attackIndex = attackIndex;
            battleData.attackIndex = attackIndex;

            // Init before transition
            if (game01 != null)
            {
                game01.ShowAstronomyTower(false);
                game01.ShowAstronomyLight(0);

                // Disable unit battle pointer
                foreach (var item in game01.battleCells) item.CleanUpIndicator();
            }

            /*// Glass breaking scene transition
            breakingGlass.SetActive(true);*/
            
            //StartBreaking();
            // Wait for transition complete
           // while (!slideHolder.activeSelf) yield return new WaitForEndOfFrame();
            //init battle scene
            battleScene.SetActive(true);


            /*if (Hud == null)
            {
                throw new Exception("No Battle HUD found!");
            }
            Hud.gameObject.SetActive(true);*/

            // 👇 Render unit stat HUD
            // leftInfo.SetActive(leftUnit != null);
            if (leftUnit != null)
            {
                leftLiveDt = leftUnit.LiveData();
                Logger.Info("Left unit", JsonConvert.SerializeObject(leftLiveDt));
            }
            // rightInfo.SetActive(rightUnit != null);
            if (rightUnit != null)
            {
                rightLiveDt = rightUnit.LiveData();
                Logger.Info("Right unit", JsonConvert.SerializeObject(rightLiveDt));
            }

            /*Hud.InitBattle(
                leftUnit != null
                    ? new GameBattleUnitData()
                    {
                        unit = leftUnit.UnitConfig.unitInfo,
                        percentHpLeft = leftLiveDt.PercentHP,
                        currentHp = leftLiveDt.LiveHP,
                        maxHp = leftLiveDt.MaxHP
                    }
                    : null,
                rightUnit != null
                    ? new GameBattleUnitData()
                    {
                        unit = rightUnit.UnitConfig.unitInfo,
                        percentHpLeft = rightLiveDt.PercentHP,
                        currentHp = rightLiveDt.LiveHP,
                        maxHp = rightLiveDt.MaxHP
                    }
                    : null);*/

            // 👇 Render battle's units
            
            leftInfo.SetActive(leftUnit != null);
            rightInfo.SetActive(rightUnit != null);
            if (leftUnit != null)
            {

                // DEPRECATED: USe battleHUD instead
                var hpLeft = leftLiveDt.PercentHP;
                leftHp.text = Mathf.Min(leftLiveDt.LiveHP, leftLiveDt.MaxHP)  + "/" + leftLiveDt.MaxHP;
                leftHpBarRTF.fillAmount =  hpLeft;
                
                // >>>> Avatar
                // if (leftUnit.UnitCircle != null) leftAvatar.sprite = leftUnit.UnitCircle.spriteRenderer.sprite;
                StartCoroutine(Common.RenderUnitAvatar(leftUnit.UnitConfig.unitInfo.id, null,
                    sprite => { leftAvatar.sprite = sprite; }));

                // Render unit
                lUnit = leftUnit.Duplicate(
                    new Vector3(rightUnit == null ? -1.25f : -3.46f, -3.02f) + transform.position);
                lUnit.game01 = game01;
                lUnit.transform.SetParent(transform);
                lUnit.SetLayerSortingOrder("Battle", isLeftUnitAttack ? 1 : 0);
                lUnit.AddComponent<ParallaxLayer>();
                lUnit.GetComponent<ParallaxLayer>().multiplier = -0.21f;

                var gbdata = isLeftUnitAttack ? battleData : enemyBattleData;
                if (lUnit.isEnemy) lUnit.Flip();
                lUnit.transform.localPosition = gbdata.localPosition.ToVector3();
                lUnit.transform.localScale = gbdata.scale.ToVector3();
            }

            if (rightUnit != null)
            {
                
                // DEPRECATED: USe battleHUD instead
                rightHp.text = Mathf.Min(rightLiveDt.LiveHP,rightLiveDt.MaxHP) + "/" + rightLiveDt.MaxHP;
                var hpLeft = rightLiveDt.PercentHP;
                rightHpBarRTF.fillAmount =  hpLeft;
                
                // >>>> Avatar
                // if (rightUnit.UnitCircle != null) rightAvatar.sprite = rightUnit.UnitCircle.spriteRenderer.sprite;
                StartCoroutine(Common.RenderUnitAvatar(rightUnit.UnitConfig.unitInfo.id, null,
                    sprite => { rightAvatar.sprite = sprite; }));

                //setup unit
                rUnit = rightUnit.Duplicate(new Vector3(leftUnit == null ? 1.25f : 3.92f, -3.02f) + transform.position);
                rUnit.game01 = game01;
                rUnit.transform.SetParent(transform);
                rUnit.SetLayerSortingOrder("Battle", !isLeftUnitAttack ? 1 : 0);
                rUnit.AddComponent<ParallaxLayer>();
                rUnit.GetComponent<ParallaxLayer>().multiplier = -0.21f;

                var gbdata = !isLeftUnitAttack ? battleData : enemyBattleData;
                if (!rUnit.isEnemy) rUnit.Flip();
                rUnit.transform.localPosition = gbdata.localPosition.ToVector3();
                rUnit.transform.localScale = gbdata.scale.ToVector3();
            }

            this.attackUnit = isLeftUnitAttack ? lUnit : rUnit;
            this.targetUnit = !isLeftUnitAttack ? lUnit : rUnit;
      
            //setup camera
            yield return new WaitForEndOfFrame();
            _BattleCamera.transform.position = battleData.cameraStartPosition.ToVector3();

        }


        public IEnumerator StartBattle(float attackDuration = 0.35f)
        {
            if (battleData.isSpecial || attackIndex == (int)AttackActionType.Skill3)
            {
                 yield return StartSkillEffectV2();
                 yield return new WaitForEndOfFrame();
                 yield return new WaitForEndOfFrame();
                 yield return new WaitForEndOfFrame();
            }
            else
            {
                yield return new WaitForEndOfFrame();
            }

            if (battleData.isMoveCamera)
            {
                _BattleCamera.transform.DOMove(battleData.cameraEndPosition.ToVector3(), 0.5f)
                    .SetDelay(0.4f + battleData.cameraMoveDelay);
            }

            attackUnit.ProcessAttackAnimation(battleData.attackIdle, battleData.attackIndex);

            if (battleData.startActionDelay > 0) yield return new WaitForSeconds(battleData.startActionDelay);

            foreach (var item in battleData.unitActions)
            {
                switch (item.actionType)
                {
                    case GameBattleUnitActionType.Delay:
                        yield return new WaitForSeconds(item.delay);
                        break;
                    case GameBattleUnitActionType.Audio:
                        SoundManager.Instance.PlaySfx(item.audioClip, item.delay);
                        break;
                    case GameBattleUnitActionType.Effect:
                        GameObject prefabObj = null;
                        yield return Common.Run<GameObject>(GameResources.Instance.RetrieveGameBattleEffect(item.effectType), (output) => prefabObj = output);
                        Debug.Log("StartBattle video:"+prefabObj.name+"/"+item.effectType);
                        var attackFx = Common.duplicateObject(prefabObj);
                        if (item.isSortingLayerOffset)
                            Common.setSortingLayerOffset(attackFx, "Battle", item.sortingLayer);
                        else Common.SetSortingLayer(attackFx, "Battle", item.sortingLayer);
                        attackFx.transform.SetParent(transform);
                        attackFx.transform.localPosition = item.localPosition.ToVector3();
                        attackFx.transform.localScale = item.localScale.ToVector3();
                        if (item.rotation.w != null)
                        {
                            attackFx.transform.rotation = item.rotation.ToEuler();
                        }
                        else
                        {
                            attackFx.transform.rotation = item.rotation.ToQuaternion();
                        }
                        Common.setRenderLayer(attackFx.gameObject, "Battle");
                        break;
                    case GameBattleUnitActionType.DimBackground:
                        StartCoroutine(DimBackground(item.dimBackgroundFadeInDuration, item.dimBackgroundDuration,
                            item.dimBackgroundDelay));
                        break;
                    case GameBattleUnitActionType.ShakingCamera:
                        StartCoroutine(ShakingCamera(item.shakingCameraDuration, item.shakingCameraFrame,
                            item.shakingCameraFrequency));
                        break;

                }
            }
            if (battleData.endActionDelay > 0) yield return new WaitForSeconds(battleData.endActionDelay);
            // yield return new WaitForSeconds(0.15f);
            var resetColor = false;


            if (attackIndex == (int)UnitAttackAction.Buff)
            {
                // buff/debuff
                // UnityThread.executeCoroutine(attackUnit.showInfoText("Heal", Common.hexColor("0AAB00"), isShaking: false, isNum: true));
            }

            if (leftUnit != null && rightUnit != null)
            {
                var damages = ConvertDamages(battleData.damages);
                if (damageDie.isCritical && targetUnit is not null)
                {
                    var firstDmg = damages.First().First();
                    UnityThread.executeCoroutine(targetUnit.ShowCriticalText("CRITICAL", fontSize: 40));
                }

                StartCoroutine(UpdateHpBar(damages));
                yield return targetUnit.DamageAnim(damages, battleData.showDamage, battleData.damageReason,
                    battleData.playDamageSound, damageDie.isDead, damageDie.isEvaded, overrideDamageSound: battleData.overrideDamageSound);

                // Check if dead
                if (damageDie.isDead)
                {
                    resetColor = true;
                    yield return targetUnit.ProcessDyingAnimation(false);
                    //Nếu trong popup đanh nhau, khi unit/enemy chết -> không cần chạy process animation custom
                }
            }

            // End battle scene
            yield return new WaitForSeconds(battleData.waitDelay+0.35f);


            if (resetColor)
            {
                if (isLeftUnitAttack) rightUnit.ResetSpineColor();
                else leftUnit.ResetSpineColor();
            }

            yield return DoFadeOutBattleUnit();
          //  Hud.gameObject.SetActive(false);
          _BattleCamera.transform.position = new Vector3(0, 0, -40);
            if (game01 != null) game01.ShowAstronomyTower(true);
            if (game01 != null) game01.ShowAstronomyLight(1);
        }

        private List<Dictionary<int, float>> ConvertDamages(List<Dictionary<int, float>> damages)
        {
            var result = new List<Dictionary<int, float>>();

            if (damages.Count == 1)
            {
                var temp = damages[0];
                result.Add(new Dictionary<int, float> { { damageDie.damageHp, temp.Values.ToList()[0] } });
            }
            else
            {
                var totalDamage = 0;
                foreach (var item in damages)
                {
                    var key = item.Keys.ToList()[0];
                    var value = item.Values.ToList()[0];

                    if (damages.IndexOf(item) == damages.Count - 1)
                    {
                        key = damageDie.damageHp - totalDamage;
                        if (key < 0) key = 0;
                    }
                    else
                    {
                        key = Common.round((key / 100.0f) * damageDie.damageHp);
                        totalDamage += key;
                    }

                    result.Add(new Dictionary<int, float> { { key, value } });
                }
            }

            return result;
        }

        public void UpdateBackground()
        {
            for (var i = 0; i < 5; i++)
            {
                StartCoroutine(Common.loadSprite($"battle-unit/bgs/bg0{mapIndex + 1}-" + (i + 1) + ".png", i.ToString(),
                    OnSpriteLoaded));
            }

        }

        private void OnSpriteLoaded(String image, String data, Sprite sprite)
        {
            var index = int.Parse(data);
            bgs[index].GetComponent<SpriteRenderer>().sprite = sprite;

            var mapPositions = Common.gameBattleMapData.maps ?? new List<GameBattleMap>();
            var selectedPos = mapPositions.ElementAtOrDefault(mapIndex)?.positions;
            if (selectedPos == null) return;
            bgs[index].GetComponent<ParallaxLayer>().positionOffsetX = selectedPos[index].offsetX;
            bgs[index].GetComponent<ParallaxLayer>().positionOffsetY = selectedPos[index].offsetY;
            bgs[index].GetComponent<ParallaxLayer>().multiplier = selectedPos[index].multiplier;

        }
        [Button]
        private IEnumerator StartSkillEffectV2()
        {
            _objUltimate.gameObject.SetActive(false);
            SoundManager.Instance.PlaySfx(SfxClips.UnitSkillEffect);
            game01?.GameOverlay.ToggleBlur(true, duration: 0.1f);
            
            //Spam FX in backDrop
            GameObject prefabObj = null;
            yield return Common.Run<GameObject>(GameResources.Instance.RetrieveGameBattleEffect(GameBattleEffect.SkillEffect), (output) => prefabObj = output);
            Debug.Log("RetrieveGameBattleEffect :"+prefabObj.name);
            var windEffect = Common.duplicateObject(prefabObj);
            Common.SetSortingLayer(windEffect, "Battle", 101);
            windEffect.transform.SetParent(transform);
           if (attackUnit.isEnemy) windEffect.transform.rotation = Quaternion.Euler(0, 180.0f, 0.0f);
            
            //Active FX Ultimate
            _objUltimate.gameObject.SetActive(true);
            yield return new WaitForSeconds(0.9f);
        }
            
        private IEnumerator StartSkillEffect()
        {
            var selUnit = isLeftUnitAttack ? leftUnit : rightUnit;
            if (selUnit is null) selUnit = leftUnit is null ? rightUnit : leftUnit;
            
            yield return new WaitForSeconds(0.4f);

            SoundManager.Instance.PlaySfx(SfxClips.UnitSkillEffect);

            game01?.GameOverlay.ToggleBlur(true, duration: 0.1f);
            // if (blurCameras != null) blurCameras.Blur(true, blurValue: 0.9f, duration: 0.1f);

            //setup skill bg color
            var elementColors = new Dictionary<int, String>()
            {
                { (int)ElementType.Earth, "FF6600" },
                { (int)ElementType.Water, "0035FF" },
                { (int)ElementType.Fire, "FF0003" },
                { (int)ElementType.Wind, "48FF00" }
            };
            skillBg.color = Common.hexColor(elementColors[(int)selUnit.UnitConfig.unitInfo.element], 0.25f);
            skillBg.gameObject.SetActive(true);
            
            GameObject prefabObj = null;
            yield return Common.Run<GameObject>(GameResources.Instance.RetrieveGameBattleEffect(GameBattleEffect.SkillEffect), (output) => prefabObj = output);
            Debug.Log("RetrieveGameBattleEffect :"+prefabObj.name);
            var windEffect = Common.duplicateObject(prefabObj);
            Common.SetSortingLayer(windEffect, "Battle", 101);
            windEffect.transform.SetParent(transform);


            if (attackUnit.isEnemy) windEffect.transform.rotation = Quaternion.Euler(0, 180.0f, 0.0f);

            var posY = -6.55f;
            if (attackUnit.UnitConfig.unitInfo.id == "U-11") posY = -4.96f;

            var tempUnit = selUnit.Duplicate(new Vector3(attackUnit.isEnemy ? 16 : -16f, posY)); //-4.56f
            tempUnit.game01 = null;
            tempUnit.transform.SetParent(transform);
            tempUnit.transform.localScale = new Vector3(5.87f, 5.87f);
            if (!attackUnit.isEnemy) tempUnit.Flip();
            tempUnit.SetLayerSortingOrder("Battle", 100);
            tempUnit.SetRenderLayer("FocusCamera");


            var tween = tempUnit.transform.DOLocalMoveX(attackUnit.isEnemy ? 5.4f : -5.4f, 0.3f).SetEase(Ease.OutSine);
            yield return tween.WaitForCompletion();

            var tween2 = tempUnit.transform.DOLocalMoveX(attackUnit.isEnemy ? 4.91f : -4.91f, 0.35f);
            yield return tween2.WaitForCompletion();

            // yield return new WaitForSeconds(10000.75f);

            yield return new WaitForEndOfFrame();
            // if (blurCameras != null) blurCameras.Blur(false, duration: 0);
            game01?.GameOverlay.ToggleBlur(false, duration: 0);

            skillBg.gameObject.SetActive(false);
            tempUnit.DestroyInGame();
            Destroy(tempUnit.gameObject);
            Destroy(windEffect);

        }

        private IEnumerator UpdateHpBar(List<Dictionary<int, float>> damages)
        {
            var hpBar = isLeftUnitAttack ? rightHpBarRTF : leftHpBarRTF;
            var hpText = isLeftUnitAttack ? rightHp : leftHp;
            var liveData = isLeftUnitAttack ? rightLiveDt : leftLiveDt;
            var nextHp = liveData.LiveHP;

            foreach (var item in damages)
            {
                var dmg = item.Keys.First();
                var delay = item.Values.First();

                nextHp -= dmg;
                yield return null;
                /*yield return Hud.UpdateHpBar(isLeftUnitAttack, new GameBattleUnitData()
                {
                    maxHp = liveData.MaxHP,
                    percentHpLeft = liveData.PercentHP,
                    currentHp = nextHp
                }, delay);*/

                // 👇 DEPRECATED, use battleHUD instead
                // // Update hp text
                hpText.text = $"{Math.Max(nextHp, 0).ToString()}/{liveData.MaxHP}";
                
                // Tính phần trăm máu còn lại
                var percentHpLeft = (float)Math.Min(nextHp, liveData.MaxHP) / (float) liveData.MaxHP;

                Logger.Info("UpdateHP Bar", $"percentHpLeft from {hpBar.fillAmount} to {percentHpLeft}/Delay:{delay}");
                // Tween cho fillAmount của Image, tạo hiệu ứng smooth
                var tween = DOTween.To(() => hpBar.fillAmount, x => hpBar.fillAmount = x, percentHpLeft, delay);
                yield return tween.WaitForCompletion();
            }
        }

        private IEnumerator ShakingCamera(float delay, int shakingFrame = 50, int frequency = 15)
        {
            yield return new WaitForSeconds(delay);

            Camera _currentShaking = _BattleCamera != null ? _BattleCamera : Camera.main;

            var positionX = _currentShaking.transform.position.x;
            var positionY = _currentShaking.transform.position.y;
            var positionZ = _currentShaking.transform.position.z;
            for (var i = 0; i < shakingFrame; i++)
            {
                _currentShaking.transform.position =
                    new Vector3(
                        positionX + (float)(Common.random.Next(0, frequency) - Common.random.Next(0, frequency)) / 100F,
                        positionY, positionZ);
                yield return new WaitForEndOfFrame();
            }
        }

        private IEnumerator DimBackground(float fadeInOutDuration, float duration, float delay = 0,
            float blackValue = 0.25f)
        {
            if (delay > 0) yield return new WaitForSeconds(delay);

            var color = new Color(blackValue, blackValue, blackValue, 1);
            foreach (var item in bgs)
            {
                item.GetComponent<SpriteRenderer>().DOColor(color, fadeInOutDuration);
            }

            yield return new WaitForSeconds(fadeInOutDuration);

            yield return new WaitForSeconds(duration);

            foreach (var item in bgs)
            {
                item.GetComponent<SpriteRenderer>().DOColor(Color.white, fadeInOutDuration);
            }

            yield return new WaitForSeconds(fadeInOutDuration);
        }


        //===========================================
        //===========================================
        //===========================================
        //===========================================

       // public GameObject slideHolder;
        //public Material shatterMaterial;
        //public Light dLight;

        private void StartBreaking()
        {
            StartCoroutine(CleanUp());
          //  StartCoroutine(AdjustLight());
        }

        /*private void Update()
        {
            if (breakingGlass.activeSelf)
                breakingGlass.transform.position =
                    new Vector3(Camera.main.transform.position.x, Camera.main.transform.position.y, 0);
        }*/

        /*private IEnumerator AdjustLight()
        {
            yield return new WaitForSeconds(0.25f);
            dLight.intensity = 1.5f;
        }*/

        private IEnumerator CleanUp()
        {
            yield return new WaitForEndOfFrame();
            var width = Screen.width;
            var height = Screen.height;

            // var srcTexture = new Texture2D(width, height, TextureFormat.ARGB32, false);
            // var rect = new Rect(0, 0, width, height);
            // srcTexture.ReadPixels(rect, 0, 0, false);
            // srcTexture.Apply();

            //var srcTexture = GameResources.Instance.glassBreakBg;

         //   shatterMaterial.SetTexture("_BaseMap", srcTexture);

            yield return new WaitForEndOfFrame();

           // slideHolder.SetActive(true);

            var exposionPostion = new Vector3(0f, 0f, -0.5f);
            var distance = 0.0f;
            var percent = 0f;


            /*foreach (Transform child in slideHolder.transform)
            {
                if (child.TryGetComponent<Rigidbody>(out var childRigidbody))
                {
                    distance = Vector3.Distance(exposionPostion, child.position);
                    // if (distance > 9.769199f) distance = 9.769199f;
                    // if (distance < 2.01115f) distance = 2.01115f;
                    distance -= 2.01115f;

                    percent = (distance / (9.769199f - 2.01115f));

                    var expPosition = new Vector3(0f - 2.5f * (child.position.x - 0.0f),
                        0.0f - 2.5f * (child.position.y - 0.0f));

                    StartCoroutine(PushGlass(childRigidbody, expPosition, percent, 1.0f - percent));
                }
            }*/

            /*yield return new WaitForSeconds(1.5f);
            foreach (Transform child in slideHolder.transform)
            {
                // if (child.position.y < -6) 
                child.gameObject.SetActive(false);
            }*/
        }

        private IEnumerator PushGlass(Rigidbody childRigidbody, Vector3 exposionPostion, float percent, float value)
        {

            childRigidbody.mass = 0.45f + value * 0.25f;
            yield return new WaitForSeconds(percent * 0.15f);
            childRigidbody.AddExplosionForce(600 + 250 * value, exposionPostion, 120);
        }

        #region Animate battle V2
        [Button]
        public IEnumerator DoFadeInBattleUnit()
        {
            // BackDrop
            Color color = _BackDrop.color;
            color.a = 0f;
            _BackDrop.color = color;

            // Tween fade cho _BackDrop
            var backdropFade = _BackDrop.DOFade(0.7f, _durationBackDrop).SetEase(Ease.OutQuad);

            // Main Battle
            if (_mainBattle.TryGetComponent(out CanvasGroup _cvgMainBattle))
            {
                // Đảm bảo CanvasGroup alpha bắt đầu từ 0
                _cvgMainBattle.alpha = 0;

                // Đặt vị trí ban đầu cho _mainBattle
                _mainBattle.anchoredPosition = new Vector2(_mainBattle.anchoredPosition.x, _initPostionBattle);

                // Tween fade và tween di chuyển
                var fadeTween = _cvgMainBattle.DOFade(1, _durationAlphaINMainObject).SetEase(Ease.OutQuad);
                var moveTween = _mainBattle.DOAnchorPosY(0, _durationMoveMainObject).SetEase(Ease.OutQuad);

                // Chờ các tween hoàn thành
                yield return fadeTween.WaitForCompletion();
                yield return moveTween.WaitForCompletion();
                yield return new WaitForEndOfFrame();
            }

            // Chờ thêm frame để đảm bảo tween hoàn tất
            yield return new WaitForEndOfFrame();
            if (_cvgMainBattle.alpha <= 1 && _cvgMainBattle!=null) _cvgMainBattle.alpha = 1;
        }
        
        private IEnumerator DoFadeOutBattleUnit()
        {
            _BackDrop.DOFade(0f,0.12f ).SetEase(Ease.InQuad);
            _mainBattle.TryGetComponent(out CanvasGroup _cvgMainBattle);
            if (_cvgMainBattle != null)
            {
                // Bắt đầu DOFade và chờ hoàn thành trước khi tiếp tục
                yield return _cvgMainBattle.DOFade(0, _durationAlphaOUTMainObject).SetEase(Ease.InQuad).WaitForCompletion();
                Destroy(gameObject);
            }
        }
        [Button]
        private IEnumerator DoFadeOuDebug()
        {
            _BackDrop.DOFade(0f,0.12f ).SetEase(Ease.InQuad);
            _mainBattle.TryGetComponent(out CanvasGroup _cvgMainBattle);
            if (_cvgMainBattle != null)
            {
                // Bắt đầu DOFade và chờ hoàn thành trước khi tiếp tục
                yield return _cvgMainBattle.DOFade(0, _durationAlphaOUTMainObject).SetEase(Ease.InQuad).WaitForCompletion();
            }
        }
        

        #endregion
    }
}


