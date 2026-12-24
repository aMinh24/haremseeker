using System.Collections.Generic;

namespace HaremSeeker.Core.Messaging
{
    public readonly struct DomainChangedMessage : IMessage
    {
        public string Domain { get; }
        public string Reason { get; }

        public DomainChangedMessage(string domain, string reason)
        {
            Domain = domain;
            Reason = reason;
        }
    }

    public readonly struct ResourcesRefreshedMessage : IMessage
    {
        public IReadOnlyList<ResourceCategories> Categories { get; }

        public ResourcesRefreshedMessage(IReadOnlyList<ResourceCategories> categories)
        {
            Categories = categories;
        }
    }

    public readonly struct QuestNotifyMessage : IMessage
    {
        public bool NeedQuest { get; }
        public bool NeedBattlePass { get; }

        public QuestNotifyMessage(bool needQuest, bool needBattlePass)
        {
            NeedQuest = needQuest;
            NeedBattlePass = needBattlePass;
        }
    }

    public readonly struct SceneTransitionMessage : IMessage
    {
        public string FromScene { get; }
        public string ToScene { get; }
        public float DurationMs { get; }

        public SceneTransitionMessage(string fromScene, string toScene, float durationMs)
        {
            FromScene = fromScene;
            ToScene = toScene;
            DurationMs = durationMs;
        }
    }

    public readonly struct TutorialSignalMessage : IMessage
    {
        public dnntung.Tutorial.TutorialSignalData SignalData { get; }

        public TutorialSignalMessage(dnntung.Tutorial.TutorialSignalData signalData)
        {
            SignalData = signalData;
        }
    }

    public readonly struct HeroLevelChangedMessage : IMessage
    {
        public int NewLevel { get; }

        public HeroLevelChangedMessage(int newLevel)
        {
            NewLevel = newLevel;
        }
    }
}
