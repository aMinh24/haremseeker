using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Nakama;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

public class StorageData
{
    public string version = null;
    public JObject data = null;
}

public partial class GQLController : MonoBehaviour
{
    private Dictionary<string, string> _storageVersions = new Dictionary<string, string>();
    public static GQLController Instance
    {
        get;
        private set;
    }

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else if (Instance != this)
        {
            Destroy(gameObject);
        }

        DontDestroyOnLoad(gameObject);
        IsUserDataLoaded = false;
    }

    public async Task<List<JObject>> LoadConfigs(string key, List<string> fromUserIds = null)
    {

        List<IApiReadStorageObjectId> storageObjects = new List<IApiReadStorageObjectId>();
        var keyInArr = key.Split("/");
        fromUserIds.ForEach(id =>
        {
            storageObjects.Add(new StorageObjectId
            {
                Collection = keyInArr[0],
                Key = keyInArr[1],
                UserId = id
            });
        });
        try
        {
            var rs = await ServerController.Instance.Client.ReadStorageObjectsAsync(Common.gameConfig.Session, storageObjects.ToArray());
            var configs = new List<JObject>();
            foreach (var item in rs.Objects)
            {
                Logger.Info("LoadConfigs", $"{key} | {item.ToString()} ");
                configs.Add(JObject.Parse(item.Value));
            }
            return configs;
        }
        catch (Exception e)
        {
            throw e;
        }
    }


    public async Task<StorageData> LoadStorage(string collection, string key, string userId)
    {
        try
        {
            var readObjectId = new StorageObjectId
            {
                Collection = collection,
                Key = key,
                UserId = userId
            };

            var result = await ServerController.Instance.Client.ReadStorageObjectsAsync(Common.gameConfig.Session, new[] { readObjectId });
            if (!result.Objects.Any()) return null;
            
            var storageVersionKey = $"{collection}/{key}";
            var resultItem = result.Objects.First();
            Logger.Info("LoadStorages", $"{collection}/{key} | {resultItem.ToString()}");
            _storageVersions.ForceAdd(storageVersionKey, resultItem.Version, true);
            return new StorageData()
            {
                data = JObject.Parse(resultItem.Value),
                version = resultItem.Version
            };

        }
        catch (Exception e)
        {
            throw e;
        }
    }

    public async Task<List<StorageData>> LoadStorages(string collection, List<string> keys, string userId)
    {
        try
        {
            List<StorageObjectId> objects = new List<StorageObjectId>();
            keys.ForEach(item =>
            {
                objects.Add(new StorageObjectId
                {
                    Collection = collection,
                    Key = item,
                    UserId = userId
                });
            });

            var result = await ServerController.Instance.Client.ReadStorageObjectsAsync(Common.gameConfig.Session, objects.ToArray());
            Logger.Info("LoadStorages", $"{collection}/{string.Join(",", keys.ToArray())} | {result.ToString()} ");

            var resultItems = new List<StorageData>();
            foreach (var item in result.Objects)
            {
                var storageVersionKey = $"{item.Collection}/{item.Key}";
                // Replace prev version
                _storageVersions.ForceAdd(storageVersionKey, item.Version, true);
                resultItems.Add(new StorageData()
                {
                    data = JObject.Parse(item.Value),
                    version =  item.Version
                });
            }
            return resultItems;
        }
        catch (Exception e)
        {
            throw e;
        }

    }

    public async Task<bool> SaveStorage(string collection, string key, string json, bool isPublic)
    {
        var storageVersionKey = $"{collection}/{key}";
        // Use latest storage version to prevent conflict
        // Get latest storage version
        var latestData = await LoadStorage(collection, key, Common.gameConfig.Owner.id);
        var writeStorageObject = new WriteStorageObject
        {
            Collection = collection,
            Key = key,
            Value = json,
            PermissionRead = isPublic ? 2 : 1,
            PermissionWrite = 1, // The server and owner can write
        };
        // if (_storageVersions.TryGetValue(storageVersionKey, out var version))
        // {
        //     Logger.ValidInfo($"SaveStorage [{collection}/{key}]", version);
        //     writeStorageObject.Version = version;
        // }
        if (latestData?.version != null) writeStorageObject.Version = latestData.version;
            
        var result = await ServerController.Instance.Client.WriteStorageObjectsAsync(
            Common.gameConfig.Session, new IApiWriteStorageObject[] { writeStorageObject });
            
        // Replace prev version
        // foreach (var item in result.Acks)
        // {
        //     _storageVersions.ForceAdd(storageVersionKey, item.Version, true);
        // }
        Logger.ValidInfo("SaveStorage", $"{storageVersionKey} | {JsonConvert.SerializeObject(writeStorageObject)}");
        return true;
    }

}
