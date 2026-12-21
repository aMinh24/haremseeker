
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Game;
using NaughtyAttributes;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;



public class TestGameBattle : MonoBehaviour
{
    [Range(0.5f, 5f)]
    public float scaleTime = 1;
    public GameObject bladeRainPrefab;
    public BattleCell selectedCell;
    public GameBattleHUD gameBattleHUD;
    public Camera _cameraBattleUnit;
    private enum SelectButtonState
    {
        None,
        Left,
        Right
    }

    [System.Obsolete]
    private IEnumerator demo()
    {
        var unit = units[7];
        yield return unit.ApplyStatusFx(UnitStatusFXs.Immune, 1, unit);
        yield return unit.ApplyStatusFx(UnitStatusFXs.Daze, 1, unit);

        yield return units[7].Damage(0, null);
        yield return units[8].Damage(11, null);
        yield return units[9].Damage(100, null);

        yield return new WaitForSeconds(1);

        StartCoroutine(units[7].Recover(500));
        StartCoroutine(units[8].Recover(500));
        StartCoroutine(units[9].Recover(500));

    }

    [Button]
    private void Restart()
    {
        SceneManager.LoadScene("TestGameBattle");
    }

    [Button]
    private void SpawnStackingFx()
    {
        // units.ForEach(u =>
        // {
        //     StartCoroutine(u.ShowStackingStatusFx(StackableStatusActionType.Push, StackableStatusType.Fury));
        // });
        // StartCoroutine(units.First().ApplyStackingFx2(UnitStackingFXs.HealingOrb));
    }

    [Button()]
    [System.Obsolete]
    private void Spawn()
    {
        for (var i = 0; i < 5; i++)
        {
            StartCoroutine(Common.delayCoroutine(i * 0.3f, () =>
            {
                StartCoroutine(Common.initEffectObject(
                        bladeRainPrefab,
                        transform, delayDestroy: 5,
                        offsetX: i * 0.5f));
            }));
        }
    }

    [Button]
    private void SpawnDamageFx()
    {
        foreach (var u in units)
        {
            StartCoroutine(u.DamageAnim(
                   new List<Dictionary<int, float>> { new Dictionary<int, float> { { 0, 0 } } },
                   true,
                   damageReason: (DamageReason)reasonIndex
               ));
            
        }
    }

    public GameObject statusFx;
    [Button]
    private void SpawnStatusFx()
    {
        StartCoroutine(units[0].ShowGameObjectFx(
            statusFx, 
            fadeInDuration: 0.3f, fadeOutDuration: 0.3f
        ));
    }

    public int effectIndex;
    [Button]
    public void SpawnSpineFx()
    {
        // StartCoroutine(units[0].ProcessStatusFxAnimation(effectIndex));
    } 

    [Button]
    [System.Obsolete]
    private void ClearDebuff()
    {
        StartCoroutine(units[0].ClearDebuffs());
    }

    [Button]
    [System.Obsolete]
    private void SpawnStatusEffect()
    {
        units.ForEach(item => {
            item.ToggleStatusFx(UnitStatusFXs.Poison, true);
        });
    }

    public int reasonIndex = 0;



    public TextMeshProUGUI attackModeText;
    private int attackTypeIndex = 0;

    private SpineAnimator spineAnimator;
    private List<BattleUnit> units;
    private BattleUnit leftUnit, rightUnit;
    private TextMeshProUGUI leftText, rightText;
    

    public int skillPrefabIndex = 0;
    
    

    [EditorCools.Button]
    [System.Obsolete]
    public void LaunchSkillFx()
    {
        units.ForEach(item =>
        {
            var dmg = new Dictionary<int, float>();
            dmg.Add(0, 0.4f);

            StartCoroutine(item.DamageAnim(new List<Dictionary<int, float>>() { dmg }, true, (DamageReason)skillPrefabIndex,
                true, false, false));
        });
    }

    public GameObject gameBattlePrefab;


