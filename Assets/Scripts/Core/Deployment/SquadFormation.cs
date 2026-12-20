using System;
using System.Collections.Generic;
using System.Globalization;

namespace Game.Core
{
    /// <summary>
    /// Pure-C# squad formation presets, slot mapping, editing operations, and serialization
    /// for 3-hero deployment across the 10 Ally hexes of the 20-hex board.
    /// </summary>
    public static class SquadFormation
    {
        public const int AllySlotCount = HexBoard.AllyHexCount;
        public const int RequiredHeroCount = DeploymentValidator.RequiredHeroCount;

        private static readonly HexCoord[] CanonicalAllySlotCoords =
        {
            // Front (X = -1, 3 hexes)
            new HexCoord(-1, 1), new HexCoord(-1, 0), new HexCoord(-1, -1),
            // Mid-Front (X = -2, 2 hexes)
            new HexCoord(-2, 0), new HexCoord(-2, -1),
            // Mid-Back (X = -3, 3 hexes)
            new HexCoord(-3, 1), new HexCoord(-3, 0), new HexCoord(-3, -1),
            // Back (X = -4, 2 hexes)
            new HexCoord(-4, 0), new HexCoord(-4, -1)
        };

        private static readonly IReadOnlyList<HexCoord> ReadOnlyCanonicalAllySlots =
            Array.AsReadOnly(CanonicalAllySlotCoords);

        public static IReadOnlyList<HexCoord> CanonicalAllySlots => ReadOnlyCanonicalAllySlots;

        public static int GetSlotIndex(HexCoord coord)
        {
            for (int i = 0; i < CanonicalAllySlotCoords.Length; i++)
            {
                if (CanonicalAllySlotCoords[i].Equals(coord))
                {
                    return i;
                }
            }

            return -1;
        }

