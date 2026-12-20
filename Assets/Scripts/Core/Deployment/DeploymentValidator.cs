using System;
using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>
    /// Single hero-to-hex deployment placement entry.
    /// </summary>
    public readonly struct DeploymentSlot
    {
        public string HeroId { get; }
        public HexCoord Coord { get; }

        public DeploymentSlot(string heroId, HexCoord coord)
        {
            HeroId = heroId ?? string.Empty;
            Coord = coord;
        }
    }

    /// <summary>
    /// Explicit rejection reasons when validating a 3-hero deployment onto the 20-hex board.
    /// </summary>
    public enum DeploymentRejectReason
    {
        None = 0,
        NullBoard = 1,
        NullPlacements = 2,
        InvalidHeroCount = 3,
        InvalidHeroId = 4,
        DuplicateHeroId = 5,
        OutOfBoardCoord = 6,
        NotAllySideCoord = 7,
        DuplicateCoord = 8,
        CellLocked = 9,
        CellOccupied = 10
    }

    /// <summary>
    /// Result of validating a deployment request.
    /// </summary>
    public sealed class DeploymentValidationResult
    {
        public bool IsValid { get; }
        public DeploymentRejectReason Reason { get; }
        public string Message { get; }
        public int FailingIndex { get; }

        private DeploymentValidationResult(bool isValid, DeploymentRejectReason reason, string message, int failingIndex)
        {
            IsValid = isValid;
            Reason = reason;
            Message = message;
            FailingIndex = failingIndex;
        }

        public static DeploymentValidationResult Ok()
        {
            return new DeploymentValidationResult(true, DeploymentRejectReason.None, string.Empty, -1);
        }

        public static DeploymentValidationResult Fail(DeploymentRejectReason reason, string message, int failingIndex = -1)
        {
            return new DeploymentValidationResult(false, reason, message ?? string.Empty, failingIndex);
        }
    }

    /// <summary>
    /// Validates deploying exactly 3 distinct heroes onto 3 distinct valid Ally hexes.
    /// </summary>
    public static class DeploymentValidator
    {
        public const int RequiredHeroCount = 3;

        public static DeploymentValidationResult Validate(
            HexBoard board,
            IReadOnlyList<DeploymentSlot> placements,
            IReadOnlyDictionary<string, HeroDefinition> heroCatalog = null)
        {
            if (board == null)
            {
                return DeploymentValidationResult.Fail(
                    DeploymentRejectReason.NullBoard,
                    "Board cannot be null.");
            }

            if (placements == null)
            {
                return DeploymentValidationResult.Fail(
                    DeploymentRejectReason.NullPlacements,
                    "Placements list cannot be null.");
            }

            if (placements.Count != RequiredHeroCount)
            {
                return DeploymentValidationResult.Fail(
                    DeploymentRejectReason.InvalidHeroCount,
                    $"Deployment requires exactly {RequiredHeroCount} heroes, got {placements.Count}.");
            }

            IReadOnlyDictionary<string, HeroDefinition> catalog = heroCatalog ?? HeroCatalog.ById;
            var seenHeroIds = new HashSet<string>(StringComparer.Ordinal);
            var seenCoords = new HashSet<HexCoord>();

            for (int i = 0; i < placements.Count; i++)
            {
                DeploymentSlot slot = placements[i];

                if (string.IsNullOrWhiteSpace(slot.HeroId) || !catalog.ContainsKey(slot.HeroId))
                {
                    return DeploymentValidationResult.Fail(
                        DeploymentRejectReason.InvalidHeroId,
                        $"Unknown or empty hero id '{slot.HeroId}' at index {i}.",
                        i);
                }

                if (!seenHeroIds.Add(slot.HeroId))
                {
                    return DeploymentValidationResult.Fail(
                        DeploymentRejectReason.DuplicateHeroId,
                        $"Duplicate hero id '{slot.HeroId}' at index {i}.",
                        i);
                }

                if (!board.IsValidCoord(slot.Coord))
                {
                    return DeploymentValidationResult.Fail(
                        DeploymentRejectReason.OutOfBoardCoord,
                        $"Coordinate {slot.Coord} at index {i} is outside the 20-hex board.",
                        i);
                }

                if (!board.IsAllySide(slot.Coord))
                {
                    return DeploymentValidationResult.Fail(
                        DeploymentRejectReason.NotAllySideCoord,
                        $"Coordinate {slot.Coord} at index {i} is not on the Ally side (X < 0).",
                        i);
                }

                if (!seenCoords.Add(slot.Coord))
                {
                    return DeploymentValidationResult.Fail(
                        DeploymentRejectReason.DuplicateCoord,
                        $"Duplicate hex coordinate {slot.Coord} at index {i}.",
                        i);
                }

                HexCellState cell = board.GetCell(slot.Coord);
                if (cell.IsLocked)
                {
                    return DeploymentValidationResult.Fail(
                        DeploymentRejectReason.CellLocked,
                        $"Hex coordinate {slot.Coord} at index {i} is locked.",
                        i);
                }

                if (cell.HasOccupantUnit || cell.HasSpawnedObject)
                {
                    return DeploymentValidationResult.Fail(
                        DeploymentRejectReason.CellOccupied,
                        $"Hex coordinate {slot.Coord} at index {i} is already occupied.",
                        i);
                }
            }

            return DeploymentValidationResult.Ok();
        }
    }
}
