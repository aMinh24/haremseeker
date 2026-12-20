using System.Collections.Generic;
using DG.Tweening;
using HaremSeeker.View3D;
using UnityEngine;

namespace HaremSeeker.UI
{
    /// <summary>
    /// UI-08 Battle HUD overlaid on live 20-Hex 3D Arena with Energy orb, 4 DOTween-fanned Dual-Cards,
    /// Enemy Intent badges, Ally HP/Block bars, ENV_TOWER countdown, reshuffle, and End Turn resolution.
    /// </summary>
    public class BattleHudController : MonoBehaviour
    {
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private TMPro.TextMeshProUGUI turnPillText;
        [SerializeField] private TMPro.TextMeshProUGUI towerText;
        [SerializeField] private TMPro.TextMeshProUGUI combatLogText;
        [SerializeField] private UnityEngine.UI.Button speedButton;
        [SerializeField] private TMPro.TextMeshProUGUI speedLabel;
        [SerializeField] private UnityEngine.UI.Button cutsceneButton;
        [SerializeField] private TMPro.TextMeshProUGUI cutsceneLabel;
        [SerializeField] private UnityEngine.UI.Button perfButton;
        [SerializeField] private UnityEngine.UI.Button settingsButton;
        [SerializeField] private UnityEngine.UI.Button endTurnButton;
        [SerializeField] private TMPro.TextMeshProUGUI energyText;
        [SerializeField] private UnityEngine.UI.Image energyOrbImage;
        [SerializeField] private TMPro.TextMeshProUGUI deckCountText;
        [SerializeField] private TMPro.TextMeshProUGUI discardCountText;
        [SerializeField] private DualCardView[] handCards = new DualCardView[4];

        [Header("Enemy HUD Badges (3)")]
        [SerializeField] private GameObject[] enemyHudRoots = new GameObject[3];
        [SerializeField] private UnityEngine.UI.Image[] enemyHpFills = new UnityEngine.UI.Image[3];
        [SerializeField] private TMPro.TextMeshProUGUI[] enemyHpTexts = new TMPro.TextMeshProUGUI[3];
        [SerializeField] private TMPro.TextMeshProUGUI[] enemyIntentTexts = new TMPro.TextMeshProUGUI[3];
        [SerializeField] private UnityEngine.UI.Image[] enemyIntentIcons = new UnityEngine.UI.Image[3];

        [Header("Ally HUD Badges (3)")]
        [SerializeField] private UnityEngine.UI.Image[] allyHpFills = new UnityEngine.UI.Image[3];
        [SerializeField] private UnityEngine.UI.Image[] allyBlockFills = new UnityEngine.UI.Image[3];
        [SerializeField] private TMPro.TextMeshProUGUI[] allyStatusTexts = new TMPro.TextMeshProUGUI[3];

        private UINavigationController _nav;
        private GrayboxBackdropRig _rig;
        private List<EnemyDef> _enemies;
        private int[] _enemyHp = new int[3];
        private int[] _enemyBlk = new int[3];
        private int[] _allyHp = { 140, 98, 104 };
        private int[] _allyMaxHp = { 140, 98, 104 };
        private int[] _allyBlk = { 8, 4, 6 };

        private int _turn = 1;
        private int _energy = 3;
        private const int MaxEnergy = 3;
        private int _towerCountdown = 3;
        private int _cardsPlayed = 0;
        private int _speed = 1;
        private bool _cutsceneOn = true;

        private readonly List<CardDef> _drawPile = new List<CardDef>();
        private readonly List<CardDef> _discardPile = new List<CardDef>();
        private readonly CardDef[] _hand = new CardDef[4];

