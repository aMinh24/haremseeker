using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HaremSeeker.Offline;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using HaremSeeker.Contracts;

public class StorageData
{
    public string version = null;
    public JObject data = null;
}

public partial class GQLController : MonoBehaviour
{
    private readonly Dictionary<string, string> _storageVersions = new Dictionary<string, string>();
    public static GQLController Instance { get; private set; }

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else if (Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        DontDestroyOnLoad(gameObject);
        IsUserDataLoaded = false;
    }

    public async Task<List<JObject>> LoadConfigs(string key, List<string> fromUserIds = null)
    {
        if (string.IsNullOrEmpty(key) || !key.Contains("/"))
        {
            return new List<JObject>();
        }

        var keyInArr = key.Split('/');
        var userIds = fromUserIds != null && fromUserIds.Count > 0
            ? fromUserIds
            : new List<string> { OfflineAuthProvider.DefaultUserId };

        var storageObjects = new List<IApiReadStorageObjectId>();
        foreach (var id in userIds)
        {
            storageObjects.Add(new StorageObjectId
            {
                Collection = keyInArr[0],
                Key = keyInArr[1],
                UserId = id
            });
        }

        var rs = await ServerController.Instance.Client.ReadStorageObjectsAsync(Common.gameConfig.Session, storageObjects.ToArray());
        var configs = new List<JObject>();
        foreach (var item in rs.Objects)
        {
            Logger.Info("LoadConfigs", $"{key} | {item}");
            configs.Add(JObject.Parse(item.Value));
        }
        return configs;
    }

    public async Task<StorageData> LoadStorage(string collection, string key, string userId)
    {
        var readObjectId = new StorageObjectId
        {
            Collection = collection,
            Key = key,
            UserId = string.IsNullOrEmpty(userId) ? OfflineAuthProvider.DefaultUserId : userId
        };

        var result = await ServerController.Instance.Client.ReadStorageObjectsAsync(Common.gameConfig.Session, new[] { readObjectId });
        if (!result.Objects.Any()) return null;

        var storageVersionKey = $"{collection}/{key}";
        var resultItem = result.Objects.First();
        _storageVersions.ForceAdd(storageVersionKey, resultItem.Version, true);
        return new StorageData
        {
            data = JObject.Parse(resultItem.Value),
            version = resultItem.Version
        };
    }

    public async Task<List<StorageData>> LoadStorages(string collection, List<string> keys, string userId)
    {
        if (keys == null || keys.Count == 0)
        {
            return new List<StorageData>();
        }

        var objects = new List<IApiReadStorageObjectId>();
        foreach (var item in keys)
        {
            objects.Add(new StorageObjectId
            {
                Collection = collection,
                Key = item,
                UserId = string.IsNullOrEmpty(userId) ? OfflineAuthProvider.DefaultUserId : userId
            });
        }

        var result = await ServerController.Instance.Client.ReadStorageObjectsAsync(Common.gameConfig.Session, objects.ToArray());
        var resultItems = new List<StorageData>();
        foreach (var item in result.Objects)
        {
            var storageVersionKey = $"{item.Collection}/{item.Key}";
            _storageVersions.ForceAdd(storageVersionKey, item.Version, true);
            resultItems.Add(new StorageData
            {
                data = JObject.Parse(item.Value),
                version = item.Version
            });
        }
        return resultItems;
    }

    public async Task<bool> SaveStorage(string collection, string key, string json, bool isPublic)
    {
        var storageVersionKey = $"{collection}/{key}";
        var latestData = await LoadStorage(collection, key, Common.gameConfig.Owner?.id ?? OfflineAuthProvider.DefaultUserId);
        var writeStorageObject = new WriteStorageObject
        {
            Collection = collection,
            Key = key,
            Value = string.IsNullOrWhiteSpace(json) ? "{}" : json,
            PermissionRead = isPublic ? 2 : 1,
            PermissionWrite = 1
        };
        if (latestData?.version != null) writeStorageObject.Version = latestData.version;

        var result = await ServerController.Instance.Client.WriteStorageObjectsAsync(
            Common.gameConfig.Session, new IApiWriteStorageObject[] { writeStorageObject });

        if (result?.Acks != null)
        {
            foreach (var ack in result.Acks)
            {
                _storageVersions.ForceAdd($"{ack.Collection}/{ack.Key}", ack.Version, true);
            }
        }

        Logger.ValidInfo("SaveStorage", $"{storageVersionKey} | offline saved");
        return true;
    }
}
