using System;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading;
using Cysharp.Threading.Tasks;
using HaremSeeker.Core.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace HaremSeeker.Editor.Tests
{
    [TestFixture]
    public sealed class UIManagerTests
    {
        private static string CoreUiDir => Path.Combine(Application.dataPath, "Scripts", "Core", "UI");
        private static string ModalControllerPath => Path.Combine(Application.dataPath, "Scripts", "View", "Scenes", "CampaignMapScene", "ModalController.cs");
        private static string TowerModeScenePath => Path.Combine(Application.dataPath, "Scripts", "View", "Scenes", "Mobile_TowerModeScene", "Mobile_TowerModeScene.cs");

        [SetUp]
        public void SetUp()
        {
            UIManager.Instance.ResetForTest();
        }

        [TearDown]
        public void TearDown()
        {
            UIManager.Instance.ResetForTest();
        }

        [Test]
        public void ComputeSortingOrder_EnforcesLayerHierarchyAndStackIncrements()
        {
            var screen0 = UIManager.ComputeSortingOrder(UILayer.Screen, 0);
            var popup0 = UIManager.ComputeSortingOrder(UILayer.Popup, 0);
            var popup1 = UIManager.ComputeSortingOrder(UILayer.Popup, 1);
            var overlay0 = UIManager.ComputeSortingOrder(UILayer.Overlay, 0);
            var system0 = UIManager.ComputeSortingOrder(UILayer.System, 0);

            Assert.Less(screen0, popup0);
            Assert.Less(popup0, popup1);
            Assert.Less(popup1, overlay0);
            Assert.Less(overlay0, system0);
            Assert.AreEqual(popup0 + UIManager.SortingOrderStep, popup1);
            Assert.AreEqual(screen0, UIManager.ComputeSortingOrder(UILayer.Screen, -5));
        }

        [Test]
        public void DuplicateGuard_TryBeginOpen_And_EndOpen_PreventConcurrentDuplicates()
        {
            Assert.IsFalse(UIManager.Instance.TryBeginOpen(null));
            Assert.IsFalse(UIManager.Instance.TryBeginOpen(string.Empty));

            Assert.IsTrue(UIManager.Instance.TryBeginOpen("modal.reward"));
            Assert.IsTrue(UIManager.Instance.IsOpening("modal.reward"));
            Assert.IsFalse(UIManager.Instance.TryBeginOpen("modal.reward"));

            UIManager.Instance.EndOpen("modal.reward");
            Assert.IsFalse(UIManager.Instance.IsOpening("modal.reward"));
            Assert.IsTrue(UIManager.Instance.TryBeginOpen("modal.reward"));

            UIManager.Instance.ClearAll();
            Assert.IsFalse(UIManager.Instance.IsOpening("modal.reward"));
        }

        [Test]
        public void StackManagement_TrackPopRemoveAndClearAll_WorkDeterministically()
        {
            var ui = UIManager.Instance;
            var payloadA = new object();
            var payloadB = new object();

            var screen = ui.TrackEntry(UILayer.Screen, "base", null);
            var popupA = ui.TrackEntry(UILayer.Popup, "popupA", payloadA);
            var popupB = ui.TrackEntry(UILayer.Popup, "popupB", payloadB);
            var system = ui.TrackEntry(UILayer.System, "alert", null);

            Assert.AreEqual(4, ui.TotalOpenCount);
            Assert.AreEqual(1, ui.GetLayerCount(UILayer.Screen));
            Assert.AreEqual(2, ui.GetLayerCount(UILayer.Popup));
            Assert.AreEqual(1, ui.GetLayerCount(UILayer.System));
            Assert.IsFalse(ui.HasLayerEntries(UILayer.Overlay));
            Assert.AreSame(system, ui.PeekTop());
            Assert.AreSame(popupB, ui.PeekTop(UILayer.Popup));
            Assert.Greater(popupB.SortingOrder, popupA.SortingOrder);

            var poppedSystem = ui.PopTop();
            Assert.AreSame(system, poppedSystem);
            Assert.IsFalse(ui.HasLayerEntries(UILayer.System));

            Assert.IsTrue(ui.RemoveEntryByPayload(payloadA));
            Assert.AreEqual(1, ui.GetLayerCount(UILayer.Popup));
            Assert.AreSame(popupB, ui.PeekTop());

            Assert.IsTrue(ui.RemoveEntry(screen));
            Assert.IsFalse(ui.HasLayerEntries(UILayer.Screen));

            ui.ClearAll();
            Assert.AreEqual(0, ui.TotalOpenCount);
            Assert.IsNull(ui.PeekTop());
        }

        [Test]
        public void StaticBoundaries_ModalControllerAndTowerScene_HaveNoDirectLoadAssetAsync_AndCoreUiIsClean()
        {
            Assert.IsTrue(Directory.Exists(CoreUiDir), $"Expected directory: {CoreUiDir}");
            var coreUiFiles = Directory.GetFiles(CoreUiDir, "*.cs", SearchOption.AllDirectories);
            Assert.GreaterOrEqual(coreUiFiles.Length, 3);

            foreach (var file in coreUiFiles)
            {
                var content = File.ReadAllText(file);
                Assert.IsFalse(content.Contains("using HaremSeeker.Offline;"),
                    $"{Path.GetFileName(file)} must not depend on HaremSeeker.Offline.");
                Assert.IsFalse(content.Contains("DontDestroyOnLoad"),
                    $"{Path.GetFileName(file)} must not introduce DontDestroyOnLoad singletons.");
                Assert.IsFalse(content.Contains("Resources.UnloadAsset"),
                    $"{Path.GetFileName(file)} must not call Resources.UnloadAsset.");
            }

            Assert.IsTrue(File.Exists(ModalControllerPath));
            var modalControllerText = File.ReadAllText(ModalControllerPath);
            Assert.IsFalse(Regex.IsMatch(modalControllerText, @"\.\s*LoadAssetAsync\b"),
                "ModalController.cs must delegate Addressables loading to UIManager instead of calling LoadAssetAsync directly.");
            StringAssert.Contains("UIManager.Instance", modalControllerText,
                "ModalController.cs must delegate layering and prefab loading to UIManager.Instance.");

            Assert.IsTrue(File.Exists(TowerModeScenePath));
            var towerSceneText = File.ReadAllText(TowerModeScenePath);
            Assert.IsFalse(Regex.IsMatch(towerSceneText, @"\.\s*LoadAssetAsync\b"),
                "Mobile_TowerModeScene.cs must delegate Addressables loading to UIManager instead of calling LoadAssetAsync directly.");
            StringAssert.Contains("UIManager.Instance", towerSceneText,
                "Mobile_TowerModeScene.cs must delegate modal prefab loading to UIManager.Instance.");
        }

        [Test]
        public void SubViewHelpers_HandleNullInvalidAndCanceledReferencesSafely()
        {
            var ui = UIManager.Instance;

            var nullTask = ui.InstantiateSubViewAsync(null, null, CancellationToken.None);
            Assert.AreEqual(UniTaskStatus.Succeeded, nullTask.Status);
            Assert.IsNull(nullTask.GetAwaiter().GetResult());

            var invalidRef = new AssetReferenceGameObject(string.Empty);
            var invalidTask = ui.InstantiateSubViewAsync(invalidRef, null, CancellationToken.None);
            Assert.AreEqual(UniTaskStatus.Succeeded, invalidTask.Status);
            Assert.IsNull(invalidTask.GetAwaiter().GetResult());

            using (var cts = new CancellationTokenSource())
            {
                cts.Cancel();
                Assert.Throws<OperationCanceledException>(() =>
                {
                    ui.InstantiateSubViewAsync(invalidRef, null, cts.Token).GetAwaiter().GetResult();
                });
            }

            Assert.DoesNotThrow(() => ui.ReleaseSubViewPrefab(null));
            Assert.DoesNotThrow(() => ui.ReleaseSubViewPrefab(invalidRef));
            Assert.AreEqual(0, ui.CachedPrefabCount);
        }

        [Test]
        public void SubViewDuplicateOpenGuard_WorksWithReleaseSubViewPrefab()
        {
            var ui = UIManager.Instance;
            const string key = "subview.library.tab0";

            Assert.IsTrue(ui.TryBeginOpen(key));
            Assert.IsFalse(ui.TryBeginOpen(key));
            Assert.IsTrue(ui.IsOpening(key));

            ui.ReleasePrefab(key);
            Assert.IsFalse(ui.IsOpening(key));
            Assert.IsTrue(ui.TryBeginOpen(key));

            ui.EndOpen(key);
            Assert.IsFalse(ui.IsOpening(key));
        }
    }
}