        public void WireRefs(
            CanvasGroup cg, TMPro.TextMeshProUGUI turnPill, TMPro.TextMeshProUGUI tower, TMPro.TextMeshProUGUI log,
            UnityEngine.UI.Button spdBtn, TMPro.TextMeshProUGUI spdLbl,
            UnityEngine.UI.Button csBtn, TMPro.TextMeshProUGUI csLbl,
            UnityEngine.UI.Button perfBtn, UnityEngine.UI.Button setBtn, UnityEngine.UI.Button endBtn,
            TMPro.TextMeshProUGUI energyTxt, UnityEngine.UI.Image energyOrb,
            TMPro.TextMeshProUGUI deckTxt, TMPro.TextMeshProUGUI discTxt,
            DualCardView[] cards,
            GameObject[] eRoots, UnityEngine.UI.Image[] eFills, TMPro.TextMeshProUGUI[] eHpTxts,
            TMPro.TextMeshProUGUI[] eIntTxts, UnityEngine.UI.Image[] eIntIcons,
            UnityEngine.UI.Image[] aHpFills, UnityEngine.UI.Image[] aBlkFills, TMPro.TextMeshProUGUI[] aStatTxts)
        {
            canvasGroup = cg; turnPillText = turnPill; towerText = tower; combatLogText = log;
            speedButton = spdBtn; speedLabel = spdLbl; cutsceneButton = csBtn; cutsceneLabel = csLbl;
            perfButton = perfBtn; settingsButton = setBtn; endTurnButton = endBtn;
            energyText = energyTxt; energyOrbImage = energyOrb;
            deckCountText = deckTxt; discardCountText = discTxt;
            handCards = cards;
            enemyHudRoots = eRoots; enemyHpFills = eFills; enemyHpTexts = eHpTxts;
            enemyIntentTexts = eIntTxts; enemyIntentIcons = eIntIcons;
            allyHpFills = aHpFills; allyBlockFills = aBlkFills; allyStatusTexts = aStatTxts;
        }

        public void Initialize(UINavigationController nav, GrayboxBackdropRig rig)
        {
            _nav = nav;
            _rig = rig;
            BindBtn(speedButton, ToggleSpeed);
            BindBtn(cutsceneButton, ToggleCutscene);
            BindBtn(perfButton, () => _nav?.TogglePerfHud());
            BindBtn(settingsButton, () => _nav?.OpenSettingsModal());
            BindBtn(endTurnButton, ResolveEndTurn);
        }

        public void Show()
        {
            ResetBattleState();
            UITweenHelper.FadeInPanel(canvasGroup, 0.25f);
            if (energyOrbImage != null) UITweenHelper.PulseScale(energyOrbImage.transform, 1.06f, 1.1f);
            if (endTurnButton != null) UITweenHelper.PulseScale(endTurnButton.transform, 1.04f, 1.3f);
            RefreshAll(false);
        }

        public void Hide()
        {
            UITweenHelper.FadeOutPanel(canvasGroup, 0.16f);
        }

        private void ResetBattleState()
        {
            _enemies = DemoUIDataCatalog.CreateBattleEnemies();
            for (int i = 0; i < 3; i++)
            {
                _enemyHp[i] = _enemies[i].maxHp;
                _enemyBlk[i] = 0;
                if (_rig != null) _rig.SetEnemyAlive(i, true);
            }
            _allyMaxHp = new[] { 140, 98, 104 };
            _allyHp = new[] { 140, 98, 104 };
            _allyBlk = new[] { 8, 4, 6 };

            _turn = 1;
            _energy = MaxEnergy;
            _towerCountdown = 3;
            _cardsPlayed = 0;

            _drawPile.Clear();
            _discardPile.Clear();
            _drawPile.AddRange(DemoUIDataCatalog.Cards);
            DrawFreshHand();
            SetLog("PLAYER TURN  •  Tap a Dual-Card to cast!");
        }

        private void DrawFreshHand()
        {
            for (int i = 0; i < _hand.Length; i++)
            {
                if (_drawPile.Count == 0 && _discardPile.Count > 0)
                {
                    _drawPile.AddRange(_discardPile);
                    _discardPile.Clear();
                    SetLog("DECK RESHUFFLED!");
                }
                if (_drawPile.Count > 0)
                {
                    _hand[i] = _drawPile[0];
                    _drawPile.RemoveAt(0);
                }
                else
                {
                    _hand[i] = null;
                }
            }
        }

