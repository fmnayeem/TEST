using System;

namespace ZenonDuplicator.Core.Options
{
    /// <summary>
    /// Options to control duplication behavior and name generation.
    /// </summary>
    public sealed class DuplicationOptions
    {
        public bool IncludeDependencies { get; set; } = true;
        public bool RetargetInternalReferences { get; set; } = true;
        public bool KeepExternalReferences { get; set; } = true;

        public string Prefix { get; set; } = string.Empty;
        public string Suffix { get; set; } = "_Copy";

        public int StartingCounter { get; set; } = 1;
        public string CounterFormat { get; set; } = "{0}"; // e.g. "{0:D2}" for 01,02

        public string SeparatorBetweenNameAndCounter { get; set; } = ""; // e.g. " " -> "Name 1"

        public Func<string, string>? CustomTransform { get; set; }
    }
}

