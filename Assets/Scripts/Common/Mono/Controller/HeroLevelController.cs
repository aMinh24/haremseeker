using System;
using System.Threading.Tasks;

public class HeroLevelController
{
    public event Action OnLevelChangeNotificationReceived;
    
    public async Task Init()
    {
        try
        {
            GQLController.Instance.SubscribeToNotificationWatcher(NotificationCode.NotificationCodeLevelUp,
                WaitForLevelChange);
        }
        catch (Exception e)
        {
            Logger.Warning("Init Hero XP failed");
            Logger.Exception(e);
        }
    }

    private async void WaitForLevelChange(string data)
    {
        Logger.NotificationInfo("Hero Level Change", data);

        await GQLController.Instance.ReloadOwner();

        UnityThread.executeInUpdate(() => OnLevelChangeNotificationReceived?.Invoke());
    }
}