    private IEnumerator Start()
    {
        
        
        UnityThread.initUnityThread();
        SoundManager.Instance.PlayBgMusic(BgAudios.Game);


        // var s = Quaternion.Euler(0, 180, 0);
        // Debug.Log(s.x + " " + s.y + " " + s.z + " " + s.w);

        var unit = GameObject.Find("BattleUnit");
        if (unit == null) throw new System.Exception("No unit prefab found");
        var cell = GameObject.Find("BattleCell");
        if (cell == null) throw new System.Exception("No cell prefab found");

        // var effects = unit.GetComponent<BattleUnit>().effectDataAsset.Where(x => x != null).ToList();

        var x = -7.0f;
        var y = 2.7f;

        /*List<UnitConfig> accountUnits = Common.gameConfig.AccountUnits;
        List<string> ids = new List<string>();
        Debug.Log("Count aaa:"+accountUnits.Count);
        foreach (UnitConfig u in accountUnits)
        {
            if (u.unitInfo != null && !string.IsNullOrEmpty(u.unitInfo.id))
            {
                ids.Add(u.unitInfo.id);
            }
        }
        Debug.Log("Count unit:"+ids.Count);*/
        /*ids = new List<string> () {
            "U-01","U-19","U-11","U-17",
            "U-69",
            "M-01", "M-02", "M-03", "M-04", "M-05",
            // "M-19", "M-28", "M-06", "M-07", "M-08", 
            // "U-51", "U-18", "U-47", "U-14"
            // "M-09", "M-10", "M-11",
            // "M-12","M-13","M-14","M-15","M-16","M-17","M-18","M-19","M-20","M-21","M-22"
            // "M-23", "M-24", "M-25", "M-26", "M-27", "M-28", "M-29", "M-30", "M-31",
            // "M-32", "M-33", "M-34", "M-35", "M-36",  "M-37", "M-38", "M-39", 
            // "M-40","M-41","M-42","M-43","M-44","M-45","M-46","M-47",
            //"M-52","M-53","M-54","M-55","M-56","M-57","M-58","M-48","M-49","M-50","M-51","M-59"
            /*"U-80","U-80","U-79","U-79","U-87","U-87","U-88","U-88","U-74","U-74","U-75","U-75","U-77","U-77"#1#

            //"U-70","U-70","U-71","U-71","U-72","U-72","U-73","U-73","U-74","U-74","U-76","U-76","U-77","U-77"
            // "U-78","U-78","U-79","U-79","U-80","U-80","U-81","U-81","U-82","U-82","U-83","U-83","U-84","U-84"
            // ,"U-85","U-85","U-86","U-86"
          //  "U-87","U-87","U-88","U-88","U-89","U-89","U-90","U-90","U-91","U-91"
        };*/
        var idss = Common.unitInfoData.unit.ToList();
        List<string> ids = new List<string>();
        Debug.Log("Count aaa:"+idss.Count);
        foreach (var e in idss)
        {
            ids.Add(e.id);
        }
        Debug.Log("Count bbb:"+ids.Count);
        // ids = Common.unitInfoData.unitEnemyTroop.Select(x => x.id).ToList(); 

        yield return GameResources.Instance.LoadGameResources(unitIds:ids.ToList());
        yield return GameResources.Instance.LoadGameMap(InGameMap.Dungeon);
        while (!GameResources.Instance.IsLoaded) yield return new WaitForSeconds(.25f);

        units = new List<BattleUnit>();

        // foreach (var item in effects)
        foreach (var item in ids)
        {
            var cellObj = Common.duplicateObject(cell).GetComponent<BattleCell>();
            var unitObj = Common.duplicateObject(unit).GetComponent<BattleUnit>();
            unitObj.transform.SetParent(cellObj.transform);

            var canvas = cellObj.transform.GetChild(3).gameObject;
            
            var buttonRight = canvas.transform.GetChild(0).gameObject.GetComponent<Button>();
            var textRight = buttonRight.gameObject.transform.GetChild(0).GetComponent<TextMeshProUGUI>();
            
            var buttonLeft = canvas.transform.GetChild(1).gameObject.GetComponent<Button>();
            var textLeft = buttonLeft.gameObject.transform.GetChild(0).GetComponent<TextMeshProUGUI>();
            
            var unitIdText = canvas.transform.GetChild(2).gameObject.GetComponent<TextMeshProUGUI>();
            unitIdText.text = item;
            
            buttonLeft.onClick.AddListener(() => unitAction(unitObj, textLeft, textRight, true));
            buttonRight.onClick.AddListener(() => unitAction(unitObj, textLeft, textRight, false));
      
            // string id = ids[0];
            // ids.RemoveAt(0); 
            // ids.Add(id);
            // print(id);

            // if (id > 50) unitObj.MaxSpineSize = 512;
            var unitConfig = Common.gameConfig.Units.Where(x => x.unitInfo.id == item).First();
            Logger.Info(unitConfig.unitInfo.action.ToString());
            unitObj.MaxSpineSize = 512;
            unitObj.Init(new InitUnitData(){ unitId = unitConfig.unitInfo.id, initType = UnitInitType.Campaign });
            unitObj.CurrentCell = cellObj;
            cellObj.gameObject.name = unitConfig.unitInfo.id;
            // unitObj.IsEnemy = (new List<int> { 21, 22, 23, 24, 99, 98, 97, 96 }).Contains(id);
            units.Add(unitObj);

            // var effect = new SpineAnimator(item, unitObj.transform);
            // effect.SetLayerSortingOrder("HID", 0);
            // effect.setupDefault();

            cellObj.transform.position = new Vector3(x, y);
            x += 2.8f;
            if (x > 7.0f)
            {
                x = -7.0f;
                y -= 3.06f;
            }

        }

        unit.SetActive(false);
        cell.SetActive(false);
        
        var loading = GameObject.Find("LoadingCanvas");
        loading.SetActive(false);
        
    }

