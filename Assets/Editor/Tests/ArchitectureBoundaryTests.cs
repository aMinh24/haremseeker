using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace HaremSeeker.Editor.Tests
{
    [TestFixture]
    public sealed class ArchitectureBoundaryTests
    {
        private static string ScriptsRoot => Path.Combine(Application.dataPath, "Scripts");

        [Test]
        public void CoreMessaging_DoesNotDependOnOfflineBackend()
        {
            var dir = Path.Combine(ScriptsRoot, "Core", "Messaging");
            Assert.IsTrue(Directory.Exists(dir), $"Expected directory: {dir}");

            var files = Directory.GetFiles(dir, "*.cs", SearchOption.AllDirectories);
            Assert.GreaterOrEqual(files.Length, 4);

            foreach (var file in files)
            {
                var content = File.ReadAllText(file);
                Assert.IsFalse(content.Contains("using HaremSeeker.Offline;"),
                    $"{Path.GetFileName(file)} must not depend on HaremSeeker.Offline.");
                Assert.IsFalse(content.Contains("DontDestroyOnLoad"),
                    $"{Path.GetFileName(file)} must not introduce DontDestroyOnLoad singletons.");
            }
        }

        [Test]
        public void CoreAssets_DoesNotDependOnOfflineBackendOrResourcesUnloadAsset()
        {
            var dir = Path.Combine(ScriptsRoot, "Core", "Assets");
            Assert.IsTrue(Directory.Exists(dir), $"Expected directory: {dir}");

            var files = Directory.GetFiles(dir, "*.cs", SearchOption.AllDirectories);
            Assert.GreaterOrEqual(files.Length, 4);

            foreach (var file in files)
            {
                var content = File.ReadAllText(file);
                Assert.IsFalse(content.Contains("using HaremSeeker.Offline;"),
                    $"{Path.GetFileName(file)} must not depend on HaremSeeker.Offline.");
                Assert.IsFalse(content.Contains("Resources.UnloadAsset"),
                    $"{Path.GetFileName(file)} must not call Resources.UnloadAsset on Addressables assets.");
            }
        }

        [Test]
        public void SpineAnimator_DoesNotCallResourcesUnloadAsset()
        {
            var path = Path.Combine(ScriptsRoot, "Common", "SpineAnimator.cs");
            Assert.IsTrue(File.Exists(path));
            var content = File.ReadAllText(path);
            Assert.IsFalse(content.Contains("Resources.UnloadAsset"),
                "SpineAnimator must never call Resources.UnloadAsset on Addressables SkeletonDataAssets.");
        }

        [Test]
        public void Contracts_DoNotContainDirectFileIoOrOfflineStorageRepository()
        {
            var dir = Path.Combine(ScriptsRoot, "Contracts");
            Assert.IsTrue(Directory.Exists(dir), $"Expected directory: {dir}");

            var files = Directory.GetFiles(dir, "*.cs", SearchOption.AllDirectories);
            Assert.GreaterOrEqual(files.Length, 7);

            foreach (var file in files)
            {
                var content = File.ReadAllText(file);
                Assert.IsFalse(content.Contains("OfflineStorageRepository"),
                    $"{Path.GetFileName(file)} must stay decoupled from OfflineStorageRepository.");
                Assert.IsFalse(content.Contains("System.IO.File"),
                    $"{Path.GetFileName(file)} must not perform direct file IO.");
                Assert.IsFalse(content.Contains("using HaremSeeker.Offline;"),
                    $"{Path.GetFileName(file)} must not import HaremSeeker.Offline.");
                Assert.IsFalse(content.Contains("HaremSeeker.Offline"),
                    $"{Path.GetFileName(file)} must not reference HaremSeeker.Offline.");
            }
        }

        [Test]
        public void View_DoesNotDependOnOfflineBackend()
        {
            var dir = Path.Combine(ScriptsRoot, "View");
            Assert.IsTrue(Directory.Exists(dir), $"Expected directory: {dir}");

            var files = Directory.GetFiles(dir, "*.cs", SearchOption.AllDirectories);
            Assert.Greater(files.Length, 0);

            foreach (var file in files)
            {
                var content = File.ReadAllText(file);
                Assert.IsFalse(content.Contains("using HaremSeeker.Offline;"),
                    $"{file} must not import HaremSeeker.Offline.");
                Assert.IsFalse(content.Contains("HaremSeeker.Offline."),
                    $"{file} must not reference HaremSeeker.Offline directly.");
            }
        }

        [Test]
        public void Common_DoesNotDependOnOfflineBackend_ExceptAllowlist()
        {
            var dir = Path.Combine(ScriptsRoot, "Common");
            Assert.IsTrue(Directory.Exists(dir), $"Expected directory: {dir}");

            var allowlist = new[]
            {
                "CampaignController.cs",
                "RougelikeController.RewardsAndEvents.cs"
            };

            var files = Directory.GetFiles(dir, "*.cs", SearchOption.AllDirectories);
            Assert.Greater(files.Length, 0);

            foreach (var file in files)
            {
                var fileName = Path.GetFileName(file);
                if (allowlist.Contains(fileName))
                {
                    continue;
                }

                var content = File.ReadAllText(file);
                Assert.IsFalse(content.Contains("using HaremSeeker.Offline;"),
                    $"{file} must not import HaremSeeker.Offline.");
                Assert.IsFalse(content.Contains("HaremSeeker.Offline."),
                    $"{file} must not reference HaremSeeker.Offline directly.");
            }
        }

        [Test]
        public void GameStateManager_DoesNotPerformDirectFileIo()
        {
            var path = Path.Combine(ScriptsRoot, "Core", "State", "GameStateManager.cs");
            Assert.IsTrue(File.Exists(path));
            var content = File.ReadAllText(path);
            Assert.IsFalse(content.Contains("File.ReadAllText"),
                "GameStateManager must delegate storage reads through IGameStateReader.");
            Assert.IsFalse(content.Contains("File.Exists"),
                "GameStateManager must delegate storage reads through IGameStateReader.");
        }

        [Test]
        public void LocalizationAddressableSchemas_RemainPackTogether_AndHeavyGroupsPackSeparately()
        {
            var schemaDir = Path.Combine(Application.dataPath, "AddressableAssetsData", "AssetGroups", "Schemas");
            var schemas = Directory.GetFiles(schemaDir, "*_BundledAssetGroupSchema.asset");
            Assert.Greater(schemas.Length, 20);

            foreach (var schema in schemas)
            {
                var name = Path.GetFileName(schema);
                var text = File.ReadAllText(schema);
                if (name.StartsWith("Localization-"))
                {
                    StringAssert.Contains("m_BundleMode: 0", text,
                        $"{name} should stay PackTogether (0).");
                }
                else
                {
                    StringAssert.Contains("m_BundleMode: 1", text,
                        $"{name} should use PackSeparately (1).");
                }
            }
        }
    }
}
