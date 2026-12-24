using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using HaremSeeker.Contracts;

namespace Game.TowerMode
{
    public class TowerController : GameModeController
    {
        public PlayerTowerModeData PlayerData;

        public async Task<bool> SummarizeMatch(bool isVictory, PlayerTowerModeData opponentData)
        {
            if (!isVictory) return true;
            try
            {
                if (PlayerData == null || opponentData == null) return false;
                if (ServerController.Instance?.RpcClient == null || Common.gameConfig?.Session == null) return false;

                var hasLowerRank = PlayerData.rank > opponentData.rank;
                if (hasLowerRank)
                {
                    var updated = await ServerController.Instance.RpcClient.UpdateTowerClimb(
                        Common.gameConfig.Session,
                        opponentData.id
                    );
                    if (updated)
                    {
                        PlayerData.rank = opponentData.rank;
                    }
                    return updated;
                }
                return true;
            }
            catch (Exception e)
            {
                Logger.Exception(e);
                return false;
            }
        }
        
        public async Task<List<PlayerTowerModeData>> GetClosestTowerPlayers()
        {
            var rsList = new List<PlayerTowerModeData>();
            try
            {
                if (ServerController.Instance?.RpcClient == null || Common.gameConfig?.Session == null)
                    return rsList;

                var surroundingUsersData = await ServerController.Instance.RpcClient.ListTowerClimbAroundUser(Common.gameConfig.Session);
                if (surroundingUsersData?.OwnerData != null && PlayerData != null)
                {
                    var myTowerData = PlayerTowerModeData.FromRPCTowerClimb(surroundingUsersData.OwnerData);
                    if (myTowerData != null) PlayerData.rank = myTowerData.rank;
                }

                if (surroundingUsersData?.Data == null) return rsList;

                var playerIds = new List<string>();
                var towerDataByPlayerIds = new Dictionary<string, PlayerTowerModeData>();
                foreach (var player in surroundingUsersData.Data)
                {
                    if (player == null || string.IsNullOrEmpty(player.UserId)) continue;
                    var playerTowerData = PlayerTowerModeData.FromRPCTowerClimb(player);
                    if (playerTowerData == null) continue;
                    if (towerDataByPlayerIds.ContainsKey(playerTowerData.id)) continue;
                    towerDataByPlayerIds.Add(playerTowerData.id, playerTowerData);
                    playerIds.Add(playerTowerData.id);
                }

                IEnumerable<HaremSeeker.Contracts.IApiUser> resolvedUsers = null;
                if (ServerController.Instance.Client != null && playerIds.Count > 0)
                {
                    var rs = await ServerController.Instance.Client.GetUsersAsync(
                        Common.gameConfig.Session,
                        playerIds);
                    resolvedUsers = rs?.Users;
                }

                var players = new List<PlayerTowerModeData>();
                foreach (var player in surroundingUsersData.Data)
                {
                    if (player == null || string.IsNullOrEmpty(player.UserId)) continue;
                    if (GameConfig.IsMe(player.UserId))
                    {
                        if (PlayerData != null) players.Add(PlayerData);
                        continue;
                    }

                    var towerData = Common.GetValueOrDefault(towerDataByPlayerIds, player.UserId);
                    if (towerData == null) continue;

                    var user = resolvedUsers?.FirstOrDefault(item => item.Id == player.UserId);
                    if (user != null)
                    {
                        var infoData = UserInfoData.FromIApiUser(user);
                        if (infoData != null)
                        {
                            towerData.avatarGame = infoData.avatarGame;
                            towerData.id = infoData.id;
                            towerData.name = infoData.name;
                        }
                    }
                    else if (string.IsNullOrEmpty(towerData.name))
                    {
                        towerData.name = player.UserId;
                    }

                    players.Add(towerData);
                }

                rsList.AddRange(players.OrderBy(p => p.rank));
            }
            catch (Exception e)
            {
                Logger.Exception(e);
            }

            return rsList;
        }

        public override async Task<bool> GetPlayerData()
        {
            try
            {
                if (Common.gameConfig?.Owner == null)
                {
                    PlayerData = null;
                    return false;
                }

                if (string.IsNullOrEmpty(storageCollection)) storageCollection = "tower";
                if (string.IsNullOrEmpty(storageKey)) storageKey = "data";

                StorageData storageData = null;
                if (GQLController.Instance != null)
                {
                    storageData = await GQLController.Instance.LoadStorage(storageCollection, storageKey, Common.gameConfig.Owner.id);
                }

                PlayerData = ParseStoredPlayerData(storageData?.data);
                if (PlayerData == null ||
                    PlayerData.unitIds == null || PlayerData.unitIds.Count == 0 ||
                    PlayerData.unitResourceIds == null || PlayerData.unitResourceIds.Count == 0)
                {
                    GetDefaultData();
                    if (PlayerData != null)
                    {
                        await SavePlayerData(true);
                    }
                }
                else
                {
                    PlayerData.name = Common.gameConfig.Owner.name;
                    PlayerData.avatarGame = Common.gameConfig.Owner.avatarGame;
                    PlayerData.id = Common.gameConfig.Owner.id;
                }
                return PlayerData != null;
            }
            catch (Exception e)
            {
                Logger.Exception(e);
                PlayerData = null;
                return false;
            }
        }

