using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Game.Core;
using Game.Core.Run;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace HaremSeeker.Tests.PlayMode
{
    [TestFixture]
    public class HS07_SkyRunIntegrationTests
    {
        private static MonoBehaviour FindBehaviourByTypeName(string fullTypeName)
        {
            MonoBehaviour[] all = UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && string.Equals(all[i].GetType().FullName, fullTypeName, StringComparison.Ordinal))
                    return all[i];
            }
            return null;
        }

        private static T GetProp<T>(object target, string propName)
        {
            PropertyInfo p = target.GetType().GetProperty(propName, BindingFlags.Instance | BindingFlags.Public);
            Assert.That(p, Is.Not.Null, $"Missing property {propName} on {target.GetType().Name}");
            return (T)p.GetValue(target);
        }

        private static object Call(object target, string methodName, params object[] args)
        {
            MethodInfo[] methods = target.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public);
            for (int i = 0; i < methods.Length; i++)
            {
                if (!string.Equals(methods[i].Name, methodName, StringComparison.Ordinal)) continue;
                ParameterInfo[] ps = methods[i].GetParameters();
                if (ps.Length != args.Length) continue;
                bool match = true;
                for (int k = 0; k < ps.Length; k++)
                {
                    if (args[k] != null && !ps[k].ParameterType.IsInstanceOfType(args[k]))
                    {
                        match = false;
                        break;
                    }
                }
                if (match) return methods[i].Invoke(target, args);
            }
            Assert.Fail($"Missing method {methodName}({args.Length} args) on {target.GetType().Name}");
            return null;
        }

        private static float GetAlignmentMaxPct(MonoBehaviour rig, BattleStateSnapshot snapshot)
        {
            MethodInfo m = rig.GetType().GetMethod("BuildAlignmentReport", BindingFlags.Instance | BindingFlags.Public);
            Assert.That(m, Is.Not.Null);
            object[] invokeArgs = { snapshot, null, 0f };
            m.Invoke(rig, invokeArgs);
            return (float)invokeArgs[2];
        }

        private static bool TryPlayDirect(MonoBehaviour hud, int slotIdx, HexCoord target, out CardPlayResult res)
        {
            MethodInfo m = hud.GetType().GetMethod("TryPlayCardDirect", BindingFlags.Instance | BindingFlags.Public);
            Assert.That(m, Is.Not.Null);
            object[] invokeArgs = { slotIdx, target, null };
            bool ok = (bool)m.Invoke(hud, invokeArgs);
            res = (CardPlayResult)invokeArgs[2];
            return ok;
        }

        private static Button FindButton(Transform root, string path)
        {
            Transform t = root.Find(path);
            Assert.That(t, Is.Not.Null, $"Missing UI element '{path}' under '{root.name}'.");
            Button btn = t.GetComponent<Button>();
            Assert.That(btn, Is.Not.Null, $"Missing Button on '{path}'.");
            return btn;
        }

        private static TextMeshProUGUI FindTmp(Transform root, string path)
        {
            Transform t = root.Find(path);
            Assert.That(t, Is.Not.Null, $"Missing TMP element '{path}' under '{root.name}'.");
            TextMeshProUGUI tmp = t.GetComponent<TextMeshProUGUI>();
            Assert.That(tmp, Is.Not.Null, $"Missing TextMeshProUGUI on '{path}'.");
            return tmp;
        }

        private static Rect GetScreenWorldRect(RectTransform rt)
        {
            var corners = new Vector3[4];
            rt.GetWorldCorners(corners);
            float xMin = Mathf.Min(corners[0].x, corners[2].x);
            float yMin = Mathf.Min(corners[0].y, corners[2].y);
            float xMax = Mathf.Max(corners[0].x, corners[2].x);
            float yMax = Mathf.Max(corners[0].y, corners[2].y);
            return Rect.MinMaxRect(xMin, yMin, xMax, yMax);
        }

        private static void AssertButtonsMinTouchAndNoOverlap(Transform root, params string[] paths)
        {
            var rects = new List<(string name, Rect rect)>();
            for (int i = 0; i < paths.Length; i++)
            {
                Transform t = root.Find(paths[i]);
                if (t == null || !t.gameObject.activeInHierarchy) continue;
                var rt = (RectTransform)t;
                Assert.That(rt.rect.width, Is.GreaterThanOrEqualTo(95.9f), $"Button {paths[i]} width {rt.rect.width} < 96px (48px @540w)");
                Assert.That(rt.rect.height, Is.GreaterThanOrEqualTo(95.9f), $"Button {paths[i]} height {rt.rect.height} < 96px (48px @540w)");
                rects.Add((paths[i], GetScreenWorldRect(rt)));
            }

            for (int i = 0; i < rects.Count; i++)
            {
                for (int j = i + 1; j < rects.Count; j++)
                {
                    Assert.That(rects[i].rect.Overlaps(rects[j].rect), Is.False,
                        $"Overlap between {rects[i].name} {rects[i].rect} and {rects[j].name} {rects[j].rect}");
                }
            }
        }

        private static void AssertAllTmpsAtLeast22(Transform root, string titlePath = null)
        {
            var tmps = root.GetComponentsInChildren<TextMeshProUGUI>(true);
            foreach (TextMeshProUGUI tmp in tmps)
            {
                if (string.Equals(tmp.name, "Label", StringComparison.Ordinal) && !tmp.gameObject.activeSelf)
                    continue;
                float minUsed = tmp.enableAutoSizing ? tmp.fontSizeMin : tmp.fontSize;
                Assert.That(minUsed, Is.GreaterThanOrEqualTo(21.9f),
                    $"TMP '{tmp.name}' under '{root.name}' has min font {minUsed} < 22pt.");
            }

            if (!string.IsNullOrEmpty(titlePath))
            {
                TextMeshProUGUI title = FindTmp(root, titlePath);
                float maxUsed = title.enableAutoSizing ? title.fontSizeMax : title.fontSize;
                Assert.That(maxUsed, Is.InRange(48f, 76f), $"Title '{titlePath}' size {maxUsed} out of 48..76pt.");
            }
        }

        private static List<DualPurposeCardDefinition> CreateBlitzDeck()
        {
            var blitzDeck = new List<DualPurposeCardDefinition>();
            for (int i = 0; i < 6; i++)
            {
                blitzDeck.Add(CardCatalog.CreatePairedCard("UH_02", "TH_01"));
                blitzDeck.Add(CardCatalog.CreatePairedCard("UH_05", "TH_02"));
            }
            return blitzDeck;
        }

        private IEnumerator PlayActiveBattleToVictoryRoutine(MonoBehaviour hud, MonoBehaviour rig)
        {
            IBattleSession session = GetProp<IBattleSession>(hud, "ActiveSession");
            Assert.That(session, Is.Not.Null);

            float alignPct = GetAlignmentMaxPct(rig, session.GetSnapshot());
            Assert.That(alignPct, Is.LessThanOrEqualTo(5f), $"Unit alignment exceeded 5%: {alignPct:F2}%");

            for (int turn = 0; turn < 14 && session.Outcome == BattleOutcome.Ongoing; turn++)
            {
                for (int safety = 0; safety < 10 && session.Outcome == BattleOutcome.Ongoing; safety++)
                {
                    BattleStateSnapshot snap = session.GetSnapshot();
                    BattleUnitSnapshot livingEnemy = null;
                    for (int e = 0; e < snap.Enemies.Count; e++)
                    {
                        if (snap.Enemies[e].IsAlive) { livingEnemy = snap.Enemies[e]; break; }
                    }
                    BattleUnitSnapshot livingAlly = null;
                    for (int a = 0; a < snap.Allies.Count; a++)
                    {
                        if (snap.Allies[a].IsAlive) { livingAlly = snap.Allies[a]; break; }
                    }
                    if (livingEnemy == null || livingAlly == null) break;

                    bool playedAny = false;
                    for (int s = 0; s < snap.Hand.Count; s++)
                    {
                        CardInstanceSnapshot c = snap.Hand[s];
                        if (c.EnergyCost > snap.Energy) continue;
                        HexCoord target = c.Definition.UnitHalf.TargetSide == CombatTargetSide.Enemy
                            ? livingEnemy.Coord
                            : livingAlly.Coord;
                        if (TryPlayDirect(hud, s, target, out _))
                        {
                            playedAny = true;
                            break;
                        }
                    }
                    if (!playedAny) break;
                }

                if (session.Outcome == BattleOutcome.Ongoing)
                {
                    Call(hud, "OnEndTurn");
                    yield return null;
                }
            }

            Assert.That(session.Outcome, Is.EqualTo(BattleOutcome.Victory), "Blitz deck should win Run battle.");
        }

        private IEnumerator LoadSkyMapRoutine()
        {
            AsyncOperation op = SceneManager.LoadSceneAsync("Assets/Scenes/HaremSeeker_Main.unity", LoadSceneMode.Single);
            while (!op.isDone) yield return null;
            yield return null;
            yield return null;

            MonoBehaviour nav = FindBehaviourByTypeName("HaremSeeker.UI.UINavigationController");
            Assert.That(nav, Is.Not.Null);
            Call(nav, "OpenSkyRunScreen");
            yield return new WaitForSecondsRealtime(0.28f);
        }

        [UnityTest]
        public IEnumerator HS07_Full5NodeRun_ToBossVictory_CampRemove_PowersAndLayouts()
        {
            yield return LoadSkyMapRoutine();

            MonoBehaviour nav = FindBehaviourByTypeName("HaremSeeker.UI.UINavigationController");
            MonoBehaviour skyMap = GetProp<MonoBehaviour>(nav, "SkyMapScreen");
            MonoBehaviour nodeModal = GetProp<MonoBehaviour>(nav, "NodeModal");
            MonoBehaviour hud = GetProp<MonoBehaviour>(nav, "BattleHud");
            MonoBehaviour resultModal = GetProp<MonoBehaviour>(nav, "ResultModal");
            MonoBehaviour rig = FindBehaviourByTypeName("HaremSeeker.View3D.GrayboxBackdropRig");
            IRunController run = GetProp<IRunController>(nav, "RunController");

            Assert.That(run, Is.Not.Null);
            Assert.That(run.Status, Is.EqualTo(RunStatus.InProgress));
            Assert.That(run.Nodes.Count, Is.EqualTo(5));
            Assert.That(run.Deck.Count, Is.EqualTo(12));

            // Check UI-06 SkyMap layout & fonts
            AssertAllTmpsAtLeast22(skyMap.transform);
            AssertButtonsMinTouchAndNoOverlap(skyMap.transform,
                "HeaderBar/BackButton", "HeaderBar/AbandonNewButton", "RunStatusBar/DeckButton",
                "RunStatusBar/PowerBarRow/PwrSlot_0", "RunStatusBar/PowerBarRow/PwrSlot_1",
                "RunStatusBar/PowerBarRow/PwrSlot_2", "RunStatusBar/PowerBarRow/PwrSlot_3",
                "MapArea/MapNode_0", "MapArea/MapNode_1", "MapArea/MapNode_2",
                "MapArea/MapNode_3", "MapArea/MapNode_4", "RunActionBar/PrimaryActionButton");

            // Locked Node 1 cannot be entered
            Assert.That(FindButton(skyMap.transform, "MapArea/MapNode_1").interactable, Is.False);

            // Node 0: Combat (2 foes: Wisp + Golem)
            FindButton(skyMap.transform, "MapArea/MapNode_0").onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.25f);
            Assert.That(GetProp<bool>(hud, "IsDeployPhase"), Is.True);

            Call(hud, "SetOverrideDeck", CreateBlitzDeck());
            Call(hud, "ConfirmDeployAndStart");
            yield return new WaitForSecondsRealtime(0.15f);

            IBattleSession battle0 = GetProp<IBattleSession>(hud, "ActiveSession");
            Assert.That(battle0.GetSnapshot().Enemies.Count, Is.EqualTo(2));
            AssertButtonsMinTouchAndNoOverlap(hud.transform,
                "BattleTopBar/SpeedButton", "BattleTopBar/CutsceneButton",
                "BattleTopBar/SkipButton", "BattleTopBar/PerfButton",
                "BattleTopBar/SettingsButton", "BottomBattleDock/EndTurnButton");
            yield return PlayActiveBattleToVictoryRoutine(hud, rig);
            yield return new WaitForSecondsRealtime(0.30f);

            Assert.That(GetProp<bool>(resultModal, "IsOpen"), Is.True);
            Assert.That(FindTmp(resultModal.transform, "ResultBox/BannerText").text, Is.EqualTo("VICTORY"));
            Assert.That(resultModal.transform.Find("ResultBox/RematchButton").gameObject.activeSelf, Is.False);

            // Continue -> SkyMap + UI-07a CardReward
            FindButton(resultModal.transform, "ResultBox/ContinueButton").onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.30f);

            Assert.That(GetProp<bool>(nodeModal, "IsOpen"), Is.True);
            Assert.That(run.PendingChoice, Is.Not.Null);
            Assert.That(run.PendingChoice.Kind, Is.EqualTo(RunChoiceKind.CardReward));
            AssertAllTmpsAtLeast22(nodeModal.transform, "ModalBox/Title");
            AssertButtonsMinTouchAndNoOverlap(nodeModal.transform, "ModalBox/SkipButton", "ModalBox/CloseButton");

            // Claim card #1 -> Deck 13
            FindButton(nodeModal.transform, "ModalBox/RewardContainer/RewardSlot_1/RewardCard_1").onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.22f);

            Assert.That(GetProp<bool>(nodeModal, "IsOpen"), Is.False);
            Assert.That(run.Deck.Count, Is.EqualTo(13));
            Assert.That(run.Nodes[0].Status, Is.EqualTo(RunNodeStatus.Cleared));
            Assert.That(run.Nodes[1].Status, Is.EqualTo(RunNodeStatus.Available));
            Assert.That(FindTmp(skyMap.transform, "RunStatusBar/DeckButton/Label").text, Is.EqualTo("DECK 13"));

            // Node 1: PowerReward (3 Powers)
            FindButton(skyMap.transform, "MapArea/MapNode_1").onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.28f);

            Assert.That(GetProp<bool>(nodeModal, "IsOpen"), Is.True);
            Assert.That(run.PendingChoice.Kind, Is.EqualTo(RunChoiceKind.PowerReward));
            PowerDefinition chosenPower = run.PendingChoice.Options[0].Power;
            AssertButtonsMinTouchAndNoOverlap(nodeModal.transform,
                "ModalBox/RewardContainer/RewardSlot_0/PowerOption_0",
                "ModalBox/RewardContainer/RewardSlot_1/PowerOption_1",
                "ModalBox/RewardContainer/RewardSlot_2/PowerOption_2");

            FindButton(nodeModal.transform, "ModalBox/RewardContainer/RewardSlot_0/PowerOption_0").onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.22f);

            Assert.That(run.AcquiredPowers.Count, Is.EqualTo(1));
            Assert.That(run.AcquiredPowers[0].PowerId, Is.EqualTo(chosenPower.PowerId));
            Assert.That(FindTmp(skyMap.transform, "RunStatusBar/PowerBarRow/PwrSlot_0/Label").text,
                Is.EqualTo(chosenPower.Name.ToUpperInvariant()));

            // Node 2: Camp -> Remove Card -> Deck 12
            FindButton(skyMap.transform, "MapArea/MapNode_2").onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.28f);

            Assert.That(GetProp<bool>(nodeModal, "IsOpen"), Is.True);
            Assert.That(run.PendingChoice.Kind, Is.EqualTo(RunChoiceKind.Camp));
            AssertButtonsMinTouchAndNoOverlap(nodeModal.transform,
                "ModalBox/CampContainer/CampHealBtn",
                "ModalBox/CampContainer/CampRemoveBtn",
                "ModalBox/SkipButton",
                "ModalBox/CloseButton");

            FindButton(nodeModal.transform, "ModalBox/CampContainer/CampRemoveBtn").onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.15f);
            Assert.That(nodeModal.transform.Find("ModalBox/DeckPickerContainer").gameObject.activeSelf, Is.True);

            FindButton(nodeModal.transform, "ModalBox/DeckPickerContainer/PickerScroll/Content/PickerCard_0").onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.22f);
            Assert.That(run.Deck.Count, Is.EqualTo(12));
            Assert.That(run.Nodes[2].Status, Is.EqualTo(RunNodeStatus.Cleared));
            Assert.That(run.Nodes[3].Status, Is.EqualTo(RunNodeStatus.Available));

            // Node 3: EliteCombat (3 foes incl. ENM_ELITE_HEXER) + Power carried into BattleConfig
            FindButton(skyMap.transform, "MapArea/MapNode_3").onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.25f);
            Assert.That(GetProp<bool>(hud, "IsDeployPhase"), Is.True);

            Call(hud, "ConfirmDeployAndStart");
            yield return new WaitForSecondsRealtime(0.15f);

            IBattleSession eliteBattle = GetProp<IBattleSession>(hud, "ActiveSession");
            BattleStateSnapshot eliteSnap = eliteBattle.GetSnapshot();
            Assert.That(eliteSnap.Enemies.Count, Is.EqualTo(3));
            Assert.That(eliteSnap.Enemies[1].UnitId, Is.EqualTo("ENM_ELITE_HEXER"));
            yield return PlayActiveBattleToVictoryRoutine(hud, rig);
            yield return new WaitForSecondsRealtime(0.30f);

            FindButton(resultModal.transform, "ResultBox/ContinueButton").onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.30f);
            Assert.That(run.PendingChoice.Kind, Is.EqualTo(RunChoiceKind.EliteReward));

            // Elite offers Power at option 0
            FindButton(nodeModal.transform, "ModalBox/RewardContainer/RewardSlot_0/PowerOption_0").onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.22f);
            Assert.That(run.AcquiredPowers.Count, Is.EqualTo(2));
            Assert.That(run.Nodes[4].Status, Is.EqualTo(RunNodeStatus.Available));

            // Node 4: BossCombat (ENM_BOSS_OVERLORD + ENV_TOWER interval 1 -> fires every turn, TurnsUntilTowerTick == 0)
            FindButton(skyMap.transform, "MapArea/MapNode_4").onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.25f);
            Call(hud, "ConfirmDeployAndStart");
            yield return new WaitForSecondsRealtime(0.15f);

            IBattleSession bossBattle = GetProp<IBattleSession>(hud, "ActiveSession");
            BattleStateSnapshot bossSnap = bossBattle.GetSnapshot();
            Assert.That(bossSnap.Enemies.Count, Is.EqualTo(3));
            Assert.That(bossSnap.Enemies[1].UnitId, Is.EqualTo("ENM_BOSS_OVERLORD"));
            Assert.That(bossSnap.TurnsUntilTowerTick, Is.EqualTo(0));
            Assert.That(FindTmp(hud.transform, "BattleTopBar/TowerButton/Label").text, Is.EqualTo("TOWER: NOW"));
            AssertButtonsMinTouchAndNoOverlap(hud.transform,
                "BattleTopBar/SpeedButton", "BattleTopBar/CutsceneButton", "BattleTopBar/SkipButton",
                "BattleTopBar/PerfButton", "BattleTopBar/SettingsButton");
            Assert.That(FindTmp(hud.transform, "BottomBattleDock/EndTurnButton/Label").fontSize, Is.GreaterThanOrEqualTo(36f));
            yield return PlayActiveBattleToVictoryRoutine(hud, rig);
            yield return new WaitForSecondsRealtime(0.30f);

            // Run Victory Result Modal
            Assert.That(run.Status, Is.EqualTo(RunStatus.Victory));
            Assert.That(GetProp<bool>(resultModal, "IsOpen"), Is.True);
            Assert.That(FindTmp(resultModal.transform, "ResultBox/BannerText").text, Is.EqualTo("RUN VICTORY!"));
            Assert.That(FindTmp(resultModal.transform, "ResultBox/StatsText").text, Does.Contain("5/5 Nodes"));

            // Clicking NEW RUN resets cleanly
            FindButton(resultModal.transform, "ResultBox/ContinueButton").onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.28f);

            Assert.That(run.Status, Is.EqualTo(RunStatus.InProgress));
            Assert.That(run.Nodes[0].Status, Is.EqualTo(RunNodeStatus.Available));
            Assert.That(run.AcquiredPowers.Count, Is.EqualTo(0));
            Assert.That(run.Deck.Count, Is.EqualTo(12));
            Call(hud, "SetOverrideDeck", new object[] { null });
        }

        [UnityTest]
        public IEnumerator HS07_SkipReward_CampHeal_AbandonRestart_And_ForfeitDefeat_WorkCleanly()
        {
            yield return LoadSkyMapRoutine();

            MonoBehaviour nav = FindBehaviourByTypeName("HaremSeeker.UI.UINavigationController");
            MonoBehaviour skyMap = GetProp<MonoBehaviour>(nav, "SkyMapScreen");
            MonoBehaviour nodeModal = GetProp<MonoBehaviour>(nav, "NodeModal");
            MonoBehaviour hud = GetProp<MonoBehaviour>(nav, "BattleHud");
            MonoBehaviour overlays = GetProp<MonoBehaviour>(nav, "Overlays");
            MonoBehaviour resultModal = GetProp<MonoBehaviour>(nav, "ResultModal");
            IRunController run = GetProp<IRunController>(nav, "RunController");

            // 1. Complete Node 0 and SKIP CardReward
            Assert.That(run.EnterNode(0).Success, Is.True);
            string hero0Id = run.Squad[0].HeroId;
            int damagedHp = run.Squad[0].MaxHp - 50;
            Assert.That(run.SubmitBattleResult(new RunBattleResult(
                true,
                new[] { new RunHeroBattleOutcome(hero0Id, damagedHp) },
                turnsTaken: 2,
                totalDamageDealt: 120,
                totalHealingDone: 0)).Success, Is.True);

            Call(nav, "OpenRunPendingChoiceModal");
            yield return new WaitForSecondsRealtime(0.25f);
            Assert.That(GetProp<bool>(nodeModal, "IsOpen"), Is.True);

            FindButton(nodeModal.transform, "ModalBox/SkipButton").onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.22f);
            Assert.That(run.Deck.Count, Is.EqualTo(12));
            Assert.That(run.Nodes[0].ClearedBySkip, Is.True);

            // 2. Skip Node 1 PowerReward too
            FindButton(skyMap.transform, "MapArea/MapNode_1").onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.25f);
            FindButton(nodeModal.transform, "ModalBox/SkipButton").onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.22f);

            // 3. Node 2 Camp Heal (+30% MaxHP)
            FindButton(skyMap.transform, "MapArea/MapNode_2").onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.25f);
            int expectedHealed = Math.Min(run.Squad[0].MaxHp, damagedHp + RunController.CalculateCampHealAmount(run.Squad[0].MaxHp));
            FindButton(nodeModal.transform, "ModalBox/CampContainer/CampHealBtn").onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.22f);
            Assert.That(run.Squad[0].CurrentHp, Is.EqualTo(expectedHealed));

            // 4. Abandon Run & New Run from SkyMap HeaderBar
            FindButton(skyMap.transform, "HeaderBar/AbandonNewButton").onClick.Invoke();
            yield return null;
            Assert.That(run.Status, Is.EqualTo(RunStatus.Abandoned));
            Assert.That(FindTmp(skyMap.transform, "HeaderBar/AbandonNewButton/Label").text, Is.EqualTo("NEW RUN"));

            FindButton(skyMap.transform, "HeaderBar/AbandonNewButton").onClick.Invoke();
            yield return null;
            Assert.That(run.Status, Is.EqualTo(RunStatus.InProgress));
            Assert.That(run.Nodes[0].Status, Is.EqualTo(RunNodeStatus.Available));
            Assert.That(run.Squad[0].CurrentHp, Is.EqualTo(run.Squad[0].MaxHp));

            // 5. Enter Node 0 Battle and Forfeit -> Run Defeat
            FindButton(skyMap.transform, "MapArea/MapNode_0").onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.25f);
            Call(hud, "ConfirmDeployAndStart");
            yield return new WaitForSecondsRealtime(0.15f);

            FindButton(hud.transform, "BattleTopBar/SettingsButton").onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.15f);
            FindButton(overlays.transform, "SettingsModal/SettingsBox/ForfeitButton").onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.30f);

            Assert.That(run.Status, Is.EqualTo(RunStatus.Defeat));
            Assert.That(GetProp<bool>(resultModal, "IsOpen"), Is.True);
            Assert.That(FindTmp(resultModal.transform, "ResultBox/BannerText").text, Is.EqualTo("RUN DEFEAT"));

            // Clean up
            FindButton(resultModal.transform, "ResultBox/LobbyButton").onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.20f);
            Time.timeScale = 1f;
        }
    }
}