        private void OnPlayCard(int slot)
        {
            CardDef card = _hand[slot];
            if (card == null) return;
            if (_energy < card.cost)
            {
                if (energyOrbImage != null) UITweenHelper.ShakeHit(energyOrbImage.transform, 10f, 0.2f);
                SetLog($"Need {card.cost} Energy!");
                return;
            }

            _energy -= card.cost;
            _cardsPlayed++;
            _discardPile.Add(card);
            _hand[slot] = null;

            string fx = "";
            if (card.mockDmg > 0)
            {
                if (card.mockAoe)
                {
                    for (int i = 0; i < 3; i++) DamageEnemy(i, card.mockDmg);
                    fx += $"AoE -{card.mockDmg} ";
                }
                else
                {
                    int target = FindFirstLivingEnemy();
                    if (target >= 0) DamageEnemy(target, card.mockDmg);
                    fx += $"-{card.mockDmg} DMG ";
                }
                _rig?.PlayAllyActionPulse(1);
            }
            if (card.mockBlk > 0)
            {
                for (int i = 0; i < 3; i++) _allyBlk[i] += card.mockBlk;
                fx += $"+{card.mockBlk} BLK ";
                _rig?.PlayAllyActionPulse(0);
            }
            if (card.mockHeal > 0)
            {
                for (int i = 0; i < 3; i++) _allyHp[i] = Mathf.Min(_allyMaxHp[i], _allyHp[i] + card.mockHeal);
                fx += $"+{card.mockHeal} HP";
                _rig?.PlayAllyActionPulse(2);
            }

            SetLog($"Played {card.title}! {fx}".Trim());
            RefreshAll(true);
            CheckEndCondition();
        }

        private void DamageEnemy(int idx, int rawDmg)
        {
            if (_enemyHp[idx] <= 0) return;
            int rem = rawDmg;
            if (_enemyBlk[idx] > 0)
            {
                int absorbed = Mathf.Min(_enemyBlk[idx], rem);
                _enemyBlk[idx] -= absorbed;
                rem -= absorbed;
            }
            _enemyHp[idx] = Mathf.Max(0, _enemyHp[idx] - rem);
            _rig?.PlayEnemyHitShake(idx);
            if (_enemyHp[idx] == 0) _rig?.SetEnemyAlive(idx, false);
        }

        private int FindFirstLivingEnemy()
        {
            for (int i = 0; i < 3; i++)
                if (_enemyHp[i] > 0) return i;
            return -1;
        }

        private void ResolveEndTurn()
        {
            // Discard remaining hand
            for (int i = 0; i < _hand.Length; i++)
            {
                if (_hand[i] != null) _discardPile.Add(_hand[i]);
                _hand[i] = null;
            }

            // Enemy intents execute
            int totalEnemyDmg = 0;
            for (int i = 0; i < 3; i++)
            {
                if (_enemyHp[i] <= 0) continue;
                EnemyDef e = _enemies[i];
                int step = (_turn - 1) % e.intentDamages.Length;
                totalEnemyDmg += e.intentDamages[step];
                _enemyBlk[i] = e.intentBlocks[step];
            }

            // ENV_TOWER countdown zap
            _towerCountdown--;
            string towerMsg = "";
            if (_towerCountdown <= 0)
            {
                totalEnemyDmg += 6;
                _towerCountdown = 3;
                towerMsg = " + TOWER ZAP 6!";
            }

            // Apply damage distributed across front ally first
            int rem = totalEnemyDmg;
            for (int i = 0; i < 3 && rem > 0; i++)
            {
                if (_allyBlk[i] > 0)
                {
                    int ab = Mathf.Min(_allyBlk[i], rem);
                    _allyBlk[i] -= ab;
                    rem -= ab;
                }
                if (rem > 0)
                {
                    int hit = Mathf.Min(_allyHp[i], rem);
                    _allyHp[i] -= hit;
                    rem -= hit;
                    if (hit > 0) break;
                }
            }

            _turn++;
            _energy = MaxEnergy;
            DrawFreshHand();
            SetLog($"Enemy Turn: -{totalEnemyDmg} DMG{towerMsg}");
            RefreshAll(true);
            CheckEndCondition();
        }

        private void CheckEndCondition()
        {
            bool anyEnemy = _enemyHp[0] > 0 || _enemyHp[1] > 0 || _enemyHp[2] > 0;
            bool anyAlly = _allyHp[0] > 0 || _allyHp[1] > 0 || _allyHp[2] > 0;
            if (!anyEnemy)
                _nav?.ShowResultModal(true, _turn, 1, _cardsPlayed);
            else if (!anyAlly)
                _nav?.ShowResultModal(false, _turn, 0, _cardsPlayed);
        }

        private void ToggleSpeed()
        {
            _speed = _speed == 1 ? 2 : 1;
            Time.timeScale = _speed;
            if (speedLabel != null) speedLabel.text = $"x{_speed}";
        }

