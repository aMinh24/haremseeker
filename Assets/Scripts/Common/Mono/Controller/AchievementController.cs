using System;
using System.Threading.Tasks;
using Newtonsoft.Json;

public class AchievementAcquiredData
{
    [JsonProperty("achievement_id")] public string AchievementId;
}

public class AchievementController
{
    public event Action<AchievementAcquiredData> OnNotificationReceived;
    
    public async Task Init()
    {
        try
        {
            GQLController.Instance.SubscribeToNotificationWatcher(NotificationCode.NotificationCodeNewAchievement,
                WaitForAchievementChange);
        }
        catch (Exception e)
        {
            Logger.Warning("Init Achievement failed");
            Logger.Exception(e);
        }
    }

    private async void WaitForAchievementChange(string data)
    {
        Logger.NotificationInfo("@dnntung: Achievement Acquired", data);
        try
        {
            UnityThread.executeInUpdate(() => OnNotificationReceived?.Invoke(JsonConvert.DeserializeObject<AchievementAcquiredData>(data)));
        }
        catch (Exception e)
        {
            Logger.Error("Error handling achievement change");
            Logger.Exception(e);
            return;
        }

       
    }
}