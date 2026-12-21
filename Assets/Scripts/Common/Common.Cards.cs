using System;
using System.Collections.Generic;
using System.Linq;

public partial class Common
{
    public static Dictionary<string, string[]> TerrainEffectsNoteByCardID = new()
    {
        { "HC-82", new[] { "yam_troop" } },
        { "HC-83", new[] { "sol_troop" } },
        { "HC-84", new[] { "pan_troop" } },
        { "HC-85", new[] { "shu_troop" } },

        { "HC-77", new[] { "aer_buff", "aer_debuff" } },
        { "HC-22", new[] { "aer_buff", "aer_debuff" } },
        { "HC-18", new[] { "aer_buff", "aer_debuff" } },
        { "HC-04", new[] { "aer_buff", "aer_debuff" } },
        { "HC-03", new[] { "aer_buff", "aer_debuff" } },
        { "HC-78", new[] { "ignis_buff", "ignis_debuff" } },
        { "HC-19", new[] { "ignis_buff", "ignis_debuff" } },
        { "HC-17", new[] { "ignis_buff", "ignis_debuff" } },
        { "HC-06", new[] { "ignis_buff", "ignis_debuff" } },
        { "HC-05", new[] { "ignis_buff", "ignis_debuff" } },
        { "HC-75", new[] { "terra_buff", "terra_debuff" } },
        { "HC-20", new[] { "terra_buff", "terra_debuff" } }, 
        { "HC-16", new[] { "terra_buff", "terra_debuff" } },
        { "HC-02", new[] { "terra_buff", "terra_debuff" } },
        { "HC-01", new[] { "terra_buff", "terra_debuff" } },
        { "HC-76", new[] { "aqua_buff", "aqua_debuff" } },
        { "HC-21", new[] { "aqua_buff", "aqua_debuff" } },
        { "HC-15", new[] { "aqua_buff", "aqua_debuff" } },
        { "HC-08", new[] { "aqua_buff", "aqua_debuff" } },
        { "HC-07", new[] { "aqua_buff", "aqua_debuff" } },
        { "HC-64", new[] { "flamengo_effect" } },
        { "HC-65", new[] { "airbas_effect" } },
        { "HC-66", new[] { "rocky_effect" } },
        { "HC-67", new[] { "qaterlulu_effect" } },
        { "HC-80", new[] { "undine_effect" } },
        { "HC-13", new[] { "spirit_call_effect" } },
        { "UC-05", new[] { "star_dial_effect" } },
        { "UC-07", new[] { "moon_dial_effect" } },
        { "UC-09", new[] { "sun_dial_effect" } },
    };

    public static List<CardInfo> genCardList(
        string clientId,
        int quantity = 1,
        List<string> requiredUnitShardIds = null,
        List<string> requiredTerrainShardIds = null,
        List<string> excludedCardIds = null,
        List<string> excludedTerrainShardIds = null,
        List<string> excludedUnitShardIds = null,
        int minSkull = -1, int maxSkull = -1)
    {
        var cards = new List<CardInfo>();
        var unitShards = new List<UnitShard>();
        var terrainShards = new List<TerrainShard>();

        unitShards.AddRange(RuneInfoData.unitShards.Where(x =>
        {
            if (ServerController.IsDevServer)
            {
                return true;
            }

            return !x.note.Contains("[DISABLED]");
        }));
        terrainShards.AddRange(RuneInfoData.terrainShards.Where(x =>
        {
            if (ServerController.IsDevServer)
            {
                return true;
            }

            return !x.note.Contains("[DISABLED]");
        }));

        if (requiredUnitShardIds is not null)
            unitShards = unitShards.FindAll(s => requiredUnitShardIds.Contains(s.id));
        if (requiredTerrainShardIds is not null)
            terrainShards = terrainShards.FindAll(s => requiredTerrainShardIds.Contains(s.id));

        excludedUnitShardIds ??= new List<string>();
        excludedTerrainShardIds ??= new List<string>();
        if (excludedCardIds is not null)
        {
            foreach (var item in excludedCardIds)
            {
                var parts = item.Split(("|"));
                var unitShardId = parts[^2];
                var terrainShardId = parts[^1];
                excludedUnitShardIds.ForceAdd(unitShardId);
                excludedTerrainShardIds.ForceAdd(terrainShardId);
            }
        }

        unitShards = Common.Shuffle(unitShards.FindAll(s => !excludedUnitShardIds.Contains(s.id)));
        terrainShards = Common.Shuffle(terrainShards.FindAll(s => !excludedTerrainShardIds.Contains(s.id)));
        var maxGenCount = Math.Min(unitShards.Count * terrainShards.Count, quantity);

        while (cards.Count < maxGenCount)
        {
            if (unitShards.Count == 0 || terrainShards.Count == 0) break;

            var unitShard = unitShards[random.Next(0, unitShards.Count)];
            var terrainShard = terrainShards[random.Next(0, terrainShards.Count)];

            var card = CardInfo.init(clientId, unitShard, terrainShard);
            if (minSkull > -1 && card.cardLoad < minSkull) continue;
            if (maxSkull > -1 && card.cardLoad > maxSkull) continue;
            if (cards.Any(c => c.id == card.id)) continue;
            cards.Add(card);
        }
        return cards;
    }

    public static List<ElementType> GetRelateElements(ElementType elementType, bool getConflictElement)
    {
        var result = new List<ElementType>();
        switch (elementType)
        {
            case ElementType.Earth:
                result.Add(getConflictElement ? ElementType.Water : ElementType.Earth);
                break;
            case ElementType.Water:
                result.Add(getConflictElement ? ElementType.Fire : ElementType.Water);
                break;
            case ElementType.Fire:
                result.Add(getConflictElement ? ElementType.Wind : ElementType.Fire);
                break;
            case ElementType.Wind:
                result.Add(getConflictElement ? ElementType.Earth : ElementType.Wind);
                break;
            default:
            case ElementType.None:
                return result;
        }

        return result;
    }

    public static List<ElementType> GetRelateUnitElements(ElementType elementType, bool getConflictElement)
    {
        var result = new List<ElementType>();
        switch (elementType)
        {
            case ElementType.Earth:
                result.Add(getConflictElement ? ElementType.Wind : ElementType.Earth);
                break;
            case ElementType.Water:
                result.Add(getConflictElement ? ElementType.Earth : ElementType.Water);
                break;
            case ElementType.Fire:
                result.Add(getConflictElement ? ElementType.Water : ElementType.Fire);
                break;
            case ElementType.Wind:
                result.Add(getConflictElement ? ElementType.Fire : ElementType.Wind);
                break;
            default:
            case ElementType.None:
                return result;
        }

        return result;
    }
    public static TypeRune GetTypeRune(string idRune)
    {
        if (string.IsNullOrEmpty(idRune))
        {
            throw new ArgumentException("Invalid input");
        }

        string prefix = idRune.Substring(0, 2).ToUpper(); // Lấy hai ký tự đầu tiên và chuyển thành chữ hoa

        switch (prefix)
        {
            case "HC":
                return TypeRune.TerrainShard;
            case "UC":
                return TypeRune.UnitShard;
            default:
                throw new ArgumentException("Unknown type rune prefix");
        }
    }
}