        private void ToggleCutscene()
        {
            _cutsceneOn = !_cutsceneOn;
            if (cutsceneLabel != null) cutsceneLabel.text = _cutsceneOn ? "FX ON" : "FX OFF";
        }

        private void RefreshAll(bool animate)
        {
            if (turnPillText != null) turnPillText.text = $"TURN {_turn}  •  PLAYER";
            if (towerText != null) towerText.text = $"TOWER: {_towerCountdown}";
            if (energyText != null) energyText.text = $"{_energy}/{MaxEnergy}";
            if (deckCountText != null) deckCountText.text = _drawPile.Count.ToString();
            if (discardCountText != null) discardCountText.text = _discardPile.Count.ToString();

            for (int i = 0; i < 3; i++)
            {
                bool alive = _enemyHp[i] > 0;
                if (enemyHudRoots[i] != null) enemyHudRoots[i].SetActive(alive);
                if (!alive || _enemies == null) continue;
                EnemyDef e = _enemies[i];
                int step = (_turn - 1) % e.intentDamages.Length;
                int intentDmg = e.intentDamages[step];
                int intentBlk = e.intentBlocks[step];
                if (enemyHpTexts[i] != null) enemyHpTexts[i].text = $"{_enemyHp[i]}/{e.maxHp}";
                if (enemyHpFills[i] != null)
                {
                    if (animate) UITweenHelper.AnimateFill(enemyHpFills[i], (float)_enemyHp[i] / e.maxHp, 0.25f);
                    else enemyHpFills[i].fillAmount = (float)_enemyHp[i] / e.maxHp;
                }
                if (enemyIntentTexts[i] != null)
                    enemyIntentTexts[i].text = intentDmg > 0 ? $"ATK {intentDmg}" : $"BLK +{intentBlk}";
                if (enemyIntentIcons[i] != null && _nav != null && _nav.Atlas != null)
                    enemyIntentIcons[i].sprite = _nav.Atlas.Get(intentDmg > 0 ? "ico_intent_atk" : "ico_intent_blk");
            }

            for (int i = 0; i < 3; i++)
            {
                if (allyHpFills[i] != null)
                {
                    if (animate) UITweenHelper.AnimateFill(allyHpFills[i], (float)_allyHp[i] / _allyMaxHp[i], 0.25f);
                    else allyHpFills[i].fillAmount = (float)_allyHp[i] / _allyMaxHp[i];
                }
                if (allyBlockFills[i] != null)
                {
                    float blkRatio = Mathf.Clamp01(_allyBlk[i] / 30f);
                    if (animate) UITweenHelper.AnimateFill(allyBlockFills[i], blkRatio, 0.25f);
                    else allyBlockFills[i].fillAmount = blkRatio;
                }
                if (allyStatusTexts[i] != null)
                    allyStatusTexts[i].text = $"{_allyHp[i]} HP  |  {_allyBlk[i]} B";
            }

            // Fan 4 Dual-Cards cleanly inside the center 784px bay (zero overlap with corner Energy/Deck/Discard/EndTurn!)
            float[] xs = { -268f, -90f, 90f, 268f };
            float[] ys = { 8f, 20f, 20f, 8f };
            float[] rots = { 3.5f, 1.2f, -1.2f, -3.5f };
            for (int i = 0; i < handCards.Length; i++)
            {
                DualCardView view = handCards[i];
                if (view == null) continue;
                CardDef c = _hand[i];
                view.gameObject.SetActive(c != null);
                if (c != null)
                {
                    int slot = i;
                    view.Bind(c, _nav != null ? _nav.Atlas : null, _ => OnPlayCard(slot), true);
                    view.SetInteractable(_energy >= c.cost);
                    view.SetFanPose(new Vector2(xs[i], ys[i]), rots[i], 1.0f, animate);
                }
            }
        }

        private void SetLog(string msg)
        {
            if (combatLogText != null) combatLogText.text = msg;
        }

        private static void BindBtn(UnityEngine.UI.Button btn, UnityEngine.Events.UnityAction action)
        {
            if (btn == null) return;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() =>
            {
                UITweenHelper.PunchButton(btn.transform, 0.08f, 0.15f);
                action?.Invoke();
            });
        }
    }
}
