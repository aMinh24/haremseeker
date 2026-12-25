using System;
using System.Collections.Generic;
using System.Reflection;
using Cysharp.Threading.Tasks;
using HaremSeeker.Core.Assets;
using Newtonsoft.Json;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace HaremSeeker.Editor.Tests
{
    [TestFixture]
    public sealed class RuntimeFixesEditModeTests
    {
        private AssetService _service;

        [SetUp]
        public void SetUp()
        {
            _service = AssetService.Instance;
            _service.ResetForTest();
            BaseSceneHost.ForceClearState();
            QuitController.isAllowToQuit = true;
        }

        [TearDown]
        public void TearDown()
        {
            _service.ResetForTest();
            BaseSceneHost.ForceClearState();
            QuitController.isAllowToQuit = true;
        }

        private static T RunSync<T>(UniTask<T> task)
        {
            return task.GetAwaiter().GetResult();
        }

        private T LoadSceneScopedViaCoroutine<T>(string address) where T : UnityEngine.Object
        {
            T loaded = null;
            var routine = _service.LoadAssetCoroutine<T>(address, AssetLifetimeScope.Scene, res => loaded = res);
            while (routine.MoveNext()) { }
            return loaded;
        }

        private static void InvokeCleanup(
            bool shouldCleanUpAddressable,
            bool forceClearPersistentAddressable,
            bool isAdditiveOverSuspendedBase,
            GameScenes? lastUnloadedOverlayScene)
        {
            var method = typeof(Common).GetMethod(
                "CleanupAddressablesAfterSceneTransition",
                BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(method, "Common.CleanupAddressablesAfterSceneTransition must exist.");
            method.Invoke(null, new object[]
            {
                shouldCleanUpAddressable,
                forceClearPersistentAddressable,
                isAdditiveOverSuspendedBase,
                lastUnloadedOverlayScene
            });
        }

        private static int InvokeResolveWindowedResolutionIndex(
            IReadOnlyList<List<int>> resolutions,
            int currentIndex,
            int displayWidth,
            int displayHeight)
        {
            var method = typeof(GameSettingsController).GetMethod(
                "ResolveWindowedResolutionIndex",
                BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(method, "GameSettingsController.ResolveWindowedResolutionIndex must exist.");
            return (int)method.Invoke(null, new object[]
            {
                resolutions,
                currentIndex,
                displayWidth,
                displayHeight
            });
        }

        private static void SetBaseSceneSuspended(bool suspended)
        {
            var prop = typeof(BaseSceneHost).GetProperty(
                nameof(BaseSceneHost.IsSuspended),
                BindingFlags.Static | BindingFlags.Public);
            Assert.IsNotNull(prop);
            prop.SetValue(null, suspended);
        }

        [Test]
        public void CleanupAddressablesAfterSceneTransition_AdditiveOverSuspendedBase_PreservesPersistentAndBaseAssets()
        {
            int persistentReleased = 0;
            int baseSceneReleased = 0;
            int overlayReleased = 0;

            var persistentObj = new GameObject("PersistentBuildingSpine");
            var baseObj = new GameObject("BaseIcon");
            var overlayObj = new GameObject("OverlayFx");

            try
            {
                _service.SetCustomLoaderForTest((key, ct) =>
                {
                    if (key.Address == "building/persistent")
                    {
                        return UniTask.FromResult<(UnityEngine.Object, AsyncOperationHandle, Action)>(
                            (persistentObj, default, () => persistentReleased++));
                    }
                    if (key.Address == "base/icon")
                    {
                        return UniTask.FromResult<(UnityEngine.Object, AsyncOperationHandle, Action)>(
                            (baseObj, default, () => baseSceneReleased++));
                    }
                    return UniTask.FromResult<(UnityEngine.Object, AsyncOperationHandle, Action)>(
                        (overlayObj, default, () => overlayReleased++));
                });

                _service.OnAfterSceneLoaded(GameScenes.BaseScene);
                var lp = RunSync(_service.AcquireAssetAsync<GameObject>("building/persistent", AssetLifetimeScope.Persistent));
                var baseLoaded = LoadSceneScopedViaCoroutine<GameObject>("base/icon");
                lp.Dispose();
                Assert.AreSame(baseObj, baseLoaded);

                SetBaseSceneSuspended(true);
                _service.OnAfterSceneLoaded(GameScenes.Game01);
                var overlayLoaded = LoadSceneScopedViaCoroutine<GameObject>("overlay/fx");
                Assert.AreSame(overlayObj, overlayLoaded);
                Assert.AreEqual(0, baseSceneReleased, "BaseScene asset must stay alive while held by BaseScene scope.");
                Assert.AreEqual(0, overlayReleased, "Overlay asset must stay alive while held by Game01 scope.");

                // Even with forceClearPersistentAddressable == true, additive transitions over suspended BaseScene
                // must ONLY release the unloaded overlay's scope.
                InvokeCleanup(
                    shouldCleanUpAddressable: true,
                    forceClearPersistentAddressable: true,
                    isAdditiveOverSuspendedBase: true,
                    lastUnloadedOverlayScene: GameScenes.Game01);

                Assert.AreEqual(0, persistentReleased, "Persistent asset must NOT be released while BaseScene is suspended.");
                Assert.AreEqual(0, baseSceneReleased, "BaseScene asset must NOT be released while BaseScene is suspended.");
                Assert.AreEqual(1, overlayReleased, "Unloaded overlay asset must be released.");

                // Re-verify single-scene transition still honors forceClearPersistentAddressable.
                SetBaseSceneSuspended(false);
                InvokeCleanup(
                    shouldCleanUpAddressable: true,
                    forceClearPersistentAddressable: true,
                    isAdditiveOverSuspendedBase: false,
                    lastUnloadedOverlayScene: null);

                Assert.AreEqual(1, baseSceneReleased, "Single-scene force clear must release BaseScene assets.");
                Assert.AreEqual(1, persistentReleased, "Single-scene force clear must release Persistent assets.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(persistentObj);
                UnityEngine.Object.DestroyImmediate(baseObj);
                UnityEngine.Object.DestroyImmediate(overlayObj);
            }
        }

        [Test]
        public void AssetService_SceneOwnership_ProtectsSharedAssetsBetweenBaseAndOverlay()
        {
            int sharedFromBaseReleased = 0;
            int sharedFromOverlayReleased = 0;

            var baseSharedObj = new GameObject("SharedFromBase");
            var overlaySharedObj = new GameObject("SharedFromOverlay");

            try
            {
                _service.SetCustomLoaderForTest((key, ct) =>
                {
                    if (key.Address == "shared/from-base")
                    {
                        return UniTask.FromResult<(UnityEngine.Object, AsyncOperationHandle, Action)>(
                            (baseSharedObj, default, () => sharedFromBaseReleased++));
                    }
                    return UniTask.FromResult<(UnityEngine.Object, AsyncOperationHandle, Action)>(
                        (overlaySharedObj, default, () => sharedFromOverlayReleased++));
                });

                // Asset loaded by BaseScene is reused by Game01 while BaseScene is suspended -> keeps BaseScene ownership.
                _service.OnAfterSceneLoaded(GameScenes.BaseScene);
                Assert.AreSame(baseSharedObj, LoadSceneScopedViaCoroutine<GameObject>("shared/from-base"));

                SetBaseSceneSuspended(true);
                _service.OnAfterSceneLoaded(GameScenes.Game01);
                Assert.AreSame(baseSharedObj, LoadSceneScopedViaCoroutine<GameObject>("shared/from-base"));

                // Asset loaded in Game01 is reused after returning to BaseScene -> BaseScene adopts ownership.
                Assert.AreSame(overlaySharedObj, LoadSceneScopedViaCoroutine<GameObject>("shared/from-overlay"));

                SetBaseSceneSuspended(false);
                _service.OnAfterSceneLoaded(GameScenes.BaseScene);
                Assert.AreSame(overlaySharedObj, LoadSceneScopedViaCoroutine<GameObject>("shared/from-overlay"));

                _service.ReleaseSceneScope(GameScenes.Game01);

                Assert.AreEqual(0, sharedFromBaseReleased, "BaseScene-owned asset reused in Game01 must survive ReleaseSceneScope(Game01).");
                Assert.AreEqual(0, sharedFromOverlayReleased, "Game01 asset adopted by BaseScene must survive ReleaseSceneScope(Game01).");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(baseSharedObj);
                UnityEngine.Object.DestroyImmediate(overlaySharedObj);
            }
        }

        [Test]
        public void QuitController_AllowsQuitByDefault()
        {
            var wantsToQuitMethod = typeof(QuitController).GetMethod(
                "WantsToQuit",
                BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(wantsToQuitMethod);
            Assert.IsTrue(QuitController.isAllowToQuit, "QuitController.isAllowToQuit must default to true.");
            Assert.IsTrue((bool)wantsToQuitMethod.Invoke(null, null), "WantsToQuit() must return true by default.");
        }

        [Test]
        public void GameSettings_IsFullScreen_DefaultsTrueAndRoundTrips()
        {
            var legacy = JsonConvert.DeserializeObject<GameSettings>("{}");
            Assert.IsNotNull(legacy);
            Assert.IsTrue(legacy.isFullScreen, "Legacy game settings JSON without isFullScreen must default to true.");

            legacy.isFullScreen = false;
            var json = JsonConvert.SerializeObject(legacy);
            var roundTripped = JsonConvert.DeserializeObject<GameSettings>(json);
            Assert.IsNotNull(roundTripped);
            Assert.IsFalse(roundTripped.isFullScreen, "isFullScreen=false must persist across serialization.");
        }

        [Test]
        public void GameSettingsController_ResolveWindowedResolutionIndex_StepsDownFromNative()
        {
            var resolutions = new List<List<int>>
            {
                new List<int> { 1024, 576 },
                new List<int> { 1280, 720 },
                new List<int> { 1366, 768 },
                new List<int> { 1600, 900 },
                new List<int> { 1920, 1080 }
            };

            var steppedDown = InvokeResolveWindowedResolutionIndex(resolutions, 4, 1920, 1080);
            Assert.AreEqual(3, steppedDown, "Switching to Windowed from native 1920x1080 should step down to 1600x900.");

            var kept = InvokeResolveWindowedResolutionIndex(resolutions, 1, 1920, 1080);
            Assert.AreEqual(1, kept, "Already-smaller resolution (1280x720) should remain unchanged.");
        }
    }
}
