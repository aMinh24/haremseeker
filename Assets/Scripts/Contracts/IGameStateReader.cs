using HaremSeeker.Core.State;

namespace HaremSeeker.Contracts
{
    public interface IGameStateReader
    {
        GameStateSnapshot ReadSnapshot();
    }
}
