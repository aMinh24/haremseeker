using System;
using System.Linq;
using JetBrains.Annotations;

namespace Game
{
    public enum BattleCellState
    {
        Normal,
        Target,
        Active,
        Red,
        Disable
    }

    public enum CellRelayActionType
    {
        Init,
        Trigger,
        Action
    }

    public enum SpiritType
    {
        Golem = 1, //Thổ
        Hydra = 2, //Thuỷ
        Phoenix = 3, //Hoả
        Sylph = 4 //Phong
    }


    [Serializable]
    public class RSPoint : IEquatable<RSPoint>
    {
        public int X;
        public int Y;
        public bool IsOnEnemySide => X > 0;

        public RSPoint(int x, int y)
        {
            this.X = x;
            this.Y = y;
        }

        public static RSPoint Empty => new RSPoint(0, 0);


        public static bool operator ==(RSPoint a, RSPoint b) =>
            ReferenceEquals(a, b) || (a is not null && a.Equals(b));

        public static bool operator !=(RSPoint a, RSPoint b) => !(a == b);

        public override string ToString()
        {
            return "{\"X\":" + X + ",\"Y\":" + Y + "}";
        }

        [CanBeNull]
        public static RSPoint FromString(string text)
        {
            var points = text.Split(",");
            if (points.Length < 2) return null;
            if (int.TryParse(points.ElementAtOrDefault(0), out var x) &&
                int.TryParse(points.ElementAtOrDefault(1), out var y))
            {
                return new RSPoint(x, y);
            }

            return null;
        }

        public bool Equals(RSPoint obj)
        {
            if (ReferenceEquals(this, obj)) return true;
            if (obj is null) return false;

            return this.X == ((RSPoint)obj).X && this.Y == ((RSPoint)obj).Y;
        }

        public override bool Equals(object obj) => obj is RSPoint other && Equals(other);

        public override int GetHashCode()
        {
            return base.GetHashCode();
        }
    }
}