        public static HexCoord GetCoordForSlot(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= AllySlotCount)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(slotIndex),
                    slotIndex,
                    $"Ally slot index must be in [0, {AllySlotCount - 1}].");
            }

            return CanonicalAllySlotCoords[slotIndex];
        }

        public static DeploymentSlot[] CreatePresetA()
        {
            return new[]
            {
                new DeploymentSlot(HeroCatalog.Aurelia.Id, new HexCoord(-1, 0)),
                new DeploymentSlot(HeroCatalog.Ignis.Id, new HexCoord(-2, -1)),
                new DeploymentSlot(HeroCatalog.Sylpha.Id, new HexCoord(-3, 0))
            };
        }

        public static DeploymentSlot[] CreatePresetB()
        {
            return new[]
            {
                new DeploymentSlot(HeroCatalog.Kaira.Id, new HexCoord(-1, 0)),
                new DeploymentSlot(HeroCatalog.Nereia.Id, new HexCoord(-2, -1)),
                new DeploymentSlot(HeroCatalog.Vespera.Id, new HexCoord(-3, 0))
            };
        }

        public static bool IsValidFormation(IReadOnlyList<DeploymentSlot> slots)
        {
            if (slots == null)
            {
                return false;
            }

            HexBoard board = HexBoard.CreateDemo20Board();
            return DeploymentValidator.Validate(board, slots, HeroCatalog.ById).IsValid;
        }

        public static DeploymentSlot[] NormalizeOrDefault(IReadOnlyList<DeploymentSlot> slots)
        {
            if (!IsValidFormation(slots))
            {
                return CreatePresetA();
            }

            var copy = new DeploymentSlot[RequiredHeroCount];
            for (int i = 0; i < RequiredHeroCount; i++)
            {
                copy[i] = new DeploymentSlot(slots[i].HeroId, slots[i].Coord);
            }

            return copy;
        }

        public static DeploymentSlot[] AssignHeroToSlot(
            IReadOnlyList<DeploymentSlot> current,
            string heroId,
            int targetSlotIndex)
        {
            if (targetSlotIndex < 0 || targetSlotIndex >= AllySlotCount)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(targetSlotIndex),
                    targetSlotIndex,
                    $"Ally slot index must be in [0, {AllySlotCount - 1}].");
            }

            if (string.IsNullOrWhiteSpace(heroId) || !HeroCatalog.ById.ContainsKey(heroId))
            {
                throw new ArgumentException($"Unknown or invalid hero id '{heroId}'.", nameof(heroId));
            }

            DeploymentSlot[] result = NormalizeOrDefault(current);
            HexCoord targetCoord = GetCoordForSlot(targetSlotIndex);

            int heroIndex = -1;
            int occupantIndex = -1;
            for (int i = 0; i < result.Length; i++)
            {
                if (string.Equals(result[i].HeroId, heroId, StringComparison.Ordinal))
                {
                    heroIndex = i;
                }

                if (result[i].Coord.Equals(targetCoord))
                {
                    occupantIndex = i;
                }
            }

            if (heroIndex >= 0)
            {
                if (heroIndex == occupantIndex)
                {
                    return result;
                }

                if (occupantIndex >= 0)
                {
                    HexCoord previousCoord = result[heroIndex].Coord;
                    result[heroIndex] = new DeploymentSlot(result[heroIndex].HeroId, targetCoord);
                    result[occupantIndex] = new DeploymentSlot(result[occupantIndex].HeroId, previousCoord);
                    return result;
                }

                result[heroIndex] = new DeploymentSlot(heroId, targetCoord);
                return result;
            }

            if (occupantIndex >= 0)
            {
                result[occupantIndex] = new DeploymentSlot(heroId, targetCoord);
                return result;
            }

            // Reserve hero onto an empty hex: drop oldest deployed hero ([0]) and append new at [2].
            result[0] = result[1];
            result[1] = result[2];
            result[2] = new DeploymentSlot(heroId, targetCoord);
            return result;
        }

        public static string Serialize(IReadOnlyList<DeploymentSlot> slots)
        {
            DeploymentSlot[] normalized = NormalizeOrDefault(slots);
            var parts = new string[normalized.Length];
            for (int i = 0; i < normalized.Length; i++)
            {
                DeploymentSlot slot = normalized[i];
                parts[i] = string.Concat(
                    slot.HeroId,
                    "@",
                    slot.Coord.X.ToString(CultureInfo.InvariantCulture),
                    ",",
                    slot.Coord.Y.ToString(CultureInfo.InvariantCulture));
            }

            return string.Join(";", parts);
        }

        public static bool TryDeserialize(string raw, out DeploymentSlot[] slots)
        {
            slots = null;
            if (string.IsNullOrEmpty(raw))
            {
                return false;
            }

            string[] entries = raw.Split(';');
            if (entries.Length != RequiredHeroCount)
            {
                return false;
            }

            var parsed = new DeploymentSlot[RequiredHeroCount];
            for (int i = 0; i < entries.Length; i++)
            {
                if (!TryParseSlotEntry(entries[i], out parsed[i]))
                {
                    return false;
                }
            }

            if (!IsValidFormation(parsed))
            {
                return false;
            }

            slots = parsed;
            return true;
        }

        private static bool TryParseSlotEntry(string entry, out DeploymentSlot slot)
        {
            slot = default;
            if (string.IsNullOrEmpty(entry))
            {
                return false;
            }

            int atIndex = entry.IndexOf('@');
            if (atIndex <= 0 || atIndex != entry.LastIndexOf('@') || atIndex >= entry.Length - 1)
            {
                return false;
            }

            string heroId = entry.Substring(0, atIndex);
            if (string.IsNullOrWhiteSpace(heroId) || heroId.Length != heroId.Trim().Length)
            {
                return false;
            }

            string coordPart = entry.Substring(atIndex + 1);
            int commaIndex = coordPart.IndexOf(',');
            if (commaIndex <= 0 || commaIndex != coordPart.LastIndexOf(',') || commaIndex >= coordPart.Length - 1)
            {
                return false;
            }

            string xText = coordPart.Substring(0, commaIndex);
            string yText = coordPart.Substring(commaIndex + 1);
            if (!TryParseStrictInt(xText, out int x) || !TryParseStrictInt(yText, out int y))
            {
                return false;
            }

            slot = new DeploymentSlot(heroId, new HexCoord(x, y));
            return true;
        }

        private static bool TryParseStrictInt(string text, out int value)
        {
            value = 0;
            if (string.IsNullOrEmpty(text) || text[0] == '+')
            {
                return false;
            }

            return int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value);
        }
    }
}