    // Update is called once per frame
    private void Update()
    {
    }

    [System.Obsolete]
    private IEnumerator startBattle(bool isLeftAttack)
    {
        #region Check handle exception skill unit
        if(EXCEPTION_SKILL_SET.Contains((leftUnit.UnitConfig.unitInfo.id, attackTypeIndex)))
        {
            yield return HandleUnitException(leftUnit, attackTypeIndex);
            yield break;
        }
        

        #endregion
        
        #region Check Available data unit battle
        var allBattleData = GameResources.Instance.getGameBattleData(true);
        var attackerId = isLeftAttack ? leftUnit.UnitConfig.unitInfo.id : rightUnit.UnitConfig.unitInfo.id;
        var attackerConfig =( isLeftAttack ? allBattleData[attackerId]?.left : allBattleData[attackerId]?.right).Clone();
        //for enemy has no config get from U-01
        GameBattleUnitLog battleData = null;
        if (attackTypeIndex == (int)AttackActionType.Skill3)
        {
            // Skill 3
            battleData = attackerConfig.attack3;
        }
        else if (attackTypeIndex == (int)AttackActionType.Skill2)
        {
            // Skill 2
            battleData = attackerConfig.attack2;
        }
        else if (attackTypeIndex == (int)AttackActionType.Skill1)
        {
            // Skill 1
            battleData = attackerConfig.attack1;
        }
        else if (attackTypeIndex == (int)AttackActionType.Buff)
        {
            // Buff
            battleData = attackerConfig.buff;
        }
        else
        {
            // Normal attack
            battleData = attackerConfig.attack;
        }

        if (battleData == null)
        {
            Debug.Log("Battle Unit:" + leftUnit.UnitConfig.unitInfo.id + " not have skill " + attackTypeIndex);
            yield break;
        }    
        

            #endregion
        yield return new WaitForSeconds(1.0f);

        if (leftUnit is null)
        {
            leftUnit = units[0];
            leftUnit.isEnemy = false;
        }
        if (rightUnit is null)
        {
            rightUnit = units[1];
            rightUnit.isEnemy = true;
        }

        yield return new WaitForSeconds(0.25f);
        var blurCameras = GameObject.Find("BlurCameras").GetComponent<BlurCameras>();

        //reset camera position to display
        var lastCameraPos = Camera.main.transform.localPosition.y;
        moveCamera(forceValue: 0);
        
        var gameBattle = Common.duplicateObject(gameBattlePrefab).GetComponent<GameBattle>();
        gameBattle.blurCameras = blurCameras;
        gameBattle.loadDebugJson = true;
        
        
        
        //gameBattle.Hud = gameBattleHUD;
        yield return gameBattle.InitBattle(leftUnit, rightUnit, isLeftAttack, attackTypeIndex, new RSCheckDamageDie(false, 50, 0, false, false), shouldLoadExternal: true,BattleCamera:_cameraBattleUnit);

        yield return gameBattle.StartBattle();
        
        //apply last position of camera
        moveCamera(forceValue: lastCameraPos);
    }

    [System.Obsolete]
    public void ButtonAction()
    {
        StartCoroutine(startBattle(true));
    }

    [System.Obsolete]
    public void ButtonAction2()
    {
        StartCoroutine(startBattle(false));
        // StartCoroutine(genDataProcess());
    }

