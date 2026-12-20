using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Game.Core;
using Game.Core.Replay;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace HaremSeeker.Tests.PlayMode
{
    [TestFixture]
    public class HS06_ResultPauseReplayTests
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

        private IEnumerator LoadBattleRoutine()
        {
            AsyncOperation op = SceneManager.LoadSceneAsync("Assets/Scenes/HaremSeeker_Main.unity", LoadSceneMode.Single);
            while (!op.isDone) yield return null;
            yield return null;
            yield return null;

            MonoBehaviour nav = FindBehaviourByTypeName("HaremSeeker.UI.UINavigationController");
            Assert.That(nav, Is.Not.Null);
            Call(nav, "StartQuickMatchBattle");
            yield return new WaitForSecondsRealtime(0.30f);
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

        private static void AssertChildButtonsMinTouchAndNoOverlap(Transform container, params string[] buttonPaths)
        {
            var rects = new List<(string name, Rect rect)>();
            for (int i = 0; i < buttonPaths.Length; i++)
            {
                Transform t = container.Find(buttonPaths[i]);
                if (t == null || !t.gameObject.activeInHierarchy) continue;
                var rt = (RectTransform)t;
                Assert.That(rt.rect.width, Is.GreaterThanOrEqualTo(88f), $"Button {buttonPaths[i]} width {rt.rect.width} < 88px (44px @540w)");
                Assert.That(rt.rect.height, Is.GreaterThanOrEqualTo(88f), $"Button {buttonPaths[i]} height {rt.rect.height} < 88px (44px @540w)");
                rects.Add((buttonPaths[i], GetScreenWorldRect(rt)));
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

        private static void AssertModalFontsAtLeast22(Transform modalRoot, string bannerPath = null)
        {
            var tmps = modalRoot.GetComponentsInChildren<TextMeshProUGUI>(true);
            foreach (TextMeshProUGUI tmp in tmps)
            {
                float minUsed = tmp.enableAutoSizing ? tmp.fontSizeMin : tmp.fontSize;
                Assert.That(minUsed, Is.GreaterThanOrEqualTo(21.9f),
                    $"TMP '{tmp.name}' under '{modalRoot.name}' has min font {minUsed} < 22pt.");
            }

            if (!string.IsNullOrEmpty(bannerPath))
            {
                TextMeshProUGUI banner = FindTmp(modalRoot, bannerPath);
                float maxUsed = banner.enableAutoSizing ? banner.fontSizeMax : banner.fontSize;
                Assert.That(maxUsed, Is.InRange(48f, 76f), $"Banner '{bannerPath}' size {maxUsed} out of 48..76pt.");
            }
        }

        [UnityTest]
        public IEnumerator UI09_UI10_Victory_Speed_Skip_PerfHud_PauseResume_And_Replay()
        {
            yield return LoadBattleRoutine();

            MonoBehaviour nav = FindBehaviourByTypeName("HaremSeeker.UI.UINavigationController");
            MonoBehaviour hud = GetProp<MonoBehaviour>(nav, "BattleHud");
            MonoBehaviour overlays = GetProp<MonoBehaviour>(nav, "Overlays");
            MonoBehaviour resultModal = GetProp<MonoBehaviour>(nav, "ResultModal");
            MonoBehaviour rig = FindBehaviourByTypeName("HaremSeeker.View3D.GrayboxBackdropRig");

            Assert.That(hud, Is.Not.Null);
            Assert.That(overlays, Is.Not.Null);
            Assert.That(resultModal, Is.Not.Null);
            Assert.That(rig, Is.Not.Null);

            // Fast offensive deck so battle finishes cleanly in Victory within a few turns
            var blitzDeck = new List<DualPurposeCardDefinition>();
            for (int i = 0; i < 6; i++)
            {
                blitzDeck.Add(CardCatalog.CreatePairedCard("UH_02", "TH_01"));
                blitzDeck.Add(CardCatalog.CreatePairedCard("UH_05", "TH_02"));
            }
            Call(hud, "SetOverrideDeck", blitzDeck);
            Call(hud, "ConfirmDeployAndStart");
            yield return new WaitForSecondsRealtime(0.15f);

            // Check BattleTopBar buttons >= 44px (@540w) & non-overlapping
            Transform topBar = hud.transform.Find("BattleTopBar");
            Assert.That(topBar, Is.Not.Null);
            AssertChildButtonsMinTouchAndNoOverlap(topBar,
                "SpeedButton", "CutsceneButton", "SkipButton", "PerfButton", "SettingsButton");

            // 1. Test x1 / x2 speed toggle
            Button speedBtn = FindButton(topBar, "SpeedButton");
            Assert.That(GetProp<int>(hud, "SpeedMultiplier"), Is.EqualTo(1));
            Assert.That(Time.timeScale, Is.EqualTo(1f).Within(0.01f));
            speedBtn.onClick.Invoke();
            yield return null;
            Assert.That(GetProp<int>(hud, "SpeedMultiplier"), Is.EqualTo(2));
            Assert.That(Time.timeScale, Is.EqualTo(2f).Within(0.01f));

            // 2. Test Perf HUD live telemetry
            Button perfBtn = FindButton(topBar, "PerfButton");
            perfBtn.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.35f);
            Assert.That(GetProp<bool>(overlays, "IsPerfHudVisible"), Is.True);
            MonoBehaviour perfTelemetry = GetProp<MonoBehaviour>(overlays, "PerfTelemetry");
            Call(perfTelemetry, "ForceRefresh");
            Assert.That(GetProp<float>(perfTelemetry, "LastFps"), Is.GreaterThan(0f));
            Assert.That(GetProp<float>(perfTelemetry, "LastFrameMs"), Is.GreaterThan(0f));
            TextMeshProUGUI fpsTxt = FindTmp(perfTelemetry.transform, "FpsText");
            TextMeshProUGUI metTxt = FindTmp(perfTelemetry.transform, "MetricsText");
            Assert.That(fpsTxt.text, Does.Contain("FPS"));
            Assert.That(metTxt.text, Does.Contain("DC "));
            AssertModalFontsAtLeast22(perfTelemetry.transform);

            // 3. Test Pause (SettingsModal) preserves x2 speed on Resume and shows Forfeit
            Button setBtn = FindButton(topBar, "SettingsButton");
            setBtn.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.20f);
            Assert.That(GetProp<bool>(overlays, "IsSettingsOpen"), Is.True);
            Assert.That(Time.timeScale, Is.EqualTo(0f).Within(0.001f), "Pause modal must freeze Time.timeScale to 0.");

            Transform settingsBox = overlays.transform.Find("SettingsModal/SettingsBox");
            Assert.That(settingsBox, Is.Not.Null);
            AssertChildButtonsMinTouchAndNoOverlap(settingsBox,
                "QualityBtn", "ForfeitButton", "TutorialBtn", "LobbyBtn", "CloseBtn");
            Assert.That(settingsBox.Find("ForfeitButton").gameObject.activeSelf, Is.True);
            AssertModalFontsAtLeast22(overlays.transform.Find("SettingsModal"));

            // Resume -> restores x2
            FindButton(settingsBox, "CloseBtn").onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.22f);
            Assert.That(GetProp<bool>(overlays, "IsSettingsOpen"), Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(2f).Within(0.01f), "Resume must restore battle x2 Time.timeScale.");

            // 4. Test Skip animations button
            Button skipBtn = FindButton(topBar, "SkipButton");
            skipBtn.onClick.Invoke();
            yield return null;
            Assert.That(hud.transform.Find("SkillBannerPill").gameObject.activeSelf, Is.False);

            // 5. Play match to Victory
            IBattleSession session = GetProp<IBattleSession>(hud, "ActiveSession");
            for (int turn = 0; turn < 12 && session.Outcome == BattleOutcome.Ongoing; turn++)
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

            Assert.That(session.Outcome, Is.EqualTo(BattleOutcome.Victory), "Blitz deck should reach Victory.");
            yield return new WaitForSecondsRealtime(0.35f);

            // 6. Verify UI-09 ResultModal
            Assert.That(GetProp<bool>(resultModal, "IsOpen"), Is.True);
            Assert.That(GetProp<bool>(nav, "HasLastMatchReplay"), Is.True);
            Transform resBox = resultModal.transform.Find("ResultBox");
            Assert.That(resBox, Is.Not.Null);
            AssertModalFontsAtLeast22(resultModal.transform, "ResultBox/BannerText");
            AssertChildButtonsMinTouchAndNoOverlap(resBox, "ContinueButton", "ReplayButton", "RematchButton", "LobbyButton");
            Assert.That(FindTmp(resBox, "BannerText").text, Is.EqualTo("VICTORY"));
            Assert.That(FindTmp(resBox, "StatsText").text, Does.Contain("KO: 3/3"));

            // 7. Replay last won match step-by-step and to end
            BattleSession originalSession = GetProp<BattleSession>(hud, "Session");
            FindButton(resBox, "ReplayButton").onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.25f);

            Assert.That(GetProp<bool>(hud, "IsReplayMode"), Is.True);
            BattleReplayPlayer replayPlayer = GetProp<BattleReplayPlayer>(hud, "ReplayPlayer");
            Assert.That(replayPlayer, Is.Not.Null);
            Assert.That(GetProp<IBattleSession>(hud, "ActiveSession"), Is.Not.SameAs(originalSession),
                "Replay must run in an independent BattleSession.");
            Transform repBar = hud.transform.Find("BottomBattleDock/ReplayBar");
            Assert.That(repBar, Is.Not.Null);
            Assert.That(repBar.gameObject.activeSelf, Is.True);
            AssertChildButtonsMinTouchAndNoOverlap(repBar,
                "ReplayStepButton", "ReplayAutoButton", "ReplayToEndButton", "ReplayRestartButton", "ReplayExitButton");

            FindButton(repBar, "ReplayStepButton").onClick.Invoke();
            yield return null;
            Assert.That(replayPlayer.CurrentActionIndex, Is.EqualTo(1));

            // Run replay to end using Skip button
            skipBtn.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.35f);
            Assert.That(replayPlayer.Status, Is.EqualTo(ReplayPlaybackStatus.Completed));
            Assert.That(GetProp<bool>(resultModal, "IsOpen"), Is.True);
            Assert.That(FindTmp(resBox, "BannerText").text, Is.EqualTo("VICTORY"));
            Assert.That(FindTmp(resBox, "StatsText").text, Does.Contain("[REPLAY]"));

            // Exit cleanly
            perfBtn.onClick.Invoke();
            Call(hud, "SetOverrideDeck", new object[] { null });
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator UI10_Forfeit_Replay_And_Rematch_LeaveNewMatchClean()
        {
            yield return LoadBattleRoutine();

            MonoBehaviour nav = FindBehaviourByTypeName("HaremSeeker.UI.UINavigationController");
            MonoBehaviour hud = GetProp<MonoBehaviour>(nav, "BattleHud");
            MonoBehaviour overlays = GetProp<MonoBehaviour>(nav, "Overlays");
            MonoBehaviour resultModal = GetProp<MonoBehaviour>(nav, "ResultModal");
            MonoBehaviour rig = FindBehaviourByTypeName("HaremSeeker.View3D.GrayboxBackdropRig");

            Call(hud, "ConfirmDeployAndStart");
            yield return new WaitForSecondsRealtime(0.15f);

            // Play 1 valid card so replay has recorded commands before Forfeit
            IBattleSession activeSession = GetProp<IBattleSession>(hud, "ActiveSession");
            BattleStateSnapshot snap = activeSession.GetSnapshot();
            bool played = false;
            for (int i = 0; i < snap.Hand.Count; i++)
            {
                CardInstanceSnapshot c = snap.Hand[i];
                if (c.EnergyCost > snap.Energy) continue;
                HexCoord target = c.Definition.UnitHalf.TargetSide == CombatTargetSide.Enemy
                    ? snap.Enemies[0].Coord
                    : snap.Allies[0].Coord;
                if (TryPlayDirect(hud, i, target, out _)) { played = true; break; }
            }
            Assert.That(played, Is.True);

            // Open Pause modal and click Forfeit
            FindButton(hud.transform, "BattleTopBar/SettingsButton").onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.15f);
            Assert.That(GetProp<bool>(overlays, "IsSettingsOpen"), Is.True);
            FindButton(overlays.transform, "SettingsModal/SettingsBox/ForfeitButton").onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.35f);

            Assert.That(GetProp<bool>(overlays, "IsSettingsOpen"), Is.False);
            Assert.That(activeSession.Outcome, Is.EqualTo(BattleOutcome.Defeat));
            Assert.That(GetProp<bool>(resultModal, "IsOpen"), Is.True);
            Assert.That(FindTmp(resultModal.transform, "ResultBox/BannerText").text, Is.EqualTo("DEFEAT"));
            Assert.That(FindTmp(resultModal.transform, "ResultBox/StatsText").text, Does.Contain("[FORFEIT]"));
            Assert.That(GetProp<bool>(nav, "HasLastMatchReplay"), Is.True);
            LastMatchReplayStore store = GetProp<LastMatchReplayStore>(nav, "ReplayStore");
            Assert.That(store.LastMatch.Actions.Count, Is.GreaterThanOrEqualTo(2));

            // Launch Replay and step through all commands
            FindButton(resultModal.transform, "ResultBox/ReplayButton").onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.25f);
            Assert.That(GetProp<bool>(hud, "IsReplayMode"), Is.True);

            IBattleSession replaySession = GetProp<IBattleSession>(hud, "ActiveSession");
            float replayAlignPct = GetAlignmentMaxPct(rig, replaySession.GetSnapshot());
            Assert.That(replayAlignPct, Is.LessThanOrEqualTo(5f));

            Transform repBar = hud.transform.Find("BottomBattleDock/ReplayBar");
            FindButton(repBar, "ReplayToEndButton").onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.35f);
            BattleReplayPlayer replayPlayer = GetProp<BattleReplayPlayer>(hud, "ReplayPlayer");
            Assert.That(replayPlayer.Status, Is.EqualTo(ReplayPlaybackStatus.Completed));
            Assert.That(GetProp<bool>(resultModal, "IsOpen"), Is.True);
            Assert.That(FindTmp(resultModal.transform, "ResultBox/BannerText").text, Is.EqualTo("DEFEAT"));

            // Click Rematch -> starts clean brand-new match without Replay state leaking
            FindButton(resultModal.transform, "ResultBox/RematchButton").onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.25f);
            Assert.That(GetProp<bool>(resultModal, "IsOpen"), Is.False);
            Assert.That(GetProp<bool>(hud, "IsReplayMode"), Is.False);
            Assert.That(GetProp<bool>(hud, "IsDeployPhase"), Is.True);
            Assert.That(repBar.gameObject.activeSelf, Is.False);

            Call(hud, "ConfirmDeployAndStart");
            yield return new WaitForSecondsRealtime(0.15f);
            IBattleSession newSession = GetProp<IBattleSession>(hud, "ActiveSession");
            Assert.That(GetProp<bool>(hud, "IsDeployPhase"), Is.False);
            Assert.That(newSession.Turn, Is.EqualTo(1));
            Assert.That(newSession.Outcome, Is.EqualTo(BattleOutcome.Ongoing));
            Assert.That(newSession.Energy, Is.EqualTo(3));
            Assert.That(GetProp<bool>(nav, "HasLastMatchReplay"), Is.True, "Previous replay stays valid until the new match completes.");
            Time.timeScale = 1f;
        }
    }
}
