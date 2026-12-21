using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using NaughtyAttributes;
using Newtonsoft.Json;
using Spine.Unity;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization.Settings;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace Game
{
    public class BattleGuide : MonoBehaviour
    {
        [Button]
        private void ResetAction()
        {
            _peakIndex = -1;
            SetIndexLimit();
            NextAction(0);
        }

        [Button]
        private void PreviousAction()
        {
            stepIndex -= 2;
            if (stepIndex < -1) stepIndex = -1;
            NextAction();
        }

        [Button]
        private void ToNextAction()
        {
            NextAction();
        }
        
        [Button]
        private void ReloadStep()
        {
            NextAction(stepIndex);
        }
        
        [Button]
        private void LoadSpine()
        {

            // print(unitEnemy.transform.GetChild(0).GetChild(1).gameObject);
            Common.LoadScene(GameScenes.Game01);
        }


        public delegate void BattleGuideActionDelegate(int stepIndex);

        public BattleGuideActionDelegate guideAction;

        public BattleGuideArrowDialog arrowDialogPrefab;


        [SerializeField] private GameObject backCover;
        [SerializeField] private GameObject touchCover;
        [SerializeField] private GameObject dragArea;
        [SerializeField] private GameObject unitEnemy;

        [Header("Rune Panel")] [SerializeField]
        private GameObject RunePanel;

        [SerializeField] private GameObject RunePanelImage1;
        [SerializeField] private GameObject RunePanelImage2;
        [SerializeField] private BattleGuideButton RunePanelButton;
        [SerializeField] private TextMeshProUGUI RunePanelTitle;

        [Header("Instruction Panel")] [SerializeField]
        private GameObject InstructionPanel;

        [SerializeField] private BattleGuideButton InstructionButton;
        [SerializeField] private GameObject InstructionBg;
        [SerializeField] private BattleGuideDot InstructionDot;
        [SerializeField] private GameObject InstructionBgScene1;
        [SerializeField] private GameObject InstructionBgScene1ElementCircle;
        [SerializeField] private GameObject InstructionBgScene1Unit;
        [SerializeField] private GameObject InstructionBgScene1Terrain;
        [SerializeField] private TextMeshProUGUI InstructionBgScene1Text;
        [SerializeField] private GameObject InstructionBgScene2;
        [SerializeField] private GameObject InstructionBgScene2Rune;
        [SerializeField] private GameObject InstructionBgScene2Unit;
        [SerializeField] private GameObject InstructionBgScene2Egg;
        [SerializeField] private GameObject InstructionBgScene2Building;
        [SerializeField] private TextMeshProUGUI InstructionBgScene2BuildingText1;
        [SerializeField] private TextMeshProUGUI InstructionBgScene2BuildingText2;
        [SerializeField] private TextMeshProUGUI InstructionBgScene2Text;
        [SerializeField] private GameObject InstructionBgScene3;
        [SerializeField] private TextMeshProUGUI InstructionBgScene3Text;
        [SerializeField] private TextMeshProUGUI InstructionBgScene3starDialText;
        [SerializeField] private TextMeshProUGUI InstructionBgScene3moonDialText;
        [SerializeField] private TextMeshProUGUI InstructionBgScene3sunDialText;
        [SerializeField] private TextMeshProUGUI InstructionBgScene3skill1Name;
        [SerializeField] private TextMeshProUGUI InstructionBgScene3skill1Desc;
        [SerializeField] private TextMeshProUGUI InstructionBgScene3skill2Name;
        [SerializeField] private TextMeshProUGUI InstructionBgScene3skill2Desc;
        [SerializeField] private TextMeshProUGUI InstructionBgScene3skill3Name;
        [SerializeField] private TextMeshProUGUI InstructionBgScene3skill3Desc;

        [Header("Chat Panel")] 
        [SerializeField] private GameObject chatPanel;
        [SerializeField] private TextMeshProUGUI chatText;
        [SerializeField] private BattleGuideDot chatDot;
        [SerializeField] private GameObject chatNext;
        [SerializeField] private GameObject chatNextArrow;
        
        [Header("Common")]
        [SerializeField] private BattleGuideButton battleGuideButtonPrefab;
        [SerializeField] private GameObject cellSelectedTiles;

        [HideInInspector] public bool isGoblin = true;

        [Header("GoblinSpine")] 
        [SerializeField] private GameObject skeletonUnitPrefab;
        private GameObject _goblinGO;
        private SpineAnimator _goblinSpineAnimator;
        private SkeletonGraphic _goblinSkeletonGraphic;
        private string _currentAnimation = null;
        private bool _animationLoop;
        private bool _loadSpineSuccess;
        
        public Transform goblinTrans;

        [Header("UI")]
        [HideInInspector] public int stepIndex = -1;
        private List<GameObject> arrowDialogs = new List<GameObject>();
        private List<GameObject> buttons = new List<GameObject>();
        private Vector3 _fireCellPosition = Vector3.zero;
        private int _cardIndex = 0;
        private bool _isTouchToNext = true;
        private string _langCode = "en";
        private int _minIndex = -1;
        private int _maxIndex = -1;
        private int _peakIndex = -1;
        private int _animationFlag = 0;
        private int _arrowMoveDistance = 40;
        private float _arrowMoveDuration = 0.3f;

        private BattleGuideData _guideData;
        public BattleGuideData GuideData
        {
            get
            {
                if (_guideData is not null) return _guideData;
                var jsonFile = Resources.Load($"Jsons/Guide") as TextAsset;
                if (jsonFile == null || string.IsNullOrEmpty(jsonFile.text))
                {
                    _guideData = new BattleGuideData()
                    {
                        initCells = new Dictionary<string, string>(),
                        transcript = new Dictionary<string, BattleGuideTranscriptData>()
                    };
                    return _guideData;
                }
                _guideData = JsonConvert.DeserializeObject<BattleGuideData>(jsonFile.text) ?? new BattleGuideData();
                _guideData.initCells ??= new Dictionary<string, string>();
                _guideData.transcript ??= new Dictionary<string, BattleGuideTranscriptData>();
                return _guideData;
            }
        }

        [Header("ClonedObject")] 
        public GameObject arrowDrawerPrefab;
        
        private enum GoblinAnimation{
            DanhTrong,
            KichDong,
            KhoHieu,
            HaoHung,
            BuonBa,
            NghiNgo
        }
        
        private void Start()
        {
            _langCode = LocalizationSettings.SelectedLocale is not null
                ? LocalizationSettings.SelectedLocale.Identifier.Code
                : "en";
            
            if (_goblinGO == null)
            {
                StartCoroutine(IE_InitGoblinSpine(isGoblin));
            }
        }

        public void SetArrowDialogPosition(Vector3 pos, bool removeZ = true)
        {
            var first = arrowDialogs.FirstOrDefault();
            if (first == null) return;
            var newPosition = new Vector3(pos.x, pos.y);
            first.transform.position = removeZ ? newPosition : pos;
        }
        

        public void SetFireCellPosition(Vector3 pos)
        {
            _fireCellPosition = new Vector3(pos.x, pos.y + 0.75f);

            // var obj = arrowDialogs[0];
            // obj.transform.position = _fireCellPosition;
        }

        public void SetCardIndex(int cardIndex)
        {
            _cardIndex = cardIndex;
        }

        private void SetIndexLimit(int min = -1, int max = -1)
        {
            _minIndex = min;
            _maxIndex = max;
        }
        
        private string GetText(string key)
        {
            if(!GuideData.transcript.ContainsKey(key)) return $"ERROR NO KEY FOUND: {key}";

            var item = GuideData.transcript[key];
            
            
            if(!item.content.ContainsKey(_langCode)) return $"ERROR NO CONTENT WITH LANGUAGE CODE: {_langCode}";
            
            return item.content[_langCode].ToString();
        }

        private void ResetToDefault()
        {
            if (chatPanel != null) chatPanel.SetActive(false);
            if (chatNext != null) chatNext.SetActive(false);
            ClearArrowDialog();
            ClearButtons();
            if (dragArea != null) dragArea.SetActive(false);
            if (unitEnemy != null)
            {
                unitEnemy.SetActive(false);
                if (unitEnemy.transform.childCount > 0) unitEnemy.transform.GetChild(0).gameObject.SetActive(false);
                if (unitEnemy.transform.childCount > 1) unitEnemy.transform.GetChild(1).gameObject.SetActive(false);
            }
            if (InstructionPanel != null) InstructionPanel.SetActive(false);
            if (RunePanel != null) RunePanel.SetActive(false);
            if (backCover != null) backCover.SetActive(false);
            if (cellSelectedTiles != null) cellSelectedTiles.gameObject.SetActive(false);
            AllowTouchEverywhere(true);
        }

        private void AllowTouchEverywhere(bool isAllow, bool touchToNext = true)
        {
            if (touchCover != null) touchCover.SetActive(isAllow);
            _isTouchToNext = touchToNext;
        }

        public event Action<int> OnActionChange;
        
        public void NextAction(int forceStepIndex = -1, Action onComplete = null)
        {
            if (forceStepIndex >= 0) stepIndex = forceStepIndex;
            else stepIndex++;
            // if (stepIndex > 28) return;
            if ((_minIndex >= 0 && stepIndex < _minIndex) || (_maxIndex >= 0 && stepIndex > _maxIndex))
                stepIndex = _minIndex;

            ResetToDefault();

            if (_peakIndex < stepIndex)
            {
                _peakIndex = stepIndex;
            }

            print($"Show Step: {stepIndex} {_peakIndex}");
            
            var position = new Vector3(0, 0);
            
            switch (stepIndex)
            {
                #region STAGE 1: Game battle tutorial (0 - 26)
                case 0: //show page 0
                    SoundManager.Instance?.PlaySfx(SfxClips.Paper);
                    if (backCover != null) backCover.SetActive(true);
                    // SetIndexLimit(0, 2);
                    ShowChat(GetText("STILLFRAME 1.1"), 0, 0);
                    SetGoblinAnimation("DanhTrong", true);
                    break;
                case 1: //show page 1
                    NextAction(3);
                    // backCover.SetActive(true);
                    // ShowChat(GetText("STILLFRAME 1.2"), 1, 3);
                    // SetGoblinAnimation("HaoHung", true);
                    break;
                case 2: //show page 2
                    backCover.SetActive(true);
                    ShowChat(GetText("STILLFRAME 1.3"), 2, 3);
                    break;
                case 3:
                    AllowTouchEverywhere(false);
                    ShowArrowDialog(GetText("BOX 1"), new Vector3(100,100), anchorPreset: MyExtensions.AnchorPreset.TopLeft);
                    break;
                case 4:
                    AllowTouchEverywhere(false);
                    
                    dragArea.SetActive(true);
                    if (Common.IsTablet)
                    {
                        var dragRect = dragArea.GetComponent<RectTransform>();
                        dragRect.localScale = new Vector3(1.2f, 1.2f, 1.2f);
                        dragRect.localPosition = new Vector3(-663.3f, dragRect.localPosition.y, dragRect.localPosition.z);
                    }
                    
                    ShowArrowDialog(GetText("BOX 2"), new Vector3(-185, 52));
                    break;
                case 5:
                    backCover.SetActive(true);
                    ShowChat(GetText("STILLFRAME 2"));
                    SetGoblinAnimation("KhoHieu", true);
                    break;
                case 6: // arrow to begin Match
                    AllowTouchEverywhere(true);
                    position = Common.IsTablet ? new Vector3(-276, 329) : new Vector3(-352, 274);
                    ShowArrowDialog(GetText("BOX 2"), position, direction: ArrowDirection.Right, MyExtensions.AnchorPreset.BottomRight, height:300);
                    break;
                case 7:
                    
                    AllowTouchEverywhere(false);
                    break;
                case 8: // element vs terrain - continue button
                    SoundManager.Instance?.PlaySfx(SfxClips.Paper);
                    if (backCover != null) backCover.SetActive(true);
                    AllowTouchEverywhere(false);
                    ShowInstruction(GetText("BOX 5.1"), LanguageKeys.CommonContinueBtn.Text(),
                        new List<GameObject>
                            { InstructionBgScene1, InstructionBgScene1ElementCircle, InstructionBgScene1Terrain }, 0,
                        2);
                    break;
                case 9: // element vs unit - got it button
                    backCover.SetActive(true);
                    AllowTouchEverywhere(false);
                    ShowInstruction(GetText("BOX 5.2"), LanguageKeys.TutorialGotItBtn.Text(),
                        new List<GameObject>
                            { InstructionBgScene1, InstructionBgScene1ElementCircle, InstructionBgScene1Unit }, 1, 2);
                    break;


                case 10: // chat 3 pages
                    NextAction(11);
                    // backCover.SetActive(true);
                    // ShowChat(GetText("STILLFRAME3.1"), 0, 3);
                    // SetGoblinAnimation("KhoHieu", true);
                    break;
                case 11: //show blue blinking
                    backCover.SetActive(true);
                    unitEnemy.SetActive(true);
                    unitEnemy.transform.GetChild(0).gameObject.SetActive(true);
                    StartCoroutine(blinkingBox(unitEnemy.transform.GetChild(0).GetChild(0).gameObject));
                    StartCoroutine(blinkingBox(unitEnemy.transform.GetChild(0).GetChild(1).gameObject));
                    ShowChat(GetText("STILLFRAME3.2"), 1, 3);
                    break;
                case 12: 
                    backCover.SetActive(true);
                    unitEnemy.SetActive(true);
                    unitEnemy.transform.GetChild(1).gameObject.SetActive(true);
                    ShowChat(GetText("STILLFRAME3.3"), 2, 3);
                    break;


                case 13: //wait to show card
                    AllowTouchEverywhere(false);
                    break;


                case 14: //show arrow toward to cards
                    SoundManager.Instance?.PlaySfx(SfxClips.Paper);
                    if (backCover != null) backCover.SetActive(true);
                    ShowArrowDialog(GetText("BOX 7"), position, direction: ArrowDirection.Bottom, MyExtensions.AnchorPreset.BottomCenter);
                    break;
                case 15: //show card detail - GOT IT button
                    backCover.SetActive(true);
                    AllowTouchEverywhere(false);
                    ShowArrowDialog(GetText("BOX 8.1.3"), new Vector3(452, 81), direction: ArrowDirection.Left,
                        height: 331);
                    // ShowArrowDialog(GetText("BOX 8.1.2"), new Vector3(-452, 81), direction: ArrowDirection.Right,
                    //     height: 331);
                    ShowRune(true, LanguageKeys.TutorialGotItBtn.Text(), GetText("BOX 8.1.1"));
                    break;
                case 16: // highlight the right card - Continue button
                    AllowTouchEverywhere(false);
                    ShowArrowDialog(GetText("BOX 10"), new Vector3(452, 81), direction: ArrowDirection.Left);
                    // backCover.SetActive(true);
                    // AllowTouchEverywhere(false);
                    // ShowArrowDialog(GetText("BOX 8.2"), new Vector3(452, 81), direction: ArrowDirection.Left,
                    //     height: 418);
                    // ShowRune(false, LanguageKeys.CommonContinueBtn.Text(), GetText("BOX 8.1.1"));
                    break;
                case 17:
                    backCover.SetActive(true);
                    AllowTouchEverywhere(false);
                    // ShowArrowDialog(GetText("BOX 8.1.3"), new Vector3(452, 81), direction: ArrowDirection.Left,
                    //     height: 331);
                    ShowArrowDialog(GetText("BOX 8.1.2"), new Vector3(-452, 81), direction: ArrowDirection.Right,
                        height: 331);
                    ShowRune(false, LanguageKeys.TutorialGotItBtn.Text(), GetText("BOX 8.1.1"));
                    
                    // backCover.SetActive(true);
                    // AllowTouchEverywhere(false);
                    // ShowArrowDialog(GetText("BOX 8.3"), new Vector3(452, 81), direction: ArrowDirection.Left,
                    //     height: 418);
                    // ShowRune(false, LanguageKeys.TutorialGotItBtn.Text(), GetText("BOX 8.1.1"));
                    break;

                case 18: //wait to show command phase
                    AllowTouchEverywhere(false);
                    ShowArrowDialog(GetText("BOX 12"), new Vector3(452, 81), direction: ArrowDirection.Bottom);
                    break;

                
                
                case 19:
                    NextAction(21);
                    // AllowTouchEverywhere(false);
                    // ShowArrowDialog(GetText("BOX 10"), new Vector3(452, 81), direction: ArrowDirection.Left);
                    break;
                case 20:
                    // AllowTouchEverywhere(false);
                    // ShowArrowDialog(GetText("BOX 12"), new Vector3(452, 81), direction: ArrowDirection.Bottom);
                    break;
                case 21:
                    AllowTouchEverywhere(false,false);
                    position = Common.IsTablet ? new Vector3(-276, 329) : new Vector3(-352, 274);
                    ShowArrowDialog(GetText("BOX 13"), position, direction: ArrowDirection.Right, height:270);
                    break;
              
                //end turn & hide battle guide
                
 
                case 22:
                    StartCoroutine(Common.delayCoroutine(2.0f, () =>
                    {
                        if (this != null && stepIndex == 22) NextAction(23);
                    }));
                    break;

                case 23: //drag card skill to hero
                    AllowTouchEverywhere(false);
                    ShowArrowDialog(GetText("BOX 15"), new Vector3(452, 81), direction: ArrowDirection.Top);
                    break;
                case 24: //drag card skill to hero
                    AllowTouchEverywhere(false);
                    ShowArrowDialog(GetText("BOX 17"), new Vector3(452, 81), direction: ArrowDirection.Right);
                    break;
                case 25: //well done ...
                    AllowTouchEverywhere(false);
                    ShowArrowDialog(GetText("BOX 18"), new Vector3(452, 81), direction: ArrowDirection.Right, width:600, height: 300);
                    break;
                
                
                case 26:
                    StartCoroutine(Common.delayCoroutine(2.0f, () =>
                    {
                        if (this != null && stepIndex == 26) NextAction(27);
                    }));
                    break;

                case 27: // show instruction about unit kill
                {
                    SoundManager.Instance?.PlaySfx(SfxClips.Paper);
                    if (backCover != null) backCover.SetActive(true);
                    AllowTouchEverywhere(false);
                    ShowInstruction(GetText("UNIT-SKILL"), LanguageKeys.TutorialGotItBtn.Text(),
                        new List<GameObject>
                            { InstructionBgScene3 }, 0,
                        0);
                    var uc05 = Common.RuneInfoData?.unitShards?.FirstOrDefault(x => x.id == "UC-05");
                    var uc07 = Common.RuneInfoData?.unitShards?.FirstOrDefault(x => x.id == "UC-07");
                    var uc09 = Common.RuneInfoData?.unitShards?.FirstOrDefault(x => x.id == "UC-09");
                    if (InstructionBgScene3starDialText != null && uc05?.LocaleDisplayData != null)
                        InstructionBgScene3starDialText.text = uc05.LocaleDisplayData.name;
                    if (InstructionBgScene3moonDialText != null && uc07?.LocaleDisplayData != null)
                        InstructionBgScene3moonDialText.text = uc07.LocaleDisplayData.name;
                    if (InstructionBgScene3sunDialText != null && uc09?.LocaleDisplayData != null)
                        InstructionBgScene3sunDialText.text = uc09.LocaleDisplayData.name;

                    var skill1 = Common.unitInfoData?.unitSkills?.FirstOrDefault(x => x.id == "S-168");
                    var skill2 = Common.unitInfoData?.unitSkills?.FirstOrDefault(x => x.id == "S-169");
                    var skill3 = Common.unitInfoData?.unitSkills?.FirstOrDefault(x => x.id == "S-170");
                    if (skill1?.LocaleDisplayData != null)
                    {
                        if (InstructionBgScene3skill1Name != null) InstructionBgScene3skill1Name.text = skill1.LocaleDisplayData.name;
                        if (InstructionBgScene3skill1Desc != null) InstructionBgScene3skill1Desc.text = skill1.LocaleDisplayData.desc;
                    }
                    if (skill2?.LocaleDisplayData != null)
                    {
                        if (InstructionBgScene3skill2Name != null) InstructionBgScene3skill2Name.text = skill2.LocaleDisplayData.name;
                        if (InstructionBgScene3skill2Desc != null) InstructionBgScene3skill2Desc.text = skill2.LocaleDisplayData.desc;
                    }
                    if (skill3?.LocaleDisplayData != null)
                    {
                        if (InstructionBgScene3skill3Name != null) InstructionBgScene3skill3Name.text = skill3.LocaleDisplayData.name;
                        if (InstructionBgScene3skill3Desc != null) InstructionBgScene3skill3Desc.text = skill3.LocaleDisplayData.desc.Replace("pB", skill3.pB1.ToString());
                    }
                }
                    break;
                
                case 28: //now you learn ...
                    SoundManager.Instance?.PlaySfx(SfxClips.Paper);
                    AllowTouchEverywhere(true);
                    if (backCover != null) backCover.SetActive(true);
                    ShowChat(GetText("STILLFRAME 6"));
                    SetGoblinAnimation("KhoHieu", true);
                    break;
                
                case 29: //continue after die
                    AllowTouchEverywhere(false);
                    break;
                
                
                
                
                case 30: //continue after victory
                    AllowTouchEverywhere(false);

                    position = new Vector3(0, -320);

                    if (Common.IsTablet)
                    {
                        position = new Vector3(0,-500);
                    }
          
                    ShowButton(LanguageKeys.CommonContinueBtn.Text(), position);
                    break;

                case 31: //continue after die
                    AllowTouchEverywhere(false);
                    break;
                #endregion

                
                #region STAGE 4: Show base scene's instructions (30 - 34)
                // case 30:
                //     backCover.SetActive(true);
                //     AllowTouchEverywhere(false);
                //     ShowInstruction(GetText("BOX 11.1"), LanguageKeys.CommonContinueBtn.Text(),
                //         new List<GameObject> { InstructionBgScene2, InstructionBgScene2Rune }, 0, 4);
                //     break;
                // case 31:
                //     backCover.SetActive(true);
                //     AllowTouchEverywhere(false);
                //     ShowInstruction(GetText("BOX 11.2"), LanguageKeys.CommonContinueBtn.Text(),
                //         new List<GameObject> { InstructionBgScene2, InstructionBgScene2Unit }, 1, 4);
                //     break;
                // case 32:
                //     backCover.SetActive(true);
                //     AllowTouchEverywhere(false);
                //     ShowInstruction(GetText("BOX 11.3"), LanguageKeys.CommonContinueBtn.Text(),
                //         new List<GameObject> { InstructionBgScene2, InstructionBgScene2Egg }, 2, 4);
                //     break;
                // case 33:
                //     backCover.SetActive(true);
                //     AllowTouchEverywhere(false);
                //     ShowInstruction(GetText("BOX 11.4.1"), LanguageKeys.TutorialGotItBtn.Text(),
                //         new List<GameObject> { InstructionBgScene2, InstructionBgScene2Building }, 3, 4);
                //     InstructionBgScene2BuildingText1.text = GetText("BOX 11.4.2");
                //     InstructionBgScene2BuildingText2.text = GetText("BOX 11.4.3");
                //     break;
                //
                // case 34:
                //     AllowTouchEverywhere(false);
                //     break;
                
                #endregion
                
                #region STAGE 5: Show rune equip instructions (35 - 39)
                case 35:
                    backCover.SetActive(true);
                    ShowChat(GetText("STILLFRAME 5.1"));
                    SetGoblinAnimation(GoblinAnimation.DanhTrong.ToString(), true);
                    break;
                case 36:
                    AllowTouchEverywhere(false);
                    backCover.SetActive(true);

                    position = new Vector3(-795, 228);

                    ShowArrowDialog(GetText("BOX 12.1"), position, ArrowDirection.Bottom, MyExtensions.AnchorPreset.BottomRight);
                    break;
                case 37:
                    backCover.SetActive(true);
                    ShowChat(GetText("STILLFRAME 5.2"),0,2);
                    SetGoblinAnimation(GoblinAnimation.KhoHieu.ToString(), true);
                    break;
                case 38:
                    backCover.SetActive(true);
                    ShowChat(GetText("STILLFRAME 5.3"),1,2);
                    SetGoblinAnimation(GoblinAnimation.NghiNgo.ToString(), true);
                    break;
                case 39:
                    AllowTouchEverywhere(true);
                    break;
                #endregion
                
                #region STAGE 6: Show unit select instructions (40 - 46)
                case 40:
                    // AllowTouchEverywhere(false);
                    // backCover.SetActive(true);
                    //
                    // position = new Vector3(-395, -154);
                    // if (Common.IsTablet)
                    // {
                    //     position = new Vector3(0, 0);
                    // }
                    // ShowArrowDialog(GetText("BOX 12.2"), position, ArrowDirection.Right, MyExtensions.AnchorPreset.MiddleRight);
                    break;
                case 41:
                    // AllowTouchEverywhere(false);
                    // backCover.SetActive(true);
                    //
                    // position = new Vector3(653, 0);
                    // if (Common.IsTablet)
                    // {
                    //     position = new Vector3(510, 0);
                    // }
                    //
                    // // ShowArrowDialog(GetText("BOX 12.3"), position, anchorPreset: MyExtensions.AnchorPreset.MiddleLeft);
                    // StartCoroutine(Common.delayCoroutine(0.3f, () =>
                    // {
                    //     ShowArrowDialog(GetText("BOX 12.3"), position, anchorPreset: MyExtensions.AnchorPreset.MiddleLeft);
                    //     // ShowArrowDialog(GetText("BOX 12.3"), position, anchorPreset: MyExtensions.AnchorPreset.MiddleCenter);
                    // }));
                    break;
                case 42:
                    AllowTouchEverywhere(false);
                    // backCover.SetActive(true);
                    break;
                case 43:
                    // backCover.SetActive(true);
                    // AllowTouchEverywhere(false);
                    // position = new Vector3(-1100, 298);
                    // if (Common.IsTablet)
                    // {
                    //     position = new Vector3(0, 0);
                    // }
                    // ShowArrowDialog(GetText("BOX 12.5"), position, ArrowDirection.Right, MyExtensions.AnchorPreset.MiddleRight);
                    break;
                case 44:
                    backCover.SetActive(true);
                    ShowChat(GetText("STILLFRAME 5.4.1"),0,2);
                    SetGoblinAnimation(GoblinAnimation.NghiNgo.ToString(), true);
                    break;
                case 45:
                    backCover.SetActive(true);
                    ShowChat(GetText("STILLFRAME 5.4.2"),1,2);
                    SetGoblinAnimation(GoblinAnimation.NghiNgo.ToString(), true);
                    break;
                case 46:
                    AllowTouchEverywhere(true);
                    break;
                #endregion
                
                //for init nv tan thu (newbie tutorial)
                case 50:
                    AllowTouchEverywhere(true);
                    if (Common.gameConfig?.Tutorial?.Data?.CurrentMissionId == "NV1")
                    {
                        if (backCover != null) backCover.SetActive(true);
                        ShowChat(GetText("INIT-GAME"));
                        SetGoblinAnimation("animation", true);
                    }
                    break;
                case 51:
                    AllowTouchEverywhere(false);
                    break;
                
                //for instruction select 3 units at first of campaign
                case 60:
                {
                    AllowTouchEverywhere(false);
                    ShowArrowDialog(GetText("CAMPAIGN-UNIT"), position, direction: ArrowDirection.Left);
                }
                    break;
                case 61:
                    AllowTouchEverywhere(false);
                    break;
            }

            OnActionChange?.Invoke(stepIndex);
            
            guideAction?.Invoke(stepIndex);
        }

        public void RenderBattleGuideElement(GameObject clonedGameObject)
        {
            var position = new Vector3(0f, 0f, 0f);
            switch (stepIndex)
            {
                case 4:
                    dragArea.SetActive(true);
                    var game01 = clonedGameObject.GetComponent<Game01>();
                    showDragArea( game01.battleCells );
                    break;
                case 14:
                    buttons.Add(clonedGameObject);
                    break;
                case 40:
                    AllowTouchEverywhere(false);
                    backCover.SetActive(true);

                    position = new Vector3(
                        clonedGameObject.GetComponent<RectTransform>().anchoredPosition.x - 260f,
                        clonedGameObject.GetComponent<RectTransform>().anchoredPosition.y + 160f
                    );
                    
                    ShowArrowDialog(GetText("BOX 12.2"), position, ArrowDirection.Right, MyExtensions.AnchorPreset.BottomRight);
                    break;
                case 41:
                    AllowTouchEverywhere(false);
                    backCover.SetActive(true);
                    
                    
                    position = new Vector3(
                        clonedGameObject.GetComponent<RectTransform>().anchoredPosition.x +
                        (Common.IsTablet ? 280f : 220f),
                        0
                    );
                    // HARD CODE: To match with game object animation duration
                    StartCoroutine(Common.delayCoroutine(0.3f, () =>
                    {
                        ShowArrowDialog(GetText("BOX 12.3"), position, anchorPreset: MyExtensions.AnchorPreset.MiddleLeft);
                        
                        // set arrow position to the same as that of cloned object
                        var parent = clonedGameObject.transform.parent.gameObject;
                        
                        arrowDialogs.FirstOrDefault().transform.SetParent(parent.transform.parent);
                
                        clonedGameObject.GetComponent<Button>().onClick.AddListener(() =>
                        {
                            // Destroy(arrowDialog);
                            NextAction();
                        });
                    }));
                    break;
                case 42:
                {
                    position = new Vector3(clonedGameObject.transform.position.x + 0.4f,
                        clonedGameObject.transform.position.y, clonedGameObject.transform.position.z);
                    var dialog = ShowArrowDialog(GetText("BOX 12.4"), position,
                        anchorPreset: MyExtensions.AnchorPreset.MiddleLeft);
                    dialog.transform.position = position;
                }
                    break;
                case 43:
                {
                    AllowTouchEverywhere(false);
                    backCover.SetActive(true);
                    
                    if(Common.IsTablet)
                    {
                        position = new Vector3(clonedGameObject.transform.position.x,
                            clonedGameObject.transform.position.y + 0.4f, clonedGameObject.transform.position.z);
                    }
                    else
                    {
                        position = new Vector3(clonedGameObject.transform.position.x - 3.2f,
                            clonedGameObject.transform.position.y, clonedGameObject.transform.position.z);
                    }
                    
                    var dialog = ShowArrowDialog(GetText("BOX 12.5"), position,
                        Common.IsTablet ? ArrowDirection.Bottom : ArrowDirection.Right,
                        MyExtensions.AnchorPreset.TopCenter);
                    dialog.transform.position = position;
                }
                    break;
                case 60:
                    
                    break;
                default: break;
            }
        }

        private IEnumerator IE_InitGoblinSpine(bool isGoblinSpine = true)
        {
            var skeletonUri = isGoblinSpine ? "Tutorial/Goblin Shaman/Goblin Shaman_SkeletonData.asset" : "Tutorial/GreenGuy/ong da xanh_SkeletonData.asset";

            _goblinGO = Instantiate(skeletonUnitPrefab);
            _goblinGO.SetActive(true);
            
            _goblinGO.transform.SetParent(goblinTrans);
            
            _goblinGO.transform.localPosition = new Vector3(0f, 0f, 0f);
            _goblinGO.transform.localScale = new Vector3(-0.78f, 0.78f, 0.78f);
            
            RectTransform unitRT = _goblinGO.GetComponent<RectTransform>();
            unitRT.anchoredPosition = new Vector2(0f, 0f);
            
            _goblinSkeletonGraphic = _goblinGO.GetComponent<SkeletonGraphic>();
            
            // temp fix for goblin spine not load when start -> add delay 
            yield return new WaitForSeconds(0.1f);
            
            StartCoroutine(Common.loadSkeleton(skeletonUri, onSkeletonLoaded));
        }
        
        private void onSkeletonLoaded(String asset, String data, SkeletonDataAsset skeletonDataAsset)
        {
            // print("------goblinSpineDebug step: " + stepIndex);
            // print("goblinSpineDebug onSkeletonLoaded _currentAnimation" + _currentAnimation);
            _goblinSpineAnimator = new SpineAnimator(skeletonDataAsset, this.transform, true);
            
            _goblinSkeletonGraphic.skeletonDataAsset = _goblinSpineAnimator.skeletonDataAsset;

            // _goblinSpineAnimator.setSkin(0);

            _loadSpineSuccess = true;

            if (_currentAnimation != null)
            {
                SetGoblinAnimation(_currentAnimation,_animationLoop);
            }
        }

        private void SetGoblinAnimation(string anim = "HaoHung", bool loop = true)
        {
            // print("goblinSpineDebug SetGoblinAnimation " +  _loadSpineSuccess);

            if (_loadSpineSuccess && _goblinSkeletonGraphic != null && _goblinSkeletonGraphic.AnimationState != null)
            {
                var animationState = _goblinSkeletonGraphic.AnimationState;
                animationState.SetAnimation(0, anim, loop);
                
                _goblinSpineAnimator?.Reload();

                _currentAnimation = null;
            }
            else
            {
                _currentAnimation = anim;
                _animationLoop = loop;
            }
        }

        private void ShowGuideMask(int index)
        {

        }



        public void Test()
        {

            ShowGuideMask(3);
        }

        public void TouchEverywhereAction()
        {
            print("Touch action");
            if (!_isTouchToNext) return;
            SoundManager.Instance?.PlaySfx(SfxClips.Click);
            NextAction();
        }

        public void ChatNextAction()
        {

            print("ChatNextAction");
            SetIndexLimit();
            stepIndex = _peakIndex;
            NextAction();
        }

        private void ClearArrowDialog()
        {
            foreach (var item in arrowDialogs)
            {
                Destroy(item);
            }

            arrowDialogs.Clear();
        }
        
        private void ClearButtons()
        {
            foreach (var item in buttons)
            {
                Destroy(item);
            }

            buttons.Clear();
        }

        private BattleGuideArrowDialog ShowArrowDialog(string text, Vector3 position,
            ArrowDirection direction = ArrowDirection.Left, MyExtensions.AnchorPreset anchorPreset = MyExtensions.AnchorPreset.MiddleCenter, int width = 584, int height = 212)
        {
            var dialog = Common.duplicateObject(arrowDialogPrefab.gameObject, position, transform)
                .GetComponent<BattleGuideArrowDialog>();
            dialog.gameObject.GetComponent<RectTransform>().SetAnchorPreset(anchorPreset);
            
            dialog.SetText(text, direction, width, height);
            // dialog.GetComponent<RectTransform>().localPosition = position;
            arrowDialogs.Add(dialog.gameObject);
            
            return dialog;
        }

        private BattleGuideButton ShowButton(string text, Vector3 position, MyExtensions.AnchorPreset anchorPreset = MyExtensions.AnchorPreset.MiddleCenter)
        {
            var canvas = new GameObject();
            canvas.name = "BattleGuideButtonCanvas";
            canvas.AddComponent<Canvas>();
            
            var myCanvas = canvas.GetComponent<Canvas>();

            // RENDER MODE
            myCanvas.renderMode = RenderMode.ScreenSpaceCamera;
            var mainCamera = Camera.main ?? GameObject.FindWithTag("MainCamera")?.GetComponent<Camera>();
            if (mainCamera != null) myCanvas.worldCamera = mainCamera;
            
            // SCALE
            var scaler = canvas.AddComponent<CanvasScaler>();
            
            myCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(2796, 1290);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0;
            
            // GRAPHIC RAYCASTER
            canvas.AddComponent<GraphicRaycaster>();
            if (battleGuideButtonPrefab == null) return null;
            var button = Common.duplicateObject(battleGuideButtonPrefab.gameObject, position, canvas.transform)
                .GetComponent<BattleGuideButton>();
            Common.setObjOpacity(button.gameObject, 0);
            
            button.gameObject.GetComponent<RectTransform>().SetAnchorPreset(anchorPreset);
            button.GetComponent<RectTransform>().localPosition = position;
            // buttons.Add(canvas); //prevent clear 

            var blackCover = backCover != null
                ? Instantiate(backCover, canvas.transform).GetComponent<Image>()
                : null;
            if (blackCover != null) blackCover.color = Common.hexColor("000000", 0);

            var currentOpacityValue = 0.0f;
            DOTween.To(
                    () => currentOpacityValue, 
                    x => currentOpacityValue = x, 
                    1.0f, 
                    1)
                .OnUpdate(() =>
                {
                    if (button != null) Common.setObjOpacity(button.gameObject, currentOpacityValue);
                });
            
            button.SetText(text, () =>
            {
                if (blackCover == null)
                {
                    stepIndex = 31;
                    return;
                }
                blackCover.gameObject.SetActive(true);
                print("hello");
                var tween = blackCover.DOColor(Color.black, 1.0f);
                tween.OnComplete(() =>
                {
                    stepIndex = 31;
                });
            });

            return button;
        }

        private void ShowChat(string message, int pageIndex = 0, int totalPage = 0, bool showArrowNext = false)
        {
            chatPanel.SetActive(true);

            chatNext.SetActive(showArrowNext);

            chatText.text = message;
            if (totalPage <= 0)
            {
                chatDot.gameObject.SetActive(false);
                return;
            }

            chatDot.gameObject.SetActive(true);
            chatDot.RenderDot(totalPage);
            chatDot.NextDot(pageIndex);
        }

        private void ShowInstruction(string text, string buttonText, List<GameObject> showGameObjects,
            int pageIndex = 0, int totalPage = 0)
        {
            InstructionPanel.gameObject.SetActive(true);
            InstructionButton.gameObject.SetActive(true);
            //TODO: apply got it translate text here
            InstructionButton.SetText(buttonText, () => { NextAction(); });

            var textObj = showGameObjects.Contains(InstructionBgScene1)
                ? InstructionBgScene1Text
                : (showGameObjects.Contains(InstructionBgScene2) ? InstructionBgScene2Text : InstructionBgScene3Text);
            textObj.text = text;

            var allGameObjects = new List<GameObject>
            {
                InstructionBgScene1, InstructionBgScene1Terrain, InstructionBgScene1Unit,
                InstructionBgScene1ElementCircle, InstructionBgScene2, InstructionBgScene2Egg, InstructionBgScene2Rune,
                InstructionBgScene2Unit, InstructionBgScene2Building, InstructionBgScene3
            };

            foreach (var item in allGameObjects)
            {
                item.SetActive(showGameObjects.Contains(item));
            }

            if (totalPage <= 0)
            {
                InstructionDot.gameObject.SetActive(false);
                return;
            }

            InstructionDot.gameObject.SetActive(true);
            InstructionDot.RenderDot(totalPage);
            InstructionDot.NextDot(pageIndex);
        }

        private void ShowRune(bool firstState, string buttonTitle, string title)
        {
            RunePanel.SetActive(true);
            RunePanelImage1.SetActive(true);
            RunePanelImage2.SetActive(!firstState);
            RunePanelButton.gameObject.SetActive(true);
            RunePanelButton.SetText(buttonTitle, () => { NextAction(); }, true);
            RunePanelTitle.text = title;
        }



        private IEnumerator blinkingBox(GameObject obj)
        {
            if (obj == null) yield break;
            obj.SetActive(true);
            var image = obj.GetComponent<Image>();
            if (image == null) yield break;

            while (obj != null && obj.activeSelf && image != null)
            {
                var tween = image.DOFade(0.3f, 0.3f);
                yield return tween.WaitForCompletion();

                if (obj == null || !obj.activeSelf || image == null) break;

                var tween2 = image.DOFade(0.5f, 0.3f);
                yield return tween2.WaitForCompletion();
            }
        }

        private void showDragArea(List<BattleCell> battleCells)
        {
            var uiCamera = Camera.main;
            if (uiCamera == null || battleCells == null || dragArea == null) return;
            var objectA = battleCells.FirstOrDefault(x => x.location == new RSPoint(-6, 1));
            var objectB = battleCells.FirstOrDefault(x => x.location == new RSPoint(-6, -1));
            var objectC = battleCells.FirstOrDefault(x => x.location == new RSPoint(-1, 0));
            var objectD = battleCells.FirstOrDefault(x => x.location == new RSPoint(-1, -1));
            if (objectA == null || objectB == null || objectC == null || objectD == null) return;
            var imageRectTransform = dragArea.GetComponent<RectTransform>();

            
            // Step 1: Calculate the world positions of all four objects
            var worldPositions = new Vector3[4];
            var xspan = Common.IsTablet ? 1.9f : 1.5f;
            var yspan = Common.IsTablet ? 1.2f : 1.0f;
            
            print($"xspan: {xspan} yspan: {yspan}");
            
            worldPositions[0] = objectA.transform.position + new Vector3(-xspan, yspan);
            worldPositions[1] = objectB.transform.position + new Vector3(-xspan, -yspan);
            worldPositions[2] = objectC.transform.position + new Vector3(xspan, yspan);
            worldPositions[3] = objectD.transform.position + new Vector3(xspan, -yspan);

            // Step 2: Convert the world positions to screen positions
            var screenPositions = new Vector3[4];
            for (var i = 0; i < 4; i++)
            {
                screenPositions[i] = Camera.main.WorldToScreenPoint(worldPositions[i]);
            }

            // Step 3: Calculate the bounding box in screen space
            var minX = Mathf.Min(screenPositions[0].x, screenPositions[1].x, screenPositions[2].x, screenPositions[3].x);
            var maxX = Mathf.Max(screenPositions[0].x, screenPositions[1].x, screenPositions[2].x, screenPositions[3].x);
            var minY = Mathf.Min(screenPositions[0].y, screenPositions[1].y, screenPositions[2].y, screenPositions[3].y);
            var maxY = Mathf.Max(screenPositions[0].y, screenPositions[1].y, screenPositions[2].y, screenPositions[3].y);

            var screenWidth = maxX - minX;
            var screenHeight = maxY - minY;

            // Step 4: Adjust the width and height of the UI Image to cover the bounding box
            // var sizeDelta = imageRectTransform.sizeDelta;
            // sizeDelta.x = screenWidth;
            // sizeDelta.y = screenHeight;
            // imageRectTransform.sizeDelta = sizeDelta;

            // Step 5: Calculate the center in screen space
            var screenCenter = new Vector3((minX + maxX) / 2, (minY + maxY) / 2, 0);

            // Step 6: Convert the screen center to local position within the RectTransform's parent
            Vector2 localPoint;
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)imageRectTransform.parent, screenCenter, uiCamera, out localPoint);

            // Step 7: Set the local position of the RectTransform to the calculated local point
            imageRectTransform.localPosition = localPoint;
        }

        public void ShowDragArrow(Vector3 startPos, Vector3 midPos, Vector3 endPos, string sortingLayer)
        {
            ShowDragArrow(startPos, midPos, endPos, sortingLayer, sortingLayer);
        }
        
        public void ShowDragArrow(Vector3 startPos, Vector3 midPos, Vector3 endPos, string lineSortingLayer = "Unit", string headSortingLayer = "CellB1")
        {
            if (arrowDrawerPrefab == null) return;
            var arrow = Common.duplicateObject(arrowDrawerPrefab);
            arrowDialogs.Add(arrow);
            var arrowDrawer = arrow.GetComponent<ArrowDrawer>();
            if (arrowDrawer == null) return;
            arrowDrawer.startPoint.transform.position = startPos;
            arrowDrawer.endPoint.transform.position = endPos;
            arrowDrawer.controlPoint.position = midPos;
            
            arrowDrawer.SetSortingLayer(lineSortingLayer, headSortingLayer);
        }

        public void ShowSelectedTile(BattleCell cell)
        {
            if (cellSelectedTiles == null || cell == null) return;
            cellSelectedTiles.gameObject.SetActive(true);
            var scale = Common.IsTablet ? 87 : 67;
            cellSelectedTiles.transform.localScale = new Vector3(scale, scale, 1);
            cellSelectedTiles.transform.position = cell.transform.position;
            
            for (var i = 0; i < cellSelectedTiles.transform.childCount; i++)
            {
                var item = cellSelectedTiles.transform.GetChild(i).gameObject.GetComponent<SkeletonAnimation>();
                if (item == null) continue;
                var meshRenderer = item.GetComponent<MeshRenderer>();
                if (meshRenderer == null) continue;
                var layerName = item.name == "Front" ? cell.LayerName.Replace("Cell", "Rune") : cell.LayerName;
                meshRenderer.sortingLayerName = layerName;
            }
        }
    }
}






