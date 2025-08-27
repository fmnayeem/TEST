using System;
using System.Collections.Generic;
using System.Linq;
using ZenonDuplicator.Core.Models;
using ZenonDuplicator.Core.Options;

namespace ZenonDuplicator.Core.Services
{
    /// <summary>
    /// Core duplication logic working on the abstract asset model.
    /// The add-in layer should adapt zenon objects to this model.
    /// </summary>
    public sealed class DuplicateService
    {
        private readonly DuplicationOptions _options;
        private readonly Func<AssetId, Asset?> _getAssetById;
        private readonly Func<AssetType, IEnumerable<Asset>> _getAllByType;
        private readonly Action<Asset> _createAsset;

        public DuplicateService(
            DuplicationOptions options,
            Func<AssetId, Asset?> getAssetById,
            Func<AssetType, IEnumerable<Asset>> getAllByType,
            Action<Asset> createAsset)
        {
            _options = options;
            _getAssetById = getAssetById;
            _getAllByType = getAllByType;
            _createAsset = createAsset;
        }

        public IReadOnlyDictionary<AssetId, AssetId> Duplicate(IEnumerable<AssetId> sourceIds)
        {
            if (sourceIds == null) throw new ArgumentNullException(nameof(sourceIds));

            var ids = sourceIds.ToList();
            if (ids.Count == 0) return new Dictionary<AssetId, AssetId>();

            // Build initial working set
            var workset = new HashSet<AssetId>(ids);
            if (_options.IncludeDependencies)
            {
                ExpandDependencies(workset);
            }

            // Name generator per type to avoid cross-type collisions
            var nameGenerators = new Dictionary<AssetType, NameGenerator>();
            foreach (var type in workset.Select(id => id.Type).Distinct())
            {
                bool NameExists(string name) => _getAllByType(type).Any(a => string.Equals(a.Name, name, StringComparison.Ordinal));
                nameGenerators[type] = new NameGenerator(_options, NameExists);
            }

            var mapping = new Dictionary<AssetId, AssetId>();
            var created = new List<Asset>();

            // First pass: create clones with new ids and names
            foreach (var id in workset)
            {
                var source = _getAssetById(id) ?? throw new InvalidOperationException($"Asset not found: {id}");
                var generator = nameGenerators[source.Type];
                var newName = generator.Generate(source.Name);
                var newId = new AssetId(source.Type, newName); // default key: name; adapter can override
                var clone = source.CloneWithNewIdAndName(newId, newName);
                mapping[id] = newId;
                created.Add(clone);
            }

            // Second pass: repoint internal references
            if (_options.RetargetInternalReferences)
            {
                foreach (var asset in created)
                {
                    foreach (var reference in asset.References)
                    {
                        if (mapping.TryGetValue(reference.TargetId, out var newTarget))
                        {
                            reference.Repoint(newTarget);
                        }
                        else if (!_options.KeepExternalReferences)
                        {
                            // Point to original to avoid nulls; adapters may decide to drop instead
                            // In core we leave as-is when KeepExternalReferences=true
                        }
                    }
                }
            }

            // Persist created assets
            foreach (var asset in created)
            {
                _createAsset(asset);
            }

            return mapping;
        }

        private void ExpandDependencies(HashSet<AssetId> workset)
        {
            var queue = new Queue<AssetId>(workset);
            while (queue.Count > 0)
            {
                var currentId = queue.Dequeue();
                var asset = _getAssetById(currentId);
                if (asset == null) continue;
                foreach (var reference in asset.References)
                {
                    if (workset.Add(reference.TargetId))
                    {
                        queue.Enqueue(reference.TargetId);
                    }
                }
            }
        }
    }
}

