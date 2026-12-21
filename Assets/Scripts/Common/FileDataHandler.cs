using System;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;

public class FileDataHandler
{
    public string dataDirPath;
    public string dataFileName;

    public FileDataHandler(string dataDirPath, string dataFileName)
    {
        this.dataDirPath = dataDirPath;
        this.dataFileName = dataFileName;
        string fullPath = Path.Combine(dataDirPath, dataFileName);
        Logger.Info("FileDataHandler", $"File will be included in {fullPath}");
    }
    public GameSettings Load()
    {
        string fullPath = Path.Combine(dataDirPath, dataFileName);
        GameSettings loadedData = null;
        if (File.Exists(fullPath))
        {
            try
            {
                string dataToLoad = "";
                using (FileStream stream = new FileStream(fullPath, FileMode.Open))
                {
                    using (StreamReader reader = new StreamReader(stream))
                    {
                        dataToLoad = reader.ReadToEnd();
                    }
                }
                // Logger.Info("Load", $"Loading game settings {dataToLoad}");
                loadedData = JsonConvert.DeserializeObject<GameSettings>(dataToLoad);
                Logger.Info("Load", $"Loaded game settings {JsonUtility.ToJson(loadedData)}");
            }
            catch (Exception e)
            {
                Logger.Exception(e);
            }
        }
        return loadedData;
    }
    public void Save(GameSettings data)
    {
        Logger.Info("Save", $"Saving game settings {JsonUtility.ToJson(data)}");

        string fullPath = Path.Combine(dataDirPath, dataFileName);
        try
        {
            // Create the directory if file not exist
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));

            // Serialize game settings to json
            string dataInString = JsonConvert.SerializeObject(data);
            using (FileStream stream = new FileStream(fullPath, FileMode.Create))
            {
                using (StreamWriter writer = new StreamWriter(stream))
                {
                    writer.Write(dataInString);
                }
            }
        }
        catch (Exception e)
        {
            Logger.Error("Save", "Cannot save file data");
            Logger.Exception(e);
        }
    }
}