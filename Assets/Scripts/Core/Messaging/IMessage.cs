using System;

namespace HaremSeeker.Core.Messaging
{
    public interface IMessage { }

    public interface ISubscription : IDisposable
    {
        bool IsActive { get; }
    }
}
