using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Scada.AddIn.Contracts;
using ZenonDuplicator.Models;

namespace ZenonDuplicator.Logic
{
    /// <summary>
    /// Main manager for duplication operations
    /// </summary>
    public class DuplicationManager
    {
        #region Private Fields

        private readonly IProject _zenonProject;
        private readonly VariableDuplicator _variableDuplicator;
        private readonly FunctionDuplicator _functionDuplicator;
        private readonly ScriptDuplicator _scriptDuplicator;
        private readonly ScreenDuplicator _screenDuplicator;
        private readonly SymbolDuplicator _symbolDuplicator;

        #endregion

        #region Constructor

        public DuplicationManager(IProject zenonProject)
        {
            _zenonProject = zenonProject ?? throw new ArgumentNullException(nameof(zenonProject));
            
            _variableDuplicator = new VariableDuplicator(_zenonProject);
            _functionDuplicator = new FunctionDuplicator(_zenonProject);
            _scriptDuplicator = new ScriptDuplicator(_zenonProject);
            _screenDuplicator = new ScreenDuplicator(_zenonProject);
            _symbolDuplicator = new SymbolDuplicator(_zenonProject);
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Gets all available objects that can be duplicated
        /// </summary>
        public List<DuplicationItem> GetAvailableObjects()
        {
            var items = new List<DuplicationItem>();

            try
            {
                // Get variables
                items.AddRange(_variableDuplicator.GetAvailableItems());
                
                // Get functions
                items.AddRange(_functionDuplicator.GetAvailableItems());
                
                // Get scripts
                items.AddRange(_scriptDuplicator.GetAvailableItems());
                
                // Get screens
                items.AddRange(_screenDuplicator.GetAvailableItems());
                
                // Get symbols
                items.AddRange(_symbolDuplicator.GetAvailableItems());
            }
            catch (Exception ex)
            {
                throw new Exception($"Error retrieving available objects: {ex.Message}", ex);
            }

            return items.OrderBy(x => x.Type).ThenBy(x => x.Name).ToList();
        }

        /// <summary>
        /// Validates the duplication operation
        /// </summary>
        public ValidationResult ValidateDuplication(List<DuplicationItem> items)
        {
            try
            {
                if (items == null || !items.Any())
                {
                    return new ValidationResult { IsValid = false, ErrorMessage = "No items selected for duplication." };
                }

                // Check for duplicate names
                var duplicateNames = items.GroupBy(x => x.NewName)
                                         .Where(g => g.Count() > 1)
                                         .Select(g => g.Key)
                                         .ToList();

                if (duplicateNames.Any())
                {
                    return new ValidationResult 
                    { 
                        IsValid = false, 
                        ErrorMessage = $"Duplicate new names found: {string.Join(", ", duplicateNames)}" 
                    };
                }

                // Check for empty or invalid names
                var invalidItems = items.Where(x => string.IsNullOrWhiteSpace(x.NewName) || 
                                                   x.NewName == x.Name ||
                                                   !IsValidName(x.NewName))
                                       .ToList();

                if (invalidItems.Any())
                {
                    return new ValidationResult 
                    { 
                        IsValid = false, 
                        ErrorMessage = $"Invalid names found for items: {string.Join(", ", invalidItems.Select(x => x.Name))}" 
                    };
                }

                // Check if names already exist
                var existingNames = GetExistingNames();
                var conflictingNames = items.Where(x => existingNames.Contains(x.NewName, StringComparer.OrdinalIgnoreCase))
                                           .Select(x => x.NewName)
                                           .ToList();

                if (conflictingNames.Any())
                {
                    return new ValidationResult 
                    { 
                        IsValid = false, 
                        ErrorMessage = $"Names already exist in project: {string.Join(", ", conflictingNames)}" 
                    };
                }

                // Validate each duplicator
                foreach (var group in items.GroupBy(x => x.Type))
                {
                    var validationResult = ValidateByType(group.Key, group.ToList());
                    if (!validationResult.IsValid)
                    {
                        return validationResult;
                    }
                }

                return new ValidationResult { IsValid = true };
            }
            catch (Exception ex)
            {
                return new ValidationResult 
                { 
                    IsValid = false, 
                    ErrorMessage = $"Validation error: {ex.Message}" 
                };
            }
        }

        /// <summary>
        /// Executes the duplication operation
        /// </summary>
        public async Task<DuplicationResult> ExecuteDuplication(List<DuplicationItem> items, DuplicationSettings settings)
        {
            var result = new DuplicationResult();
            
            try
            {
                // Validate first
                var validationResult = ValidateDuplication(items);
                if (!validationResult.IsValid)
                {
                    result.IsSuccess = false;
                    result.ErrorMessage = validationResult.ErrorMessage;
                    return result;
                }

                // Create backup if requested
                if (settings.CreateBackup)
                {
                    await CreateBackup(settings.BackupPath);
                }

                // Group items by type and duplicate
                foreach (var group in items.GroupBy(x => x.Type))
                {
                    var typeResult = await DuplicateByType(group.Key, group.ToList(), settings);
                    if (!typeResult.IsSuccess)
                    {
                        result.IsSuccess = false;
                        result.ErrorMessage = typeResult.ErrorMessage;
                        result.ProcessedCount += typeResult.ProcessedCount;
                        return result;
                    }
                    result.ProcessedCount += typeResult.ProcessedCount;
                }

                result.IsSuccess = true;
                return result;
            }
            catch (Exception ex)
            {
                result.IsSuccess = false;
                result.ErrorMessage = $"Duplication error: {ex.Message}";
                return result;
            }
        }

        #endregion

        #region Private Methods

        private ValidationResult ValidateByType(DuplicationItemType type, List<DuplicationItem> items)
        {
            switch (type)
            {
                case DuplicationItemType.Variable:
                    return _variableDuplicator.Validate(items);
                case DuplicationItemType.Function:
                    return _functionDuplicator.Validate(items);
                case DuplicationItemType.Script:
                    return _scriptDuplicator.Validate(items);
                case DuplicationItemType.Screen:
                    return _screenDuplicator.Validate(items);
                case DuplicationItemType.Symbol:
                    return _symbolDuplicator.Validate(items);
                default:
                    return new ValidationResult { IsValid = false, ErrorMessage = $"Unsupported type: {type}" };
            }
        }

        private async Task<DuplicationResult> DuplicateByType(DuplicationItemType type, List<DuplicationItem> items, DuplicationSettings settings)
        {
            switch (type)
            {
                case DuplicationItemType.Variable:
                    return await _variableDuplicator.Duplicate(items, settings);
                case DuplicationItemType.Function:
                    return await _functionDuplicator.Duplicate(items, settings);
                case DuplicationItemType.Script:
                    return await _scriptDuplicator.Duplicate(items, settings);
                case DuplicationItemType.Screen:
                    return await _screenDuplicator.Duplicate(items, settings);
                case DuplicationItemType.Symbol:
                    return await _symbolDuplicator.Duplicate(items, settings);
                default:
                    return new DuplicationResult { IsSuccess = false, ErrorMessage = $"Unsupported type: {type}" };
            }
        }

        private HashSet<string> GetExistingNames()
        {
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            
            try
            {
                // Add variable names
                names.UnionWith(_variableDuplicator.GetExistingNames());
                
                // Add function names
                names.UnionWith(_functionDuplicator.GetExistingNames());
                
                // Add script names
                names.UnionWith(_scriptDuplicator.GetExistingNames());
                
                // Add screen names
                names.UnionWith(_screenDuplicator.GetExistingNames());
                
                // Add symbol names
                names.UnionWith(_symbolDuplicator.GetExistingNames());
            }
            catch (Exception ex)
            {
                throw new Exception($"Error retrieving existing names: {ex.Message}", ex);
            }

            return names;
        }

        private bool IsValidName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return false;

            // Check for invalid characters (ZENON naming restrictions)
            var invalidChars = new char[] { '\\', '/', ':', '*', '?', '"', '<', '>', '|', ' ' };
            if (name.IndexOfAny(invalidChars) >= 0)
                return false;

            // Check length (ZENON typically has a 128 character limit)
            if (name.Length > 128)
                return false;

            return true;
        }

        private async Task CreateBackup(string backupPath)
        {
            try
            {
                if (!Directory.Exists(backupPath))
                {
                    Directory.CreateDirectory(backupPath);
                }

                var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                var projectName = _zenonProject.Name ?? "Unknown";
                var backupFileName = $"{projectName}_Backup_{timestamp}.zenml";
                var backupFilePath = Path.Combine(backupPath, backupFileName);

                // Export project to XML (this is a simplified approach)
                await Task.Run(() =>
                {
                    // Note: In a real implementation, you would use ZENON's export functionality
                    // This is a placeholder for the backup creation logic
                    File.WriteAllText(backupFilePath, $"Project backup created at {DateTime.Now}");
                });
            }
            catch (Exception ex)
            {
                throw new Exception($"Error creating backup: {ex.Message}", ex);
            }
        }

        #endregion
    }

    /// <summary>
    /// Result of validation operation
    /// </summary>
    public class ValidationResult
    {
        public bool IsValid { get; set; }
        public string ErrorMessage { get; set; }
    }

    /// <summary>
    /// Result of duplication operation
    /// </summary>
    public class DuplicationResult
    {
        public bool IsSuccess { get; set; }
        public string ErrorMessage { get; set; }
        public int ProcessedCount { get; set; }
    }
}