    public void unitAction(BattleUnit unit, TextMeshProUGUI textLeft, TextMeshProUGUI textRight, bool isLeft)
    {
        if (isLeft) SelectButton(textLeft, SelectButtonState.Left);
        else SelectButton(textRight, SelectButtonState.Right);

        if (isLeft)
        {
            if (leftUnit is not null && leftUnit.Equals(unit)) return;
            
            if (leftText != null) SelectButton(leftText, SelectButtonState.None);
            leftUnit = unit;
            leftUnit.Flip(-1);
            leftUnit.isEnemy = false;
            leftText = textLeft;

            if (!leftUnit.Equals(rightUnit)) return;
            rightUnit = null;
            SelectButton(rightText, SelectButtonState.None);
            rightText = null;
        }
        else
        {
            if (rightUnit is not null && rightUnit.Equals(unit)) return;
            
            if (rightText != null) SelectButton(rightText, SelectButtonState.None);
            rightUnit = unit;
            rightText = textRight;
            rightUnit.Flip(1);
            rightUnit.isEnemy = true;

            if (!leftUnit.Equals(rightUnit)) return;
            leftUnit = null;
            SelectButton(leftText, SelectButtonState.None);
            leftText = null;
        }
    }

    private void SelectButton(TextMeshProUGUI text, SelectButtonState state)
    {
        text.text = state.ToString();
        
        var color = Color.white;
        var textColor = Color.black;

        switch (state)
        {
            case SelectButtonState.Left:
                color = Color.green;
                break;
            case SelectButtonState.Right:
                color = Common.hexColor("6495ED");
                textColor = Color.white;
                break;
        }

        text.color = textColor;
        var image = text.transform.parent.gameObject.GetComponent<Image>();
        image.color = color;
    }

    public void ChangeAttackMode()
    {
        attackTypeIndex++;
        if (attackTypeIndex > 4) attackTypeIndex = 0;

        var btnText = "Default";
        switch((AttackActionType) attackTypeIndex) {
            case AttackActionType.Normal:
                btnText = "Default";
                break;
            case AttackActionType.Skill1:
                btnText = "Skill 1";
                break;
            case AttackActionType.Skill2:
                btnText = "Skill 2";
                break;
            case AttackActionType.Skill3:
                btnText = "Skill 3";
                break;
            case AttackActionType.Buff:
                btnText = "Buff";
                break;
        }
        attackModeText.text = btnText;
    }

    [System.Obsolete]
    private IEnumerator genDataProcess()
    {
        for (int j = 0; j < 2; j++)
        {
            attackTypeIndex = j;
            for (int i = 0; i < 19; i++)
            {
                leftUnit = units[i];
                rightUnit = units[i + 1];

                leftUnit.isEnemy = false;
                rightUnit.isEnemy = true;

                if (leftUnit.UnitConfig.unitInfo.id.Contains("U-")) yield return startBattle(true);

                // if (rightUnit.unitConfig.unitInfo.id.Contains("M-") && attackTypeIndex == 1) yield break;

                yield return startBattle(false);

                print($"{leftUnit.UnitConfig.unitInfo.id} vs {rightUnit.UnitConfig.unitInfo.id}");
            }
        }
    }

    public void CameraUpAction()
    {
        moveCamera(-7);
    }
    
    public void CameraDownAction()
    {
        moveCamera(7);
    }
    
    public void CameraTopAction()
    {
        moveCamera(forceValue:0);
    }
    
    public void CameraBottomAction()
    {
        moveCamera(forceValue:-999);
    }

    private void moveCamera(float value = 1, float forceValue = -9999.0f)
    {
        var camera1 = Camera.main;
        var camera2 = GameObject.Find("UICamera");
        var camera = GameObject.Find("BackgroundCam");
        var finalValue = forceValue != -9999.0f ? forceValue : camera.transform.localPosition.y + value;

        if (finalValue > 0) finalValue = 0;

        var page = (units.Count / 18) + 1;

        if (finalValue < -(page * 8)) finalValue = -(page * 8);
        
        camera.transform.localPosition = camera1.transform.localPosition = camera2.transform.localPosition = new Vector3(0, finalValue, -10);
    }


    public void GoToGame()
    {
        Common.LoadScene(GameScenes.Game01);
    }
    
    [Button]
    public void AnimateUnitSpine()
    {
        units.ForEach((unit) =>
        {
            if (unit.IsDead) unit.Toggle(true);
            else StartCoroutine(unit.Die());
        });
       
    }

    public void AutoTestAction()
    {
        StartCoroutine(autoTestAllUnit());
    }

    public void DamageAction()
    {
        if (leftUnit is null)
        {
            leftUnit = units[0];
            leftUnit.isEnemy = false;
        }
        if (rightUnit is null)
        {
            rightUnit = units[1];
            rightUnit.isEnemy = true;
        }

        damage(leftUnit);
        damage(rightUnit);
    }
    
    public void DamageAllAction()
    {
        foreach (var item in units)
        {
            damage(item);
        }
    }
    
    

    private void damage(BattleUnit unit)
    {
        print("Damage: "+unit.UnitConfig.unitInfo.id);
        var damageData = new List<Dictionary<int, float>>() { new Dictionary<int, float>() { { 100, 0 } } };
        var reason = BattleUnit.GetDamageReason((AttackActionType)attackTypeIndex, unit.UnitConfig.unitInfo.id, true);
        StartCoroutine(unit.DamageAnim(damageData, damageReason: reason));
    }

    private IEnumerator autoTestAllUnit()
    {
        var allBattleData = Common.LoadAdvJson<Dictionary<string, GameBattleUnitConfig>>("Jsons/GameBattle",
            true, true);
        
        Time.timeScale = scaleTime;
        
        
        for (var i = 0; i < units.Count; i++)
        {
            var gbdata = allBattleData[units[i].UnitConfig.unitInfo.id];
            
            leftUnit = units[i];
            leftUnit.isEnemy = false;
            leftUnit.Flip(-1);
            
            rightUnit = units[ i == 0 ? 1 : 0 ];
            rightUnit.isEnemy = true;
            rightUnit.Flip(1);

            if(gbdata.left is not null)
            {
                switch((AttackActionType) attackTypeIndex) {
                    case AttackActionType.Normal:
                        yield return startBattle(true);
                        break;
                    case AttackActionType.Skill1:
                        if(gbdata.left.attack1 is not null) yield return startBattle(true);
                        break;
                    case AttackActionType.Skill2:
                        if(gbdata.left.attack2 is not null) yield return startBattle(true);
                        break;
                    case AttackActionType.Skill3:
                        if(gbdata.left.attack3 is not null) yield return startBattle(true);
                        break;
                    case AttackActionType.Buff:
                        if(gbdata.left.buff is not null) yield return startBattle(true);
                        break;
                }
            }
            
            rightUnit = units[i];
            rightUnit.isEnemy = false;
            rightUnit.Flip(-1);
            
            leftUnit = units[ i == 0 ? 1 : 0 ];
            leftUnit.isEnemy = true;
            leftUnit.Flip(1);
            
            if(gbdata.right is not null)
            {
                switch((AttackActionType) attackTypeIndex) {
                    case AttackActionType.Normal:
                        yield return startBattle(true);
                        break;
                    case AttackActionType.Skill1:
                        if(gbdata.right.attack1 is not null) yield return startBattle(false);
                        break;
                    case AttackActionType.Skill2:
                        if(gbdata.right.attack2 is not null) yield return startBattle(false);
                        break;
                    case AttackActionType.Skill3:
                        if(gbdata.right.attack3 is not null) yield return startBattle(false);
                        break;
                    case AttackActionType.Buff:
                        if(gbdata.right.buff is not null) yield return startBattle(false);
                        break;
                }
            }
        }
        
        Time.timeScale = scaleTime;
    }


    #region SKILL UNIT EXCEPTION ON CELL
    private static readonly HashSet<(string, int)> EXCEPTION_SKILL_SET = new HashSet<(string, int)>
    {
        ("U-05", 1), ("U-18", 1), ("U-51", 1), ("U-71", 1),
        ("U-18", 2), ("U-76", 2), ("U-79", 2), ("U-72", 2), ("U-82", 2),
        ("U-52", 2), ("U-71", 2), ("U-86", 2), ("U-51", 2),
        ("U-52", 3), ("U-81", 3), ("U-47", 3), ("U-73", 3),
        ("U-74", 3), ("U-83", 3), ("U-84", 3),
        ("U-76", 4), ("U-68", 4)
    };

    [Button]
    private void ActionExceptionUnitOnCell()
    {
        StartCoroutine(StartBattleExceptionUnitOnCell());
    }
    private IEnumerator StartBattleExceptionUnitOnCell()
    {
        yield return new WaitForSeconds(0f);

        // Gán unit nếu chưa có
        leftUnit ??= units[0];
        rightUnit ??= units[1];

        leftUnit.isEnemy = false;
        rightUnit.isEnemy = true;

        // Xử lý từng unit
        yield return HandleUnitException(leftUnit, attackTypeIndex);
        yield return HandleUnitException(rightUnit, attackTypeIndex);
    }

// Hàm xử lý ngoại lệ cho từng unit
    private IEnumerator HandleUnitException(BattleUnit unit, int attackIndex)
    {
        var keyValuePair = (unit.UnitConfig.unitInfo.id, attackIndex);
        Logger.Info("StartBattleExceptionUnitOnCell", $"In Process {unit.UnitConfig.unitInfo.id}/{attackIndex}");
        yield return unit.HandleCaseUnitSkillException(keyValuePair, attackIndex);
    }


  

    #endregion
}
