using System;
using ZenonDuplicator.Core.Options;

namespace ZenonDuplicator.Core.Services
{
    /// <summary>
    /// Generates unique names based on duplication options and a collision check.
    /// </summary>
    public sealed class NameGenerator
    {
        private readonly DuplicationOptions _options;
        private readonly Func<string, bool> _nameExists;

        public NameGenerator(DuplicationOptions options, Func<string, bool> nameExists)
        {
            _options = options;
            _nameExists = nameExists;
        }

        public string Generate(string baseName)
        {
            if (string.IsNullOrWhiteSpace(baseName))
                throw new ArgumentException("Base name must not be empty", nameof(baseName));

            string Transform(string name)
            {
                var transformed = name;
                if (_options.CustomTransform != null)
                {
                    transformed = _options.CustomTransform(transformed);
                }
                return transformed;
            }

            var start = Math.Max(0, _options.StartingCounter);
            int counter = start;

            while (true)
            {
                var counterPart = counter > 0
                    ? _options.SeparatorBetweenNameAndCounter + string.Format(_options.CounterFormat, counter)
                    : string.Empty;

                var candidate = _options.Prefix + baseName + _options.Suffix + counterPart;
                candidate = Transform(candidate);

                if (!_nameExists(candidate))
                {
                    return candidate;
                }

                // advance
                counter = counter == 0 ? Math.Max(1, start) : counter + 1;
            }
        }
    }
}

