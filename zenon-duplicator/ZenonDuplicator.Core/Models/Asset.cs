using System;
using System.Collections.Generic;

namespace ZenonDuplicator.Core.Models
{
    /// <summary>
    /// Generic representation of a zenon engineering object for core logic and testing.
    /// Actual add-in should adapt zenon API objects to this model.
    /// </summary>
    public sealed class Asset
    {
        public AssetId Id { get; }
        public string Name { get; private set; }
        public AssetType Type => Id.Type;

        public IDictionary<string, string> Properties { get; }
        public IList<AssetReference> References { get; }

        public Asset(AssetId id, string name, IDictionary<string, string>? properties = null, IList<AssetReference>? references = null)
        {
            Id = id;
            Name = name ?? throw new ArgumentNullException(nameof(name));
            Properties = properties ?? new Dictionary<string, string>(StringComparer.Ordinal);
            References = references ?? new List<AssetReference>();
        }

        public Asset CloneWithNewIdAndName(AssetId newId, string newName)
        {
            var newProps = new Dictionary<string, string>(Properties, StringComparer.Ordinal);
            var newRefs = new List<AssetReference>();
            // Shallow copy of references; targets may be remapped by DuplicateService later
            foreach (var reference in References)
            {
                newRefs.Add(new AssetReference(newId, reference.TargetId, reference.Relation));
            }
            return new Asset(newId, newName, newProps, newRefs);
        }
    }
}

