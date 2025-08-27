using System;

namespace ZenonDuplicator.Core.Models
{
    /// <summary>
    /// Directed relationship from one asset to another.
    /// Relation is a free-form label like "Uses", "Contains", etc.
    /// </summary>
    public sealed class AssetReference
    {
        public AssetId SourceId { get; }
        public AssetId TargetId { get; private set; }
        public string Relation { get; }

        public AssetReference(AssetId sourceId, AssetId targetId, string relation)
        {
            SourceId = sourceId;
            TargetId = targetId;
            Relation = relation ?? string.Empty;
        }

        public void Repoint(AssetId newTarget) => TargetId = newTarget;
    }
}

