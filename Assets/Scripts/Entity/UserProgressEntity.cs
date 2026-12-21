using System.Collections.Generic;

public class UserProgress
{
    public Dictionary<string, IEnumerable<UserProgressCondition>> userProgress;
}

public class UserProgressCondition
{
    public int order;
    public Dictionary<string, string> condition;
    public UserProgressGameMode gameMode;
}

public class UserProgressGameMode
{
    public string name;
    public UserProgressGameModeNotification notification;
}

public class UserProgressGameModeNotification
{
    public string header;
    public string content;
}