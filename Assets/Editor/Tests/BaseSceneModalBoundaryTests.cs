using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace HaremSeeker.Editor.Tests
{
    [TestFixture]
    public sealed class BaseSceneModalBoundaryTests
    {
        private static readonly (string FieldName, string Guid, string PrefabPath)[] DetachedModals =
        {
            ("WaveDefendModalReference", "9b9d428805f3fe84b969bfa39ed40936", "Assets/Prefabs/WaveDefense/Frame Popup - WaveDefense.prefab"),
            ("TowerModeModalReference", "bdc4d19330cb50c4f9819f544a755d8e", "Assets/Prefabs/TowerMode/Frame Popup - TowerMode.prefab"),
            ("RoguelikeModeModalReference", "ab80355aebad9234c915572670ef7261", "Assets/Prefabs/Modals/Rougelike/Roguelike Version 23/Frame Popup - Roguelike.prefab"),
            ("ArenaModeModalReference", "b4aaa96da0cca4addb6f58c2f059547f", "Assets/Prefabs/Modals/ArenaMode/Frame Popup - ArenaMode 1.prefab"),
            ("GameModeModalReference", "b58c7c73ef96a4049a85a26bbdfcb0f6", "Assets/Prefabs/GameModeModal.prefab"),
            ("CardDeskModalReference", "45e01d4f03dd24311bb184470dd72c84", "Assets/Prefabs/Modals/CardDesk/CardDeskModal(M2).prefab")
        };

        private static readonly string[] LegacyDirectFieldNames =
        {
            "WaveDefendModal",
            "TowerModeModal",
            "RoguelikeModeModal",
            "ArenaModeModal",
            "GameModeModal",
            "CardDeskModal"
        };

        private static string BaseScenePath => Path.Combine(Application.dataPath, "Scenes", "BaseScene", "BaseScene.unity");
        private static string ModalBaseSceneGroupPath => Path.Combine(Application.dataPath, "AddressableAssetsData", "AssetGroups", "ModalBaseScene.asset");
        private static string ModalBaseSceneSchemaPath => Path.Combine(Application.dataPath, "AddressableAssetsData", "AssetGroups", "Schemas", "ModalBaseScene_BundledAssetGroupSchema.asset");
        private static string MainScreenControllersPath => Path.Combine(Application.dataPath, "Scripts", "View", "Scenes", "BaseScene", "MainScreenControllers.cs");

        [Test]
        public void BaseScene_HasNoDirectPrefabReferencesForDetachedModals_AndUsesAssetReferences()
        {
            Assert.IsTrue(File.Exists(BaseScenePath), $"Expected BaseScene file: {BaseScenePath}");
            var sceneText = File.ReadAllText(BaseScenePath);

            foreach (var modal in DetachedModals)
            {
                var directRefPattern = $@"fileID:\s*-?\d+,\s*guid:\s*{Regex.Escape(modal.Guid)}";
                Assert.IsFalse(
                    Regex.IsMatch(sceneText, directRefPattern, RegexOptions.IgnoreCase),
                    $"BaseScene.unity must not contain a direct prefab fileID reference for {modal.FieldName} ({modal.Guid}).");

                var assetRefPattern = $@"^\s*{Regex.Escape(modal.FieldName)}:\s*\r?\n\s+m_AssetGUID:\s*{Regex.Escape(modal.Guid)}\s*$";
                Assert.IsTrue(
                    Regex.IsMatch(sceneText, assetRefPattern, RegexOptions.Multiline),
                    $"BaseScene.unity must serialize {modal.FieldName} as an AssetReference with m_AssetGUID {modal.Guid}.");
            }
        }

        [Test]
        public void ModalBaseSceneGroup_ContainsAllSixDetachedModalGuids_WithNoDuplicates_AndPacksSeparately()
        {
            Assert.IsTrue(File.Exists(ModalBaseSceneGroupPath), $"Expected group asset: {ModalBaseSceneGroupPath}");
            Assert.IsTrue(File.Exists(ModalBaseSceneSchemaPath), $"Expected schema asset: {ModalBaseSceneSchemaPath}");

            var groupText = File.ReadAllText(ModalBaseSceneGroupPath);
            var entryMatches = Regex.Matches(groupText, @"^\s*-\s*m_GUID:\s*([0-9a-f]{32})\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase);
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (System.Text.RegularExpressions.Match match in entryMatches)
            {
                var guid = match.Groups[1].Value;
                Assert.IsTrue(seen.Add(guid), $"Duplicate m_GUID '{guid}' found in ModalBaseScene.asset.");
            }

            foreach (var modal in DetachedModals)
            {
                Assert.IsTrue(
                    seen.Contains(modal.Guid),
                    $"ModalBaseScene.asset must register {modal.PrefabPath} ({modal.Guid}).");

                var addressPattern = $@"m_GUID:\s*{Regex.Escape(modal.Guid)}\s*\r?\n\s+m_Address:\s*{Regex.Escape(modal.PrefabPath)}\s*$";
                Assert.IsTrue(
                    Regex.IsMatch(groupText, addressPattern, RegexOptions.Multiline),
                    $"ModalBaseScene.asset entry for {modal.Guid} must use address '{modal.PrefabPath}'.");
            }

            var schemaText = File.ReadAllText(ModalBaseSceneSchemaPath);
            StringAssert.Contains("m_BundleMode: 1", schemaText,
                "ModalBaseScene_BundledAssetGroupSchema must remain PackSeparately (m_BundleMode: 1).");
        }

        [Test]
        public void MainScreenControllers_UsesAssetReferencesAndAssetService_ForDetachedModals()
        {
            Assert.IsTrue(File.Exists(MainScreenControllersPath), $"Expected script: {MainScreenControllersPath}");
            var source = File.ReadAllText(MainScreenControllersPath);

            foreach (var fieldName in LegacyDirectFieldNames)
            {
                Assert.IsFalse(
                    Regex.IsMatch(source, $@"\bpublic\s+GameObject\s+{Regex.Escape(fieldName)}\b"),
                    $"MainScreenControllers must not declare direct public GameObject {fieldName}.");
            }

            foreach (var modal in DetachedModals)
            {
                Assert.IsTrue(
                    Regex.IsMatch(source, $@"\bpublic\s+AssetReference\s+{Regex.Escape(modal.FieldName)}\b"),
                    $"MainScreenControllers must declare public AssetReference {modal.FieldName}.");
            }

            StringAssert.Contains("AssetService.Instance", source,
                "MainScreenControllers must route modal loading through AssetService.Instance.");
            StringAssert.Contains("_modalCache", source,
                "MainScreenControllers must preserve static _modalCache for PerfTests compatibility.");
            StringAssert.Contains("_openingModalKeys", source,
                "MainScreenControllers must guard against duplicate concurrent modal opens.");
        }
    }
}
