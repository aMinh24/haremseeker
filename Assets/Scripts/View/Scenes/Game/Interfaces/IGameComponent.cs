namespace Game
{
    public interface IGameComponent
    {
        public bool IsOk { get;  }
        public GameHelper Helper { get;  }

    }
}