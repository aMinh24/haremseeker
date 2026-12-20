using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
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
    public class HS08_SquadFormationIntegrationTests
    {
        private const string SavedSquadKey = "HS_LITE_SAVED_SQUAD_V1";

        [SetUp]
        public void SetUp()
        {
            PlayerPrefs.DeleteKey(SavedSquadKey);
            PlayerPrefs.Save();
        }

        [TearDown]
        public void TearDown()
        {
            PlayerPrefs.DeleteKey(SavedSquadKey);
            PlayerPrefs.Save();
        }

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

        private static void AssertPrimaryButtons(Transform root, params string[] paths)
        {
            for (int i = 0; i < paths.Length; i++)
            {
                Transform t = root.Find(paths[i]);
                Assert.That(t, Is.Not.Null, $"Missing primary button '{paths[i]}'.");
                Assert.That(t.gameObject.activeInHierarchy, Is.True, $"Primary button '{paths[i]}' is inactive.");
                var rt = (RectTransform)t;
                Assert.That(rt.rect.width, Is.GreaterThanOrEqualTo(131.9f), $"Primary button {paths[i]} width {rt.rect.width} < 132.");
                Assert.That(rt.rect.height, Is.GreaterThanOrEqualTo(95.9f), $"Primary button {paths[i]} height {rt.rect.height} < 96.");
            }
        }

        private static void AssertButtonsMinTouchAndNoOverlap(Transform root, params string[] paths)
        {
            var rects = new List<(string name, Rect rect)>();
            for (int i = 0; i < paths.Length; i++)
            {
                Transform t = root.Find(paths[i]);
                Assert.That(t, Is.Not.Null, $"Missing button '{paths[i]}' under '{root.name}'.");
                Assert.That(t.gameObject.activeInHierarchy, Is.True, $"Button '{paths[i]}' is not active.");
                var rt = (RectTransform)t;
                Assert.That(rt.rect.width, Is.GreaterThanOrEqualTo(95.9f), $"Button {paths[i]} width {rt.rect.width} < 96.");
                Assert.That(rt.rect.height, Is.GreaterThanOrEqualTo(95.9f), $"Button {paths[i]} height {rt.rect.height} < 96.");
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

        private IEnumerator LoadMainSceneAndGoLobby()
        {
            AsyncOperation op = SceneManager.LoadSceneAsync("Assets/Scenes/HaremSeeker_Main.unity", LoadSceneMode.Single);
            while (!op.isDone) yield return null;
            yield return null;
            yield return null;

            MonoBehaviour nav = FindBehaviourByTypeName("HaremSeeker.UI.UINavigationController");
            Assert.That(nav, Is.Not.Null);
            Call(nav, "ShowScreen", Enum.Parse(nav.GetType().GetProperty("ActiveScreen").PropertyType, "UI02_Lobby"));
            yield return new WaitForSecondsRealtime(0.28f);
        }

        private static void ShowScreen(MonoBehaviour nav, string screenEnumName)
        {
            Type screenEnumType = nav.GetType().GetProperty("ActiveScreen").PropertyType;
            Call(nav, "ShowScreen", Enum.Parse(screenEnumType, screenEnumName));
        }

        [UnityTest]
        public IEnumerator UI02_Lobby_OfflineClean_NoAsyncPvp_And_RealCtas()
        {
            yield return LoadMainSceneAndGoLobby();

            MonoBehaviour nav = FindBehaviourByTypeName("HaremSeeker.UI.UINavigationController");
            MonoBehaviour lobby = FindBehaviourByTypeName("HaremSeeker.UI.LobbyScreenController");
            Assert.That(lobby, Is.Not.Null);

            Transform asyncPvp = lobby.transform.Find("LobbyCtaRow/AsyncPvpButton");
            Assert.That(asyncPvp == null || !asyncPvp.gameObject.activeInHierarchy, Is.True,
                "ASYNC PVP must be removed or hidden in offline Lite build.");

            AssertAllTmpsAtLeast22(lobby.transform, "TopBar/CommanderName");
            AssertPrimaryButtons(lobby.transform, "LobbyCtaRow/PlayButton", "LobbyCtaRow/Quick3v3Button");
            AssertButtonsMinTouchAndNoOverlap(lobby.transform,
                "TopBar/PerfButton", "TopBar/SettingsButton",
                "LobbyCtaRow/PlayButton", "LobbyCtaRow/Quick3v3Button");

            TextMeshProUGUI squadSummary = FindTmp(lobby.transform, "SquadPill/SquadSummaryText");
            Assert.That(squadSummary.text, Does.Contain("Aurelia"));
            Assert.That(squadSummary.text, Does.Contain("Ignis"));
            Assert.That(squadSummary.text, Does.Contain("Sylpha"));

            FindButton(lobby.transform, "LobbyCtaRow/PlayButton").onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.That(GetProp<object>(nav, "ActiveScreen").ToString(), Is.EqualTo("UI06_SkyMap"));

            ShowScreen(nav, "UI02_Lobby");
            yield return new WaitForSecondsRealtime(0.2f);
            FindButton(lobby.transform, "LobbyCtaRow/Quick3v3Button").onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.That(GetProp<object>(nav, "ActiveScreen").ToString(), Is.EqualTo("UI08_Battle"));
        }

        [UnityTest]
        public IEnumerator UI03_Squad_HeroCatalog_HexPlacement_PresetAB_Persistence_AppliesToQuickMatchAndRun()
        {
            yield return LoadMainSceneAndGoLobby();

            MonoBehaviour nav = FindBehaviourByTypeName("HaremSeeker.UI.UINavigationController");
            MonoBehaviour squad = FindBehaviourByTypeName("HaremSeeker.UI.SquadScreenController");
            Assert.That(squad, Is.Not.Null);

            ShowScreen(nav, "UI03_Squad");
            yield return new WaitForSecondsRealtime(0.26f);

            AssertAllTmpsAtLeast22(squad.transform, "HeaderBar/HeaderTitle");
            AssertPrimaryButtons(squad.transform,
                "PreviewPanel/PresetABtn", "PreviewPanel/PresetBBtn", "ConfirmButton");
            AssertButtonsMinTouchAndNoOverlap(squad.transform,
                "HeaderBar/BackButton",
                "PreviewPanel/PresetABtn", "PreviewPanel/PresetBBtn",
                "ConfirmButton",
                "FormationGridPanel/HexSlot_0", "FormationGridPanel/HexSlot_1", "FormationGridPanel/HexSlot_2",
                "FormationGridPanel/HexSlot_3", "FormationGridPanel/HexSlot_4",
                "FormationGridPanel/HexSlot_5", "FormationGridPanel/HexSlot_6", "FormationGridPanel/HexSlot_7",
                "FormationGridPanel/HexSlot_8", "FormationGridPanel/HexSlot_9",
                "HeroStrip/StripRow/HeroStrip_0", "HeroStrip/StripRow/HeroStrip_1", "HeroStrip/StripRow/HeroStrip_2",
                "HeroStrip/StripRow/HeroStrip_3", "HeroStrip/StripRow/HeroStrip_4", "HeroStrip/StripRow/HeroStrip_5");

            // Check HeroCatalog stats/skills on default Aurelia
            TextMeshProUGUI prevName = FindTmp(squad.transform, "PreviewPanel/PreviewName");
            TextMeshProUGUI prevStats = FindTmp(squad.transform, "PreviewPanel/PreviewStats");
            TextMeshProUGUI prevSkills = FindTmp(squad.transform, "PreviewPanel/PreviewSkills");
            Assert.That(prevName.text, Does.Contain("Aurelia"));
            Assert.That(prevStats.text, Does.Contain($"HP {HeroCatalog.Aurelia.MaxHp}"));
            Assert.That(prevStats.text, Does.Contain($"ATK {HeroCatalog.Aurelia.Atk}"));
            Assert.That(prevStats.text, Does.Contain($"BLK {HeroCatalog.Aurelia.StartingBlock}"));
            Assert.That(prevSkills.text, Does.Contain(HeroCatalog.Aurelia.PassiveSkill.Name));
            Assert.That(prevSkills.text, Does.Contain(HeroCatalog.Aurelia.StarSkill.Name));

            // Click Preset B -> Kaira (-1,0)[slot 1], Nereia (-2,-1)[slot 4], Vespera (-3,0)[slot 6]
            FindButton(squad.transform, "PreviewPanel/PresetBBtn").onClick.Invoke();
            yield return null;
            Assert.That(FindTmp(squad.transform, "FormationGridPanel/HexSlot_1/Label").text, Is.EqualTo("KAIRA"));
            Assert.That(FindTmp(squad.transform, "FormationGridPanel/HexSlot_4/Label").text, Is.EqualTo("NEREIA"));
            Assert.That(FindTmp(squad.transform, "FormationGridPanel/HexSlot_6/Label").text, Is.EqualTo("VESPERA"));

            // Select Hero 0 (Aurelia) -> place on HexSlot_0 (-1,1) (replaces oldest Kaira)
            FindButton(squad.transform, "HeroStrip/StripRow/HeroStrip_0").onClick.Invoke();
            FindButton(squad.transform, "FormationGridPanel/HexSlot_0").onClick.Invoke();
            // Select Hero 1 (Kaira) -> place on HexSlot_8 (-4,0) (replaces oldest Nereia)
            // Result formation: Vespera@(-3,0), Aurelia@(-1,1), Kaira@(-4,0)
            FindButton(squad.transform, "HeroStrip/StripRow/HeroStrip_1").onClick.Invoke();
            FindButton(squad.transform, "FormationGridPanel/HexSlot_8").onClick.Invoke();
            yield return null;

            Assert.That(FindTmp(squad.transform, "FormationGridPanel/HexSlot_6/Label").text, Is.EqualTo("VESPERA"));
            Assert.That(FindTmp(squad.transform, "FormationGridPanel/HexSlot_0/Label").text, Is.EqualTo("AURELIA"));
            Assert.That(FindTmp(squad.transform, "FormationGridPanel/HexSlot_8/Label").text, Is.EqualTo("KAIRA"));

            FindButton(squad.transform, "ConfirmButton").onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.26f);
            Assert.That(GetProp<object>(nav, "ActiveScreen").ToString(), Is.EqualTo("UI02_Lobby"));

            string savedRaw = PlayerPrefs.GetString(SavedSquadKey, string.Empty);
            Assert.That(SquadFormation.TryDeserialize(savedRaw, out DeploymentSlot[] savedSlots), Is.True);
            var expectedCoords = new Dictionary<string, HexCoord>
            {
                { HeroCatalog.Vespera.Id, new HexCoord(-3, 0) },
                { HeroCatalog.Aurelia.Id, new HexCoord(-1, 1) },
                { HeroCatalog.Kaira.Id, new HexCoord(-4, 0) }
            };
            Assert.That(savedSlots.Length, Is.EqualTo(3));
            foreach (DeploymentSlot s in savedSlots)
            {
                Assert.That(expectedCoords.ContainsKey(s.HeroId), Is.True);
                Assert.That(s.Coord, Is.EqualTo(expectedCoords[s.HeroId]));
            }

            // Reload scene to verify PlayerPrefs persistence survives across reloads
            yield return LoadMainSceneAndGoLobby();
            nav = FindBehaviourByTypeName("HaremSeeker.UI.UINavigationController");
            MonoBehaviour lobby = FindBehaviourByTypeName("HaremSeeker.UI.LobbyScreenController");
            TextMeshProUGUI squadSummary = FindTmp(lobby.transform, "SquadPill/SquadSummaryText");
            Assert.That(squadSummary.text, Does.Contain("Vespera"));
            Assert.That(squadSummary.text, Does.Contain("Aurelia"));
            Assert.That(squadSummary.text, Does.Contain("Kaira"));

            // Verify Quick Match spawns exact saved squad & positions
            FindButton(lobby.transform, "LobbyCtaRow/Quick3v3Button").onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.28f);
            MonoBehaviour hud = GetProp<MonoBehaviour>(nav, "BattleHud");
            Call(hud, "ConfirmDeployAndStart");
            yield return null;

            IBattleSession quickSession = GetProp<IBattleSession>(hud, "ActiveSession");
            Assert.That(quickSession, Is.Not.Null);
            BattleStateSnapshot quickSnap = quickSession.GetSnapshot();
            Assert.That(quickSnap.Allies.Count, Is.EqualTo(3));
            foreach (var kv in expectedCoords)
            {
                BattleUnitSnapshot u = quickSnap.Allies.SingleOrDefault(a => a.DefinitionId == kv.Key);
                Assert.That(u, Is.Not.Null, $"Quick Match missing saved hero {kv.Key}");
                Assert.That(u.Coord, Is.EqualTo(kv.Value), $"Quick Match wrong hex for {kv.Key}");
            }

            // Return to Lobby and verify Sky Run spawns exact saved squad & positions
            ShowScreen(nav, "UI02_Lobby");
            yield return new WaitForSecondsRealtime(0.2f);
            FindButton(lobby.transform, "LobbyCtaRow/PlayButton").onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.25f);

            IRunController run = GetProp<IRunController>(nav, "RunController");
            Assert.That(run.Squad.Count, Is.EqualTo(3));
            foreach (var kv in expectedCoords)
            {
                RunHeroSnapshot rh = run.Squad.SingleOrDefault(h => h.HeroId == kv.Key);
                Assert.That(rh, Is.Not.Null, $"RunController missing saved hero {kv.Key}");
                Assert.That(rh.DeploymentCoord, Is.EqualTo(kv.Value), $"RunController wrong hex for {kv.Key}");
            }

            Call(nav, "EnterRunNode", 0);
            yield return new WaitForSecondsRealtime(0.25f);
            Call(hud, "ConfirmDeployAndStart");
            yield return null;

            IBattleSession runSession = GetProp<IBattleSession>(hud, "ActiveSession");
            Assert.That(runSession, Is.Not.Null);
            BattleStateSnapshot runBattleSnap = runSession.GetSnapshot();
            Assert.That(runBattleSnap.Allies.Count, Is.EqualTo(3));
            foreach (var kv in expectedCoords)
            {
                BattleUnitSnapshot u = runBattleSnap.Allies.SingleOrDefault(a => a.DefinitionId == kv.Key);
                Assert.That(u, Is.Not.Null, $"Run battle missing saved hero {kv.Key}");
                Assert.That(u.Coord, Is.EqualTo(kv.Value), $"Run battle wrong hex for {kv.Key}");
            }
        }

        [UnityTest]
        public IEnumerator UI04_HeroDetail_All6Heroes_MatchHeroCatalogStatsAndSkills()
        {
            yield return LoadMainSceneAndGoLobby();

            MonoBehaviour nav = FindBehaviourByTypeName("HaremSeeker.UI.UINavigationController");
            MonoBehaviour detail = FindBehaviourByTypeName("HaremSeeker.UI.HeroDetailScreenController");
            Assert.That(detail, Is.Not.Null);

            ShowScreen(nav, "UI04_HeroDetail");
            yield return new WaitForSecondsRealtime(0.26f);

            AssertAllTmpsAtLeast22(detail.transform, "HeaderBar/HeaderTitle");
            AssertPrimaryButtons(detail.transform, "TestPulseButton");
            AssertButtonsMinTouchAndNoOverlap(detail.transform,
                "HeaderBar/BackButton",
                "SkillRow/SkillPassive", "SkillRow/SkillStar", "SkillRow/SkillSun",
                "TestPulseButton",
                "HeroSwitcher/SwitchRow/Switch_0", "HeroSwitcher/SwitchRow/Switch_1",
                "HeroSwitcher/SwitchRow/Switch_2", "HeroSwitcher/SwitchRow/Switch_3",
                "HeroSwitcher/SwitchRow/Switch_4", "HeroSwitcher/SwitchRow/Switch_5");

            IReadOnlyList<HeroDefinition> heroes = HeroCatalog.All;
            Assert.That(heroes.Count, Is.EqualTo(6));

            for (int i = 0; i < heroes.Count; i++)
            {
                HeroDefinition h = heroes[i];
                FindButton(detail.transform, $"HeroSwitcher/SwitchRow/Switch_{i}").onClick.Invoke();
                yield return null;

                Assert.That(FindTmp(detail.transform, "ShowcasePanel/NameTitle").text, Does.Contain(h.Name));
                Assert.That(FindTmp(detail.transform, "ShowcasePanel/NameTitle").text, Does.Contain(h.Role));
                Assert.That(FindTmp(detail.transform, "ShowcasePanel/StarsText").text, Does.Contain($"EQL {h.Eql}"));
                Assert.That(FindTmp(detail.transform, "ShowcasePanel/HPVal").text, Is.EqualTo(h.MaxHp.ToString()));
                Assert.That(FindTmp(detail.transform, "ShowcasePanel/ATKVal").text, Is.EqualTo(h.Atk.ToString()));
                Assert.That(FindTmp(detail.transform, "ShowcasePanel/SPDVal").text, Is.EqualTo(h.Spd.ToString()));
                Assert.That(FindTmp(detail.transform, "ShowcasePanel/BLKVal").text, Is.EqualTo(h.StartingBlock.ToString()));
                Assert.That(FindTmp(detail.transform, "ShowcasePanel/LoreText").text, Is.EqualTo(h.Lore));

                FindButton(detail.transform, "SkillRow/SkillPassive").onClick.Invoke();
                Assert.That(FindTmp(detail.transform, "SkillDetailPanel/SkillHead").text, Does.Contain(h.PassiveSkill.Name));
                Assert.That(FindTmp(detail.transform, "SkillDetailPanel/SkillDesc").text, Is.EqualTo(h.PassiveSkill.Description));

                FindButton(detail.transform, "SkillRow/SkillStar").onClick.Invoke();
                Assert.That(FindTmp(detail.transform, "SkillDetailPanel/SkillHead").text, Does.Contain(h.StarSkill.Name));
                Assert.That(FindTmp(detail.transform, "SkillDetailPanel/SkillDesc").text, Is.EqualTo(h.StarSkill.Description));

                FindButton(detail.transform, "SkillRow/SkillSun").onClick.Invoke();
                Assert.That(FindTmp(detail.transform, "SkillDetailPanel/SkillHead").text, Does.Contain(h.SunSkill.Name));
                Assert.That(FindTmp(detail.transform, "SkillDetailPanel/SkillDesc").text, Is.EqualTo(h.SunSkill.Description));
            }
        }
    }
}