        private static PlayerTowerModeData ParseStoredPlayerData(JObject jsonObj)
        {
            if (jsonObj == null) return null;

            // OfflineStorageRepository mirrors { ownerMetadata: "...", entries: [...] } into tower_state.json
            if (jsonObj["ownerMetadata"] != null)
            {
                var ownerMetaRaw = jsonObj["ownerMetadata"]?.ToString();
                if (!string.IsNullOrWhiteSpace(ownerMetaRaw))
                {
                    try
                    {
                        var metaObj = JObject.Parse(ownerMetaRaw);
                        var parsed = PlayerTowerModeData.FromJson(metaObj);
                        if (parsed != null && parsed.unitIds != null && parsed.unitIds.Count > 0)
                        {
                            return parsed;
                        }
                    }
                    catch
                    {
                        // Ignore malformed ownerMetadata and fall back to default data
                    }
                }
                return null;
            }

            return PlayerTowerModeData.FromJson(jsonObj);
        }
        
        private void GetDefaultData()
        {
            if (Common.gameConfig?.Owner == null) return;
            var sourceUnits = (Common.gameConfig.AccountUnits != null && Common.gameConfig.AccountUnits.Count > 0)
                ? Common.gameConfig.AccountUnits
                : (Common.gameConfig.Units ?? new List<UnitConfig>());
            var randomUnits = Common.GetSampleFromList(sourceUnits, 3) ?? new List<UnitConfig>();
            PlayerData = PlayerTowerModeData.FromUserInfoData(Common.gameConfig.Owner);
            SaveUnits(randomUnits);
        }
        
        private int GetUnitPower(UnitConfig config)
        {
            if (config?.unitInfo == null) return 0;
            var stat = config.unitInfo.liveStat2(config);
            if (stat == null) return 0;
            stat.TryGetValue("atk", out var atk);
            stat.TryGetValue("hp", out var hp);
            stat.TryGetValue("spd", out var spd);
            stat.TryGetValue("eql", out var eql);
            // Unit.CP=(ATK*0.37)+(HP*0.08)+(SPD*0.41)+(EQL*1)
            return Common.round((atk * 0.37f) + (hp * 0.08f) + (spd * 0.41f) + eql);
        }

        public override async Task<bool> Init()
        {
            ControllerName = "TowerController";
            storageCollection = "tower";
            storageKey = "data";
            
            await GetPlayerData();
            return await base.Init();
        }

        public void SaveUnits(List<UnitConfig> units)
        {
            if (PlayerData == null) return;
            var validUnits = (units ?? new List<UnitConfig>())
                .Where(x => x != null && x.unitInfo != null)
                .ToList();
            PlayerData.unitIds = validUnits.Select(x => x.unitInfo.id).ToList();
            PlayerData.unitResourceIds = validUnits.Select(x => x.resource != null ? x.resource.Id : x.unitInfo.id).ToList();
            var power = 0;
            validUnits.ForEach(config =>
            {
                power += GetUnitPower(config);
            });
            PlayerData.power = power;
        }

        public async Task<bool> SavePlayerData(List<UnitConfig> units)
        {
            try
            {
                SaveUnits(units);
                return await SavePlayerData();
            }
            catch (Exception e)
            {
                Logger.Exception(e);
                return false;
            }
        }
        
        public async Task<bool> SavePlayerData(bool isFirstSave = false)
        {
            try
            {
                if (PlayerData == null) return false;
                if (ServerController.Instance?.RpcClient != null && Common.gameConfig?.Session != null)
                {
                    if (isFirstSave)
                    {
                        await ServerController.Instance.RpcClient.RegisterTowerClimb(Common.gameConfig.Session, PlayerData);
                    }
                    else
                    {
                        await ServerController.Instance.RpcClient.StoreDataTowerClimb(Common.gameConfig.Session, PlayerData);
                    }
                }
                await base.SavePlayerData(JsonConvert.SerializeObject(PlayerData));
                return true;
            }
            catch (Exception e)
            {
                Logger.Exception(e);
                return false;
            }
        }

        public static string ResolveCatalogUnitId(PlayerTowerModeData data, int index)
        {
            if (data == null || index < 0) return null;
            var rawUnitId = (data.unitIds != null && index < data.unitIds.Count) ? data.unitIds[index] : null;
            var rawResId = (data.unitResourceIds != null && index < data.unitResourceIds.Count) ? data.unitResourceIds[index] : null;
            var catalog = Common.gameConfig?.Units;
            if (catalog != null && catalog.Count > 0)
            {
                if (!string.IsNullOrEmpty(rawUnitId) && catalog.Any(u => u?.unitInfo?.id == rawUnitId))
                    return rawUnitId;
                if (!string.IsNullOrEmpty(rawResId) && catalog.Any(u => u?.unitInfo?.id == rawResId))
                    return rawResId;
            }
            return !string.IsNullOrEmpty(rawResId) ? rawResId : rawUnitId;
        }

        public static string ResolveUnitInstanceId(PlayerTowerModeData data, int index, string catalogUnitId = null)
        {
            if (data == null || index < 0) return null;
            var rawUnitId = (data.unitIds != null && index < data.unitIds.Count) ? data.unitIds[index] : null;
            var rawResId = (data.unitResourceIds != null && index < data.unitResourceIds.Count) ? data.unitResourceIds[index] : null;
            catalogUnitId ??= ResolveCatalogUnitId(data, index);
            if (!string.IsNullOrEmpty(rawResId) && rawResId != catalogUnitId) return rawResId;
            if (!string.IsNullOrEmpty(rawUnitId) && rawUnitId != catalogUnitId) return rawUnitId;
            return !string.IsNullOrEmpty(rawResId) ? rawResId : $"{data.id}-{catalogUnitId}";
        }

        public static int GetAvatarUnitCount(PlayerTowerModeData data)
        {
            if (data == null) return 0;
            return Math.Max(data.unitIds?.Count ?? 0, data.unitResourceIds?.Count ?? 0);
        }

        public override async Task CleanUp()
        {
            PlayerData = null;
        }
    }
}