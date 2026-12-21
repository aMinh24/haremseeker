using System;
using System.Threading.Tasks;

public class GameModeController
{
    protected string ControllerName = null;
    protected string LeaderboardName = null;
    protected string storageCollection = null;
    protected string storageKey = null;
    
    public async Task<bool> SubmitToLeaderboard(int score, int subScore, string metadata)
    {
        try
        {
            await ServerController.Instance.Client.WriteLeaderboardRecordAsync(
                Common.gameConfig.Session,
                LeaderboardName,
                score,
                subScore,
                metadata
            );
            Logger.NotificationInfo($"Leaderboard record written on {LeaderboardName} with score {score} and subScore {subScore}");
            return true;
        }
        catch (Exception e)
        {
            Logger.Exception(e);
            return false;
        }
    }

    public virtual async Task<bool> SummarizeMatch(bool isVictory, bool isValidMatch, bool force)
    {   
        return true;
    }

    public async Task<bool> SavePlayerData(string metadata)
    {
        try
        {
            await GQLController.Instance.SaveStorage(storageCollection, storageKey, metadata, true);
            return true;

        }
        catch (Exception e)
        {
            Logger.Exception(e);
            return false;
        }
    }

    public virtual async Task<bool> GetPlayerData()
    {
        return true;
    }

    public virtual async Task<bool> Init()
    {
        Logger.ValidInfo($"{ControllerName} loaded!");
        return true;
    }

    public virtual async Task CleanUp()
    {
        Logger.Info($"{ControllerName} | Cleaning up");
        return;
    }
}