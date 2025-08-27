using System;

namespace ZenonDuplicator.Core.Models
{
    /// <summary>
    /// Stable identifier for an asset: type + key. The key is unique within the type.
    /// </summary>
    public readonly struct AssetId : IEquatable<AssetId>
    {
        public AssetType Type { get; }
        public string Key { get; }

        public AssetId(AssetType type, string key)
        {
            Type = type;
            Key = key ?? throw new ArgumentNullException(nameof(key));
        }

        public override string ToString() => $"{Type}:{Key}";

        public bool Equals(AssetId other) => Type == other.Type && StringComparer.Ordinal.Equals(Key, other.Key);

        public override bool Equals(object? obj) => obj is AssetId other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = 17;
                hash = (hash * 31) + Type.GetHashCode();
                hash = (hash * 31) + StringComparer.Ordinal.GetHashCode(Key);
                return hash;
            }
        }

        public static bool operator ==(AssetId left, AssetId right) => left.Equals(right);
        public static bool operator !=(AssetId left, AssetId right) => !left.Equals(right);
    }
}

