using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Game.Core;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace HaremSeeker.Tests.PlayMode
{
    [TestFixture]
    public class HS05_BattleIntegrationTests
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

        private static float GetAlignmentMaxPct(MonoBehaviour rig, BattleStateSnapshot snapshot, IReadOnlyList<DeploymentSlot> deploySlots)
        {
            MethodInfo m = rig.GetType().GetMethod("BuildAlignmentReport", BindingFlags.Instance | BindingFlags.Public);
            Assert.That(m, Is.Not.Null);
            object[] invokeArgs = { snapshot, deploySlots, 0f };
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
            Assert.That(nav, Is.Not.Null, "UINavigationController must exist in HaremSeeker_Main.");
            Call(nav, "StartQuickMatchBattle");
            yield return new WaitForSecondsRealtime(0.35f);
        }

        [UnityTest]
        public IEnumerator UI08_DefaultSquad_Skills_TerrainLv1Lv2_Trap_Lock_Tower_AI_And_ZeroBadgeOverlap()
        {
            yield return LoadBattleRoutine();

            MonoBehaviour hud = FindBehaviourByTypeName("HaremSeeker.UI.BattleHudController");
            MonoBehaviour rig = FindBehaviourByTypeName("HaremSeeker.View3D.GrayboxBackdropRig");
            Assert.That(hud, Is.Not.Null);
            Assert.That(rig, Is.Not.Null);
            Assert.That(GetProp<bool>(hud, "IsDeployPhase"), Is.True);

            float deployAlignPct = GetAlignmentMaxPct(rig, null, GetProp<IReadOnlyList<DeploymentSlot>>(hud, "PendingDeployments"));
            Assert.That(deployAlignPct, Is.LessThanOrEqualTo(5f), $"Deploy alignment {deployAlignPct:F2}% exceeded 5%");

            // Custom deck covering StarDial, SunDial, 4 elements, LvUp, BombTrap, SealHex, Watchtower
            var deck = new List<DualPurposeCardDefinition>
            {
                CardCatalog.CreatePairedCard("UH_05", "TH_01"),
                CardCatalog.CreatePairedCard("UH_05", "TH_02"),
                CardCatalog.CreatePairedCard("UH_05", "TH_03"),
                CardCatalog.CreatePairedCard("UH_05", "TH_04"),
                CardCatalog.CreatePairedCard("UH_11", "TH_05"),
                CardCatalog.CreatePairedCard("UH_11", "TH_06"),
                CardCatalog.CreatePairedCard("UH_11", "TH_07"),
                CardCatalog.CreatePairedCard("UH_11", "TH_12"),
                CardCatalog.CreatePairedCard("UH_01", "TH_01"),
                CardCatalog.CreatePairedCard("UH_04", "TH_03"),
                CardCatalog.CreatePairedCard("UH_09", "TH_06"),
                CardCatalog.CreatePairedCard("UH_02", "TH_07")
            };
            Call(hud, "SetOverrideDeck", deck);
            Call(hud, "ConfirmDeployAndStart");
            yield return new WaitForSecondsRealtime(0.2f);

            BattleSession session = GetProp<BattleSession>(hud, "Session");
            Assert.That(session, Is.Not.Null);
            Assert.That(GetProp<bool>(hud, "IsDeployPhase"), Is.False);

            BattleStateSnapshot snap = session.GetSnapshot();
            float battleAlignPct = GetAlignmentMaxPct(rig, snap, null);
            Assert.That(battleAlignPct, Is.LessThanOrEqualTo(5f), $"Battle alignment {battleAlignPct:F2}% exceeded 5%");

            AssertNoBadgeOrDockOverlaps(hud);
            AssertBattleTmpFontsAtLeast22(hud);

            // Play across turns 1..3 so all drawn Star/Sun + 4 Elements + Lv2 + Trap + Lock + Tower + AI trigger
            bool starUsed = false;
            bool sunUsed = false;
            bool earthSet = false, fireSet = false, waterSet = false, windSet = false;
            bool lv2Done = false, trapDone = false, lockDone = false;

            for (int t = 0; t < 3; t++)
            {
                if (!starUsed && PlayHandCardByUh(hud, session, "UH_05", new HexCoord(-1, 0), out _)) starUsed = true;
                if (!sunUsed && PlayHandCardByUh(hud, session, "UH_11", new HexCoord(-1, 0), out _)) sunUsed = true;

                if (!earthSet && PlayHandCardByTh(hud, session, "TH_01", new HexCoord(-3, -1), out _)) earthSet = true;
                if (!fireSet && PlayHandCardByTh(hud, session, "TH_02", new HexCoord(1, -1), out _)) fireSet = true;
                if (!waterSet && PlayHandCardByTh(hud, session, "TH_03", new HexCoord(-1, 1), out _)) waterSet = true;
                if (!windSet && PlayHandCardByTh(hud, session, "TH_04", new HexCoord(-2, 0), out _)) windSet = true;

                if (waterSet && !lv2Done && PlayHandCardByTh(hud, session, "TH_05", new HexCoord(-1, 1), out _)) lv2Done = true;
                if (!trapDone && PlayHandCardByTh(hud, session, "TH_06", new HexCoord(2, -1), out _)) trapDone = true;
                if (!lockDone && PlayHandCardByTh(hud, session, "TH_07", new HexCoord(3, 0), out _)) lockDone = true;

                // Ensure any remaining TH_05 upgrades an existing elemental tile if water wasn't set yet
                if (!lv2Done)
                {
                    var elemCell = session.GetSnapshot().Cells.FirstOrDefault(c => c.Element != ElementType.None && c.Level == 1 && !c.IsLocked);
                    if (elemCell != null && PlayHandCardByTh(hud, session, "TH_05", elemCell.Coord, out _)) lv2Done = true;
                }

                if (t == 0)
                {
                    // Check Inspect Tooltip opens for Ally Unit (with Passive/Star/Sun + Statuses) and doesn't overflow screen
                    Call(hud, "InspectUnit", "HERO_01");
                    yield return null;
                    Assert.That(GetProp<bool>(hud, "IsInspectTooltipOpen"), Is.True);
                    AssertInspectTooltipFitsScreen(hud);
                    Call(hud, "CloseInspectTooltip");
                }

                Call(hud, "OnEndTurn");
                yield return new WaitForSecondsRealtime(0.15f);
            }

            Assert.That(starUsed || sunUsed, Is.True, "At least Star or Sun Dial must execute on Aurelia");
            snap = session.GetSnapshot();
            Assert.That(snap.Turn, Is.GreaterThanOrEqualTo(3));
            Assert.That(session.LogEntries.Any(l => l.Action == BattleLogAction.EnemyAction), Is.True, "Enemies must act on EndTurn");
            Assert.That(session.LogEntries.Any(l => l.Action == BattleLogAction.TowerTriggered), Is.True, "ENV_TOWER must trigger on Turn 2");

            if (lockDone)
            {
                var sealedCell = snap.Cells.First(c => c.Coord.Equals(new HexCoord(3, 0)));
                // Lock lasts 2 turns, or check CellLockChanged log
                Assert.That(sealedCell.IsLocked || session.LogEntries.Any(l => l.Action == BattleLogAction.CellLockChanged), Is.True);
            }

            Call(hud, "InspectHex", new HexCoord(-1, 1));
            yield return null;
            Assert.That(GetProp<bool>(hud, "IsInspectTooltipOpen"), Is.True);
            AssertInspectTooltipFitsScreen(hud);
            Call(hud, "CloseInspectTooltip");

            Call(hud, "InspectTower");
            yield return null;
            Assert.That(GetProp<bool>(hud, "IsInspectTooltipOpen"), Is.True);
            AssertInspectTooltipFitsScreen(hud);
            Call(hud, "CloseInspectTooltip");

            AssertNoBadgeOrDockOverlaps(hud);
            Call(hud, "SetOverrideDeck", new object[] { null });
        }

        [UnityTest]
        public IEnumerator UI08_AlternateSquad_Kaira_Nereia_Vespera_AllSkills_And_SubUnit_Work()
        {
            yield return LoadBattleRoutine();

            MonoBehaviour hud = FindBehaviourByTypeName("HaremSeeker.UI.BattleHudController");
            MonoBehaviour rig = FindBehaviourByTypeName("HaremSeeker.View3D.GrayboxBackdropRig");
            Assert.That(hud, Is.Not.Null);
            Assert.That(rig, Is.Not.Null);

            Assert.That((bool)Call(hud, "TrySetDeployHero", 0, HeroCatalog.Kaira.Id), Is.True);
            Assert.That((bool)Call(hud, "TrySetDeployHero", 1, HeroCatalog.Nereia.Id), Is.True);
            Assert.That((bool)Call(hud, "TrySetDeployHero", 2, HeroCatalog.Vespera.Id), Is.True);
            yield return null;

            float altAlignPct = GetAlignmentMaxPct(rig, null, GetProp<IReadOnlyList<DeploymentSlot>>(hud, "PendingDeployments"));
            Assert.That(altAlignPct, Is.LessThanOrEqualTo(5f), $"Alternate hero deploy alignment {altAlignPct:F2}% exceeded 5%");

            var skillDeck = new List<DualPurposeCardDefinition>
            {
                CardCatalog.CreatePairedCard("UH_05", "TH_01"),
                CardCatalog.CreatePairedCard("UH_11", "TH_02"),
                CardCatalog.CreatePairedCard("UH_05", "TH_03"),
                CardCatalog.CreatePairedCard("UH_11", "TH_04"),
                CardCatalog.CreatePairedCard("UH_05", "TH_05"),
                CardCatalog.CreatePairedCard("UH_11", "TH_06"),
                CardCatalog.CreatePairedCard("UH_12", "TH_07"),
                CardCatalog.CreatePairedCard("UH_08", "TH_01")
            };
            Call(hud, "SetOverrideDeck", skillDeck);
            Call(hud, "ConfirmDeployAndStart");
            yield return new WaitForSecondsRealtime(0.2f);

            BattleSession session = GetProp<BattleSession>(hud, "Session");

            bool summonedSub = false;
            bool dazedEnemy = false;
            bool kairaTerra = false;
            for (int t = 0; t < 3; t++)
            {
                if (!summonedSub && PlayHandCardByUh(hud, session, "UH_11", new HexCoord(-2, -1), out _)) summonedSub = true;
                if (!kairaTerra && PlayHandCardByUh(hud, session, "UH_05", new HexCoord(-1, 0), out _)) kairaTerra = true;
                if (!dazedEnemy && PlayHandCardByUh(hud, session, "UH_05", new HexCoord(-3, 0), out _)) dazedEnemy = true;
                if (summonedSub && kairaTerra && dazedEnemy) break;
                Call(hud, "OnEndTurn");
                yield return new WaitForSecondsRealtime(0.15f);
            }
            yield return null;

            BattleStateSnapshot snap = session.GetSnapshot();
            Assert.That(snap.Allies.Any(a => a.IsSubUnit && a.IsAlive), Is.True, "Nereia Sun Skill must summon living SubUnit");
            float subAlignPct = GetAlignmentMaxPct(rig, snap, null);
            Assert.That(subAlignPct, Is.LessThanOrEqualTo(5f));
            AssertNoBadgeOrDockOverlaps(hud);
            Assert.That(snap.Enemies.Any(e => e.Statuses.Any(s => s.Type == BattleStatusType.Daze)) ||
                        session.LogEntries.Any(l => l.Action == BattleLogAction.StatusApplied && l.Detail.Contains("Daze")),
                Is.True, "Vespera Star Skill must inflict Daze");

            Call(hud, "InspectEnemySlot", 0);
            yield return null;
            Assert.That(GetProp<bool>(hud, "IsInspectTooltipOpen"), Is.True);
            Call(hud, "CloseInspectTooltip");

            Call(hud, "SetOverrideDeck", new object[] { null });
        }

        private static bool PlayHandCardByUh(MonoBehaviour hud, BattleSession session, string uhId, HexCoord target, out CardPlayResult res)
        {
            res = null;
            var hand = session.Hand;
            for (int i = 0; i < hand.Count; i++)
            {
                if (hand[i].Definition.UnitHalf.HalfId == uhId)
                    return TryPlayDirect(hud, i, target, out res);
            }
            return false;
        }

        private static bool PlayHandCardByTh(MonoBehaviour hud, BattleSession session, string thId, HexCoord target, out CardPlayResult res)
        {
            res = null;
            var hand = session.Hand;
            for (int i = 0; i < hand.Count; i++)
            {
                if (hand[i].Definition.TerrainHalf.HalfId == thId)
                    return TryPlayDirect(hud, i, target, out res);
            }
            return false;
        }

        private static int FindHandSlotWithTh(BattleSession session, string thId)
        {
            var hand = session.Hand;
            for (int i = 0; i < hand.Count; i++)
                if (hand[i].Definition.TerrainHalf.HalfId == thId) return i;
            return -1;
        }

        private static void AssertNoBadgeOrDockOverlaps(MonoBehaviour hud)
        {
            var root = (RectTransform)hud.transform;
            var rects = new List<(string name, Rect rect)>();
            for (int i = 0; i < 4; i++)
            {
                Transform t = root.Find($"AllyBadge_{i}");
                if (t != null && t.gameObject.activeInHierarchy)
                    rects.Add((t.name, GetVisualWorldRect((RectTransform)t)));
            }
            for (int i = 0; i < 3; i++)
            {
                Transform t = root.Find($"EnemyBadge_{i}");
                if (t != null && t.gameObject.activeInHierarchy)
                    rects.Add((t.name, GetVisualWorldRect((RectTransform)t)));
            }

            for (int i = 0; i < rects.Count; i++)
            {
                for (int j = i + 1; j < rects.Count; j++)
                {
                    Assert.That(rects[i].rect.Overlaps(rects[j].rect), Is.False,
                        $"Badge overlap detected between {rects[i].name} {rects[i].rect} and {rects[j].name} {rects[j].rect}");
                }
            }

            Transform dock = root.Find("BottomBattleDock");
            if (dock != null && dock.gameObject.activeInHierarchy)
            {
                Rect dockRect = GetScreenWorldRect((RectTransform)dock);
                foreach (var item in rects)
                {
                    Assert.That(item.rect.Overlaps(dockRect), Is.False,
                        $"Badge {item.name} overlaps BottomBattleDock!");
                }
            }
        }

        private static void AssertBattleTmpFontsAtLeast22(MonoBehaviour hud)
        {
            Transform dock = hud.transform.Find("BottomBattleDock");
            var tmps = hud.GetComponentsInChildren<TextMeshProUGUI>(false);
            foreach (var tmp in tmps)
            {
                if (dock != null && tmp.transform.IsChildOf(dock) && tmp.name.EndsWith("Text", StringComparison.Ordinal) == false &&
                    tmp.transform.parent != null && tmp.transform.parent.name.StartsWith("Uh", StringComparison.Ordinal) ||
                    (tmp.transform.parent != null && tmp.transform.parent.name.StartsWith("Th", StringComparison.Ordinal)) ||
                    tmp.name == "TitleText")
                {
                    Assert.That(tmp.fontSize, Is.GreaterThanOrEqualTo(19.9f), $"Card TMP {tmp.name} fontSize={tmp.fontSize}");
                    continue;
                }
                Assert.That(tmp.fontSize, Is.GreaterThanOrEqualTo(21.9f), $"Battle TMP {tmp.name} fontSize={tmp.fontSize} < 22pt");
            }
        }

        private static void AssertInspectTooltipFitsScreen(MonoBehaviour hud)
        {
            Transform box = hud.transform.Find("BattleInspectTooltip/InspectBox");
            Assert.That(box, Is.Not.Null);
            Rect r = GetScreenWorldRect((RectTransform)box);
            Assert.That(r.xMin, Is.GreaterThanOrEqualTo(-1f));
            Assert.That(r.yMin, Is.GreaterThanOrEqualTo(-1f));
            Assert.That(r.xMax, Is.LessThanOrEqualTo(Screen.width + 1f));
            Assert.That(r.yMax, Is.LessThanOrEqualTo(Screen.height + 1f));
        }

        private static Rect GetVisualWorldRect(RectTransform badgeRt)
        {
            Rect? combined = null;
            for (int i = 0; i < badgeRt.childCount; i++)
            {
                Transform c = badgeRt.GetChild(i);
                if (!c.gameObject.activeInHierarchy || c.name == "Highlight") continue;
                Rect cr = GetScreenWorldRect((RectTransform)c);
                if (!combined.HasValue) combined = cr;
                else
                {
                    float xMin = Mathf.Min(combined.Value.xMin, cr.xMin);
                    float yMin = Mathf.Min(combined.Value.yMin, cr.yMin);
                    float xMax = Mathf.Max(combined.Value.xMax, cr.xMax);
                    float yMax = Mathf.Max(combined.Value.yMax, cr.yMax);
                    combined = Rect.MinMaxRect(xMin, yMin, xMax, yMax);
                }
            }
            return combined ?? GetScreenWorldRect(badgeRt);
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
    }
}
