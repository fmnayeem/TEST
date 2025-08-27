using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using ZenonDuplicator.Core.Models;
using ZenonDuplicator.Core.Options;
using ZenonDuplicator.Core.Services;

namespace ZenonDuplicator.Tests
{
    public class DuplicateServiceTests
    {
        private sealed class InMemoryRepo
        {
            public Dictionary<AssetId, Asset> Store { get; } = new();

            public Asset? Get(AssetId id) => Store.TryGetValue(id, out var a) ? a : null;
            public IEnumerable<Asset> AllByType(AssetType type) => Store.Values.Where(a => a.Type == type);
            public void Create(Asset asset) => Store[asset.Id] = asset;
        }

        [Fact]
        public void Duplicates_Single_Asset_With_New_Name()
        {
            var repo = new InMemoryRepo();
            var var1 = new Asset(new AssetId(AssetType.Variable, "Var1"), "Var1");
            repo.Create(var1);

            var options = new DuplicationOptions { Prefix = "", Suffix = "_Copy", StartingCounter = 0 };
            var svc = new DuplicateService(options, repo.Get, repo.AllByType, repo.Create);

            var map = svc.Duplicate(new[] { var1.Id });

            Assert.Single(map);
            var newId = map[var1.Id];
            Assert.Equal("Var1_Copy", newId.Key);
            Assert.True(repo.Store.ContainsKey(newId));
        }

        [Fact]
        public void Ensures_Unique_Names_With_Counter()
        {
            var repo = new InMemoryRepo();
            var existing1 = new Asset(new AssetId(AssetType.Screen, "Screen_Copy"), "Screen_Copy");
            var existing2 = new Asset(new AssetId(AssetType.Screen, "Screen_Copy1"), "Screen_Copy1");
            repo.Create(existing1);
            repo.Create(existing2);
            var src = new Asset(new AssetId(AssetType.Screen, "Screen"), "Screen");
            repo.Create(src);

            var options = new DuplicationOptions { Suffix = "_Copy", StartingCounter = 0 };
            var svc = new DuplicateService(options, repo.Get, repo.AllByType, repo.Create);

            var map = svc.Duplicate(new[] { src.Id });

            var newId = map[src.Id];
            Assert.Equal("Screen_Copy2", newId.Key);
        }

        [Fact]
        public void Retargets_Internal_References()
        {
            var repo = new InMemoryRepo();
            var func = new Asset(new AssetId(AssetType.Function, "FuncA"), "FuncA");
            var varA = new Asset(new AssetId(AssetType.Variable, "VarA"), "VarA");
            func.References.Add(new AssetReference(func.Id, varA.Id, "Uses"));

            repo.Create(func);
            repo.Create(varA);

            var options = new DuplicationOptions { IncludeDependencies = true, Suffix = "_X", StartingCounter = 0 };
            var svc = new DuplicateService(options, repo.Get, repo.AllByType, repo.Create);

            var map = svc.Duplicate(new[] { func.Id });

            var newFuncId = map[func.Id];
            var newFunc = repo.Get(newFuncId)!;
            Assert.Single(newFunc.References);
            Assert.Equal("VarA_X", newFunc.References[0].TargetId.Key);
        }

        [Fact]
        public void Expands_Dependency_Closure_When_Enabled()
        {
            var repo = new InMemoryRepo();
            var script = new Asset(new AssetId(AssetType.Script, "Script1"), "Script1");
            var sym = new Asset(new AssetId(AssetType.Symbol, "Symbol1"), "Symbol1");
            var screen = new Asset(new AssetId(AssetType.Screen, "Screen1"), "Screen1");
            screen.References.Add(new AssetReference(screen.Id, script.Id, "Runs"));
            script.References.Add(new AssetReference(script.Id, sym.Id, "Uses"));
            repo.Create(screen);
            repo.Create(script);
            repo.Create(sym);

            var options = new DuplicationOptions { IncludeDependencies = true, Suffix = "_Copy", StartingCounter = 0 };
            var svc = new DuplicateService(options, repo.Get, repo.AllByType, repo.Create);

            var map = svc.Duplicate(new[] { screen.Id });

            Assert.Equal(3, map.Count); // screen, script, symbol
            Assert.True(map.ContainsKey(script.Id));
            Assert.True(map.ContainsKey(sym.Id));
        }
    }
}

