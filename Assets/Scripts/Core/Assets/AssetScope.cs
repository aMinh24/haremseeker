using System;

namespace HaremSeeker.Core.Assets
{
    /// <summary>
    /// Lifetime policy governing when an Addressables-backed asset handle is released.
    /// </summary>
    public enum AssetLifetimeScope
    {
        Scene = 0,
        Persistent = 1,
        Manual = 2
    }

    /// <summary>
    /// Composite cache key distinguishing asset type and Addressables address.
    /// </summary>
    public readonly struct AssetCacheKey : IEquatable<AssetCacheKey>
    {
        public Type AssetType { get; }
        public string Address { get; }

        public AssetCacheKey(Type assetType, string address)
        {
            AssetType = assetType;
            Address = address ?? string.Empty;
        }

        public bool Equals(AssetCacheKey other)
        {
            return AssetType == other.AssetType
                   && StringComparer.Ordinal.Equals(Address, other.Address);
        }

        public override bool Equals(object obj)
        {
            return obj is AssetCacheKey other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                var typeHash = AssetType != null ? AssetType.GetHashCode() : 0;
                var addressHash = StringComparer.Ordinal.GetHashCode(Address ?? string.Empty);
                return (typeHash * 397) ^ addressHash;
            }
        }

        public static bool operator ==(AssetCacheKey left, AssetCacheKey right) => left.Equals(right);
        public static bool operator !=(AssetCacheKey left, AssetCacheKey right) => !left.Equals(right);

        public override string ToString()
        {
            var typeName = AssetType != null ? AssetType.Name : "null";
            return $"{typeName}:{Address}";
        }
    }
}
