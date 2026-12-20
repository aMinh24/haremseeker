using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    [TestFixture]
    public sealed class QuickMatchDeckPresetTests
    {
        [Test]
        public void DefaultPreset_Has12SlotsMatchingCardCatalogDefaultCards()
        {
            var preset = new QuickMatchDeckPreset();

            Assert.That(preset.Count, Is.EqualTo(12));
            Assert.That(preset.Slots.Count, Is.EqualTo(12));
            Assert.That(preset.IsDefaultDeck, Is.True);
            Assert.That(QuickMatchDeckPreset.SuggestedCards.Count, Is.EqualTo(24));
            Assert.That(QuickMatchDeckPreset.All144Cards.Count, Is.EqualTo(144));

            IReadOnlyList<DualPurposeCardDefinition> defaults = CardCatalog.DefaultCards;
            for (int i = 0; i < 12; i++)
            {
                Assert.That(preset.GetSlot(i).CardId, Is.EqualTo(defaults[i].CardId));
                Assert.That(preset.GetSlot(i).PairKey, Is.EqualTo(defaults[i].PairKey));
                Assert.That(preset.GetSlot(i), Is.SameAs(defaults[i]));

                DeckSlotPair pair = preset.GetSlotPair(i);
                Assert.That(pair.UnitHalfId, Is.EqualTo(defaults[i].UnitHalf.HalfId));
                Assert.That(pair.TerrainHalfId, Is.EqualTo(defaults[i].TerrainHalf.HalfId));
            }
        }

        [Test]
        public void ReplaceSlot_SupportsAll144Combinations_All24Suggested_Duplicates_AndResetToDefault()
        {
            var preset = new QuickMatchDeckPreset();

            // 1) Verify every single one of the 144 (12 UH x 12 TH) combinations can be placed into a slot
            IReadOnlyList<UnitHalfDefinition> unitHalves = CardCatalog.UnitHalves;
            IReadOnlyList<TerrainHalfDefinition> terrainHalves = CardCatalog.TerrainHalves;
            int slotCursor = 0;
            int verified144Count = 0;

            for (int u = 0; u < unitHalves.Count; u++)
            {
                for (int t = 0; t < terrainHalves.Count; t++)
                {
                    int targetSlot = slotCursor % QuickMatchDeckPreset.SlotCount;
                    DeckPresetResult res = preset.ReplaceSlot(targetSlot, unitHalves[u].HalfId, terrainHalves[t].HalfId);

                    Assert.That(res.Success, Is.True, $"Failed on ({unitHalves[u].HalfId}, {terrainHalves[t].HalfId}): {res.Message}");
                    Assert.That(res.FailureReason, Is.EqualTo(DeckPresetFailureReason.None));
                    Assert.That(preset.GetSlot(targetSlot).UnitHalf.HalfId, Is.EqualTo(unitHalves[u].HalfId));
                    Assert.That(preset.GetSlot(targetSlot).TerrainHalf.HalfId, Is.EqualTo(terrainHalves[t].HalfId));

                    slotCursor++;
                    verified144Count++;
                }
            }

            Assert.That(verified144Count, Is.EqualTo(144));

            // 2) Verify all 24 suggested cards (12 Default + 12 Curated CUR_01..CUR_12)
            IReadOnlyList<DualPurposeCardDefinition> suggested24 = QuickMatchDeckPreset.SuggestedCards;
            Assert.That(suggested24.Count, Is.EqualTo(24));

            for (int i = 0; i < suggested24.Count; i++)
            {
                int targetSlot = i % QuickMatchDeckPreset.SlotCount;
                DeckPresetResult res = preset.ReplaceSlot(targetSlot, suggested24[i]);
                Assert.That(res.Success, Is.True);
                Assert.That(preset.GetSlot(targetSlot).PairKey, Is.EqualTo(suggested24[i].PairKey));
            }

            // 3) Verify CUR_01..CUR_12 by CuratedCardDefinition and by CuratedId / CardId / PairKey
            for (int i = 0; i < CuratedCardCatalog.All.Count; i++)
            {
                CuratedCardDefinition curated = CuratedCardCatalog.All[i];
                DeckPresetResult byDef = preset.ReplaceSlot(i, curated);
                Assert.That(byDef.Success, Is.True);
                Assert.That(preset.GetSlot(i), Is.SameAs(curated.Card));

                DeckPresetResult byCurId = preset.ReplaceSlotById(i, curated.CuratedId);
                Assert.That(byCurId.Success, Is.True);
                Assert.That(preset.GetSlot(i), Is.SameAs(curated.Card));

                DeckPresetResult byPairKey = preset.ReplaceSlotById(i, curated.PairKey);
                Assert.That(byPairKey.Success, Is.True);
                Assert.That(preset.GetSlot(i), Is.SameAs(curated.Card));
            }

            // 4) Allow duplicate pairs freely without artificial uniqueness restrictions
            Assert.That(preset.ReplaceSlot(0, "UH_02", "TH_09").Success, Is.True);
            Assert.That(preset.ReplaceSlot(1, "UH_02", "TH_09").Success, Is.True);
            Assert.That(preset.ReplaceSlotById(2, "CUR_01").Success, Is.True);
            Assert.That(preset.ReplaceSlotById(3, "CUR_01").Success, Is.True);
            Assert.That(preset.GetSlot(0).PairKey, Is.EqualTo("UH_02+TH_09"));
            Assert.That(preset.GetSlot(1).PairKey, Is.EqualTo("UH_02+TH_09"));
            Assert.That(preset.GetSlot(2).PairKey, Is.EqualTo(CuratedCardCatalog.Cur01.PairKey));
            Assert.That(preset.GetSlot(3).PairKey, Is.EqualTo(CuratedCardCatalog.Cur01.PairKey));
            Assert.That(preset.IsDefaultDeck, Is.False);

            // 5) ResetToDefault restores exact CardCatalog.DefaultCards order
            preset.ResetToDefault();
            Assert.That(preset.IsDefaultDeck, Is.True);
            for (int i = 0; i < 12; i++)
            {
                Assert.That(preset.GetSlot(i), Is.SameAs(CardCatalog.DefaultCards[i]));
            }
        }

        [Test]
        public void ExportAndRestore_RoundTrip_ProducesExact12SlotMatch_AndIsImmutable()
        {
            var original = new QuickMatchDeckPreset();
            Assert.That(original.ReplaceSlotById(0, "CUR_01").Success, Is.True);
            Assert.That(original.ReplaceSlotById(1, "CUR_06").Success, Is.True);
            Assert.That(original.ReplaceSlot(2, "UH_02", "TH_08").Success, Is.True);
            Assert.That(original.ReplaceSlot(5, "UH_10", "TH_04").Success, Is.True);
            Assert.That(original.ReplaceSlot(9, "UH_06", "TH_03").Success, Is.True);
            Assert.That(original.ReplaceSlotById(11, "CUR_12").Success, Is.True);

            QuickMatchDeckPresetData exportedData = original.ExportData();
            string exportedPayload = original.ExportSerialized();

            // Mutating original afterwards must NOT affect exportedData
            original.ResetToDefault();
            Assert.That(original.IsDefaultDeck, Is.True);
            Assert.That(exportedData.Count, Is.EqualTo(12));
            Assert.That(exportedData[0], Is.EqualTo(new DeckSlotPair("UH_01", "TH_12")));
            Assert.That(exportedData[2], Is.EqualTo(new DeckSlotPair("UH_02", "TH_08")));
            Assert.That(exportedData[11], Is.EqualTo(new DeckSlotPair("UH_11", "TH_10")));

            // Restore into a new instance via TryFromData
            Assert.That(QuickMatchDeckPreset.TryFromData(exportedData, out QuickMatchDeckPreset fromData, out DeckPresetResult fromDataRes), Is.True);
            Assert.That(fromDataRes.Success, Is.True);

            // Restore into another instance via RestoreFromSerialized
            var fromSerialized = new QuickMatchDeckPreset();
            DeckPresetResult restoreSerRes = fromSerialized.RestoreFromSerialized(exportedPayload);
            Assert.That(restoreSerRes.Success, Is.True);

            // Verify Deserialize -> Restore round-trip too
            Assert.That(QuickMatchDeckPresetData.TryDeserialize(exportedPayload, out QuickMatchDeckPresetData deserializedData), Is.True);
            Assert.That(deserializedData, Is.EqualTo(exportedData));

            for (int i = 0; i < 12; i++)
            {
                Assert.That(fromData.GetSlotPair(i), Is.EqualTo(exportedData[i]));
                Assert.That(fromSerialized.GetSlotPair(i), Is.EqualTo(exportedData[i]));
                Assert.That(fromData.GetSlot(i).CardId, Is.EqualTo(fromSerialized.GetSlot(i).CardId));
            }
        }

        [Test]
        public void InvalidReplaceSlotOrRestore_RejectsWithoutMutatingValidPreset()
        {
            var preset = new QuickMatchDeckPreset();
            Assert.That(preset.ReplaceSlotById(0, "CUR_03").Success, Is.True);
            Assert.That(preset.ReplaceSlot(4, "UH_05", "TH_09").Success, Is.True);
            Assert.That(preset.ReplaceSlotById(11, "CUR_10").Success, Is.True);

            QuickMatchDeckPresetData expectedSnapshot = preset.ExportData();
            int changeEventCount = 0;
            preset.PresetChanged += () => changeEventCount++;

            // 1) Invalid slot indices
            AssertFailurePreservesPreset(preset, expectedSnapshot, () => preset.ReplaceSlot(-1, "UH_01", "TH_01"), DeckPresetFailureReason.InvalidSlotIndex);
            AssertFailurePreservesPreset(preset, expectedSnapshot, () => preset.ReplaceSlot(12, "UH_01", "TH_01"), DeckPresetFailureReason.InvalidSlotIndex);
            AssertFailurePreservesPreset(preset, expectedSnapshot, () => preset.ReplaceSlotById(-1, "CUR_01"), DeckPresetFailureReason.InvalidSlotIndex);
            AssertFailurePreservesPreset(preset, expectedSnapshot, () => preset.ReplaceSlotById(12, "CARD_01"), DeckPresetFailureReason.InvalidSlotIndex);

            // 2) Unknown, null, empty, or swapped UnitHalf / TerrainHalf IDs
            AssertFailurePreservesPreset(preset, expectedSnapshot, () => preset.ReplaceSlot(0, null, "TH_01"), DeckPresetFailureReason.InvalidUnitHalfId);
            AssertFailurePreservesPreset(preset, expectedSnapshot, () => preset.ReplaceSlot(0, "", "TH_01"), DeckPresetFailureReason.InvalidUnitHalfId);
            AssertFailurePreservesPreset(preset, expectedSnapshot, () => preset.ReplaceSlot(0, "   ", "TH_01"), DeckPresetFailureReason.InvalidUnitHalfId);
            AssertFailurePreservesPreset(preset, expectedSnapshot, () => preset.ReplaceSlot(0, "UH_99", "TH_01"), DeckPresetFailureReason.InvalidUnitHalfId);
            AssertFailurePreservesPreset(preset, expectedSnapshot, () => preset.ReplaceSlot(0, "TH_01", "UH_01"), DeckPresetFailureReason.InvalidUnitHalfId);
            AssertFailurePreservesPreset(preset, expectedSnapshot, () => preset.ReplaceSlot(0, "UH_01", null), DeckPresetFailureReason.InvalidTerrainHalfId);
            AssertFailurePreservesPreset(preset, expectedSnapshot, () => preset.ReplaceSlot(0, "UH_01", ""), DeckPresetFailureReason.InvalidTerrainHalfId);
            AssertFailurePreservesPreset(preset, expectedSnapshot, () => preset.ReplaceSlot(0, "UH_01", "TH_99"), DeckPresetFailureReason.InvalidTerrainHalfId);
            AssertFailurePreservesPreset(preset, expectedSnapshot, () => preset.ReplaceSlot(0, (DualPurposeCardDefinition)null), DeckPresetFailureReason.InvalidCardDefinition);
            AssertFailurePreservesPreset(preset, expectedSnapshot, () => preset.ReplaceSlot(0, (CuratedCardDefinition)null), DeckPresetFailureReason.InvalidCardDefinition);
            AssertFailurePreservesPreset(preset, expectedSnapshot, () => preset.ReplaceSlotById(0, null), DeckPresetFailureReason.InvalidCardIdentifier);
            AssertFailurePreservesPreset(preset, expectedSnapshot, () => preset.ReplaceSlotById(0, "CUR_99"), DeckPresetFailureReason.InvalidCardIdentifier);
            AssertFailurePreservesPreset(preset, expectedSnapshot, () => preset.ReplaceSlotById(0, "CARD_99"), DeckPresetFailureReason.InvalidCardIdentifier);

            // 3) Invalid Restore(QuickMatchDeckPresetData): null, 11 cards (missing), 13 cards (extra), 0 cards
            AssertFailurePreservesPreset(preset, expectedSnapshot, () => preset.Restore(null), DeckPresetFailureReason.NullData);

            var pairs11 = Enumerable.Range(1, 11)
                .Select(i => new DeckSlotPair($"UH_{i:D2}", $"TH_{i:D2}"))
                .ToArray();
            AssertFailurePreservesPreset(
                preset,
                expectedSnapshot,
                () => preset.Restore(new QuickMatchDeckPresetData(pairs11)),
                DeckPresetFailureReason.InvalidSlotCount);

            var pairs13 = Enumerable.Range(1, 12)
                .Select(i => new DeckSlotPair($"UH_{i:D2}", $"TH_{i:D2}"))
                .Concat(new[] { new DeckSlotPair("UH_01", "TH_01") })
                .ToArray();
            AssertFailurePreservesPreset(
                preset,
                expectedSnapshot,
                () => preset.Restore(new QuickMatchDeckPresetData(pairs13)),
                DeckPresetFailureReason.InvalidSlotCount);

            AssertFailurePreservesPreset(
                preset,
                expectedSnapshot,
                () => preset.Restore(new QuickMatchDeckPresetData((IReadOnlyList<DeckSlotPair>)null)),
                DeckPresetFailureReason.InvalidSlotCount);

            // 4) 12 slots where slots 0..5 are valid & different, but slot 6 has invalid/null UH or TH -> must reject atomically
            DeckSlotPair[] badUhAtSlot6 = QuickMatchDeckPresetData.CreateDefault().Slots.ToArray();
            badUhAtSlot6[0] = new DeckSlotPair("UH_02", "TH_05");
            badUhAtSlot6[6] = new DeckSlotPair("UH_UNKNOWN", "TH_07");
            DeckPresetResult badUhRes = AssertFailurePreservesPreset(
                preset,
                expectedSnapshot,
                () => preset.Restore(new QuickMatchDeckPresetData(badUhAtSlot6)),
                DeckPresetFailureReason.InvalidUnitHalfId);
            Assert.That(badUhRes.FailedSlotIndex, Is.EqualTo(6));

            DeckSlotPair[] nullThAtSlot9 = QuickMatchDeckPresetData.CreateDefault().Slots.ToArray();
            nullThAtSlot9[0] = new DeckSlotPair("UH_04", "TH_02");
            nullThAtSlot9[9] = new DeckSlotPair("UH_10", null);
            DeckPresetResult nullThRes = AssertFailurePreservesPreset(
                preset,
                expectedSnapshot,
                () => preset.Restore(new QuickMatchDeckPresetData(nullThAtSlot9)),
                DeckPresetFailureReason.InvalidTerrainHalfId);
            Assert.That(nullThRes.FailedSlotIndex, Is.EqualTo(9));

            // 5) Invalid serialized payloads
            AssertFailurePreservesPreset(preset, expectedSnapshot, () => preset.RestoreFromSerialized(null), DeckPresetFailureReason.InvalidSerializedPayload);
            AssertFailurePreservesPreset(preset, expectedSnapshot, () => preset.RestoreFromSerialized("   "), DeckPresetFailureReason.InvalidSerializedPayload);
            AssertFailurePreservesPreset(preset, expectedSnapshot, () => preset.RestoreFromSerialized("UH_01+TH_01;UH_02+TH_02"), DeckPresetFailureReason.InvalidSlotCount);
            AssertFailurePreservesPreset(preset, expectedSnapshot, () => preset.RestoreFromSerialized(string.Join(";", pairs13.Select(p => p.PairKey))), DeckPresetFailureReason.InvalidSlotCount);
            AssertFailurePreservesPreset(preset, expectedSnapshot, () => preset.RestoreFromSerialized(string.Join(";", Enumerable.Repeat("INVALID_TOKEN", 12))), DeckPresetFailureReason.InvalidSerializedPayload);

            Assert.That(changeEventCount, Is.EqualTo(0), "PresetChanged must never fire on rejected operations.");
        }

        [Test]
        public void QuickMatchIntegration_PlaysCuratedAndCrossPairedCardsViaBothHalves_AndIsolatesRunningSession()
        {
            var preset = new QuickMatchDeckPreset();

            // Replace slots 0..5 with CUR_01 (UH_01+TH_12, Cost 1) and slots 6..11 with custom 144 cross-pair (UH_02+TH_03, Cost 1)
            for (int i = 0; i < 6; i++)
            {
                Assert.That(preset.ReplaceSlotById(i, "CUR_01").Success, Is.True);
            }
            for (int i = 6; i < 12; i++)
            {
                Assert.That(preset.ReplaceSlot(i, "UH_02", "TH_03").Success, Is.True);
            }

            IReadOnlyList<DualPurposeCardDefinition> customDeck = preset.BuildDeck();
            Assert.That(customDeck.Count, Is.EqualTo(12));

            BattleConfig config = BattleConfig.CreateQuickMatch(seed: 20261220UL, customDeck: customDeck);
            BattleSession session = BattleSession.CreateQuickMatch(
                seed: config.Seed,
                customAllyDeployments: config.AllyDeployments,
                customEnemyDeployments: config.EnemyDeployments,
                customDeck: config.DeckCards);

            // Mutate and reset preset AFTER creating BattleSession: neither builtDeck nor running session may be affected
            Assert.That(preset.ReplaceSlot(0, "UH_12", "TH_11").Success, Is.True);
            preset.ResetToDefault();
            Assert.That(preset.IsDefaultDeck, Is.True);
            Assert.That(customDeck.Count(c => c.PairKey == CuratedCardCatalog.Cur01.PairKey), Is.EqualTo(6));
            Assert.That(customDeck.Count(c => c.PairKey == "UH_02+TH_03"), Is.EqualTo(6));

            Assert.That(session.Hand.Count, Is.EqualTo(4));
            Assert.That(session.DrawPileCount, Is.EqualTo(8));
            Assert.That(session.Hand.All(c =>
                c.Definition.PairKey == CuratedCardCatalog.Cur01.PairKey || c.Definition.PairKey == "UH_02+TH_03"), Is.True);

            var allyAureliaCoord = new HexCoord(-1, 0);
            var enemyGolemCoord = new HexCoord(1, 0);
            var emptyAllyTileA = new HexCoord(-4, 0);
            var emptyAllyTileB = new HexCoord(-1, -1);

            bool playedCuratedUnit = false;
            bool playedCuratedTerrain = false;
            bool playedCrossPairUnit = false;
            bool playedCrossPairTerrain = false;

            // Across Turn 1 and Turn 2 (8 cards drawn out of 6+6), we are guaranteed to draw >= 2 of each
            for (int turn = 0; turn < 2; turn++)
            {
                if (session.Outcome != BattleOutcome.Ongoing)
                {
                    break;
                }

                // Play up to 3 Energy worth of cards each turn
                while (session.Energy > 0 && session.Hand.Count > 0 && session.Outcome == BattleOutcome.Ongoing)
                {
                    CardInstanceSnapshot targetCard = null;
                    CardHalfType halfToPlay = CardHalfType.Unit;
                    HexCoord targetCoord = default;

                    if (!playedCuratedUnit)
                    {
                        targetCard = session.Hand.FirstOrDefault(c => c.Definition.PairKey == CuratedCardCatalog.Cur01.PairKey);
                        if (targetCard != null)
                        {
                            halfToPlay = CardHalfType.Unit;
                            targetCoord = allyAureliaCoord;
                        }
                    }

                    if (targetCard == null && !playedCuratedTerrain)
                    {
                        targetCard = session.Hand.FirstOrDefault(c => c.Definition.PairKey == CuratedCardCatalog.Cur01.PairKey);
                        if (targetCard != null)
                        {
                            halfToPlay = CardHalfType.Terrain;
                            targetCoord = emptyAllyTileA;
                        }
                    }

                    if (targetCard == null && !playedCrossPairUnit)
                    {
                        targetCard = session.Hand.FirstOrDefault(c => c.Definition.PairKey == "UH_02+TH_03");
                        if (targetCard != null)
                        {
                            halfToPlay = CardHalfType.Unit;
                            targetCoord = enemyGolemCoord;
                        }
                    }

                    if (targetCard == null && !playedCrossPairTerrain)
                    {
                        targetCard = session.Hand.FirstOrDefault(c => c.Definition.PairKey == "UH_02+TH_03");
                        if (targetCard != null)
                        {
                            halfToPlay = CardHalfType.Terrain;
                            targetCoord = emptyAllyTileB;
                        }
                    }

                    if (targetCard == null)
                    {
                        break;
                    }

                    var req = new CardPlayRequest(targetCard.InstanceId, targetCoord, halfToPlay, sourceUnitId: "HERO_01");
                    CardPlayResult canPlay = session.CanPlayCard(req);
                    Assert.That(canPlay.Success, Is.True, $"CanPlayCard failed for {targetCard.Definition.PairKey} ({halfToPlay}): {canPlay.Message}");

                    CardPlayResult playRes = session.PlayCard(req);
                    Assert.That(playRes.Success, Is.True, $"PlayCard failed for {targetCard.Definition.PairKey} ({halfToPlay}): {playRes.Message}");
                    Assert.That(playRes.PlayedHalf, Is.EqualTo(halfToPlay));

                    if (targetCard.Definition.PairKey == CuratedCardCatalog.Cur01.PairKey)
                    {
                        if (halfToPlay == CardHalfType.Unit) playedCuratedUnit = true;
                        else playedCuratedTerrain = true;
                    }
                    else
                    {
                        if (halfToPlay == CardHalfType.Unit) playedCrossPairUnit = true;
                        else playedCrossPairTerrain = true;
                    }
                }

                if (playedCuratedUnit && playedCuratedTerrain && playedCrossPairUnit && playedCrossPairTerrain)
                {
                    break;
                }

                EndTurnResult endTurn = session.EndTurn();
                Assert.That(endTurn.Success, Is.True);
            }

            Assert.That(playedCuratedUnit, Is.True, "Expected to play Curated card Unit half in Quick Match.");
            Assert.That(playedCuratedTerrain, Is.True, "Expected to play Curated card Terrain half in Quick Match.");
            Assert.That(playedCrossPairUnit, Is.True, "Expected to play custom 144 cross-paired card Unit half in Quick Match.");
            Assert.That(playedCrossPairTerrain, Is.True, "Expected to play custom 144 cross-paired card Terrain half in Quick Match.");

            BattleStateSnapshot snapshot = session.GetSnapshot();
            BattleCellSnapshot towerCell = snapshot.Cells.First(c => c.Coord == emptyAllyTileA);
            BattleCellSnapshot waterCell = snapshot.Cells.First(c => c.Coord == emptyAllyTileB);
            Assert.That(towerCell.HasStructure, Is.True, "CUR_01 TH_12 Watchtower should be placed on (-4,0).");
            Assert.That(waterCell.Element, Is.EqualTo(ElementType.Water), "Cross-pair TH_03 Water Hex should transform (-1,-1) to Water.");
        }

        private static DeckPresetResult AssertFailurePreservesPreset(
            QuickMatchDeckPreset preset,
            QuickMatchDeckPresetData expectedSnapshot,
            Func<DeckPresetResult> action,
            DeckPresetFailureReason expectedReason)
        {
            DeckPresetResult result = action();
            Assert.That(result.Success, Is.False);
            Assert.That(result.FailureReason, Is.EqualTo(expectedReason));
            Assert.That(preset.ExportData(), Is.EqualTo(expectedSnapshot), "Preset state must remain unchanged after failed operation.");
            return result;
        }
    }
}
