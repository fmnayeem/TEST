using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Scada.AddIn.Contracts;
using ZenonDuplicator.Models;

namespace ZenonDuplicator.Logic
{
    /// <summary>
    /// Handles duplication of ZENON scripts
    /// </summary>
    public class ScriptDuplicator
    {
        #region Private Fields

        private readonly IProject _zenonProject;

        #endregion

        #region Constructor

        public ScriptDuplicator(IProject zenonProject)
        {
            _zenonProject = zenonProject ?? throw new ArgumentNullException(nameof(zenonProject));
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Gets all available scripts that can be duplicated
        /// </summary>
        public List<DuplicationItem> GetAvailableItems()
        {
            var items = new List<DuplicationItem>();

            try
            {
                // Try to get VBA scripts
                var vbaCollection = GetVbaScriptCollection();
                if (vbaCollection != null)
                {
                    foreach (var script in vbaCollection)
                    {
                        items.Add(new DuplicationItem
                        {
                            Name = GetScriptName(script),
                            Description = GetScriptDescription(script),
                            Type = DuplicationItemType.Script,
                            OriginalObject = script
                        });
                    }
                }

                // Try to get other script types if available
                var otherScripts = GetOtherScripts();
                items.AddRange(otherScripts);
            }
            catch (Exception ex)
            {
                throw new Exception($"Error retrieving scripts: {ex.Message}", ex);
            }

            return items;
        }

        /// <summary>
        /// Gets existing script names
        /// </summary>
        public List<string> GetExistingNames()
        {
            var names = new List<string>();

            try
            {
                var vbaCollection = GetVbaScriptCollection();
                if (vbaCollection != null)
                {
                    foreach (var script in vbaCollection)
                    {
                        names.Add(GetScriptName(script));
                    }
                }

                // Add other script types
                var otherScripts = GetOtherScripts();
                names.AddRange(otherScripts.Select(s => s.Name));
            }
            catch (Exception ex)
            {
                throw new Exception($"Error retrieving script names: {ex.Message}", ex);
            }

            return names;
        }

        /// <summary>
        /// Validates script duplication
        /// </summary>
        public ValidationResult Validate(List<DuplicationItem> items)
        {
            try
            {
                foreach (var item in items)
                {
                    if (item.OriginalObject == null)
                    {
                        return new ValidationResult
                        {
                            IsValid = false,
                            ErrorMessage = $"Invalid script object for item: {item.Name}"
                        };
                    }

                    // Validate script name doesn't contain invalid characters
                    if (item.NewName.Contains("'") || item.NewName.Contains("\""))
                    {
                        return new ValidationResult
                        {
                            IsValid = false,
                            ErrorMessage = $"Script name cannot contain quotes: {item.NewName}"
                        };
                    }
                }

                return new ValidationResult { IsValid = true };
            }
            catch (Exception ex)
            {
                return new ValidationResult
                {
                    IsValid = false,
                    ErrorMessage = $"Script validation error: {ex.Message}"
                };
            }
        }

        /// <summary>
        /// Duplicates scripts
        /// </summary>
        public async Task<DuplicationResult> Duplicate(List<DuplicationItem> items, DuplicationSettings settings)
        {
            var result = new DuplicationResult();
            
            try
            {
                var vbaCollection = GetVbaScriptCollection();
                if (vbaCollection == null)
                {
                    result.IsSuccess = false;
                    result.ErrorMessage = "Script collection not available";
                    return result;
                }

                foreach (var item in items)
                {
                    var originalScript = item.OriginalObject;
                    if (originalScript == null)
                    {
                        continue;
                    }

                    await Task.Run(() =>
                    {
                        try
                        {
                            // Create new script
                            var newScript = CreateScript(vbaCollection, originalScript, item.NewName);
                            if (newScript != null)
                            {
                                // Copy properties
                                CopyScriptProperties(originalScript, newScript, settings);
                                result.ProcessedCount++;
                            }
                        }
                        catch (Exception ex)
                        {
                            throw new Exception($"Error duplicating script '{item.Name}': {ex.Message}", ex);
                        }
                    });
                }

                result.IsSuccess = true;
                return result;
            }
            catch (Exception ex)
            {
                result.IsSuccess = false;
                result.ErrorMessage = ex.Message;
                return result;
            }
        }

        #endregion

        #region Private Methods

        private object GetVbaScriptCollection()
        {
            try
            {
                // Try to get VBA collection through reflection
                var projectType = _zenonProject.GetType();
                
                // Look for VBA-related properties
                var vbaProperty = projectType.GetProperty("VbaCollection") ??
                                 projectType.GetProperty("VbaScripts") ??
                                 projectType.GetProperty("Scripts");
                
                if (vbaProperty != null)
                {
                    return vbaProperty.GetValue(_zenonProject);
                }

                // Alternative approach: look for script manager
                var scriptManagerProperty = projectType.GetProperty("ScriptManager");
                if (scriptManagerProperty != null)
                {
                    var scriptManager = scriptManagerProperty.GetValue(_zenonProject);
                    if (scriptManager != null)
                    {
                        var scriptsProperty = scriptManager.GetType().GetProperty("Scripts") ??
                                            scriptManager.GetType().GetProperty("VbaScripts");
                        return scriptsProperty?.GetValue(scriptManager);
                    }
                }

                return null;
            }
            catch
            {
                return null;
            }
        }

        private List<DuplicationItem> GetOtherScripts()
        {
            var items = new List<DuplicationItem>();

            try
            {
                // Look for other script types (C# scripts, etc.)
                var projectType = _zenonProject.GetType();
                
                // Check for C# scripts
                var csharpProperty = projectType.GetProperty("CSharpScripts");
                if (csharpProperty != null)
                {
                    var csharpScripts = csharpProperty.GetValue(_zenonProject);
                    if (csharpScripts != null)
                    {
                        // Process C# scripts collection
                        items.AddRange(ProcessScriptCollection(csharpScripts, "C#"));
                    }
                }

                // Check for other script types
                var scriptProperties = projectType.GetProperties()
                    .Where(p => p.Name.ToLower().Contains("script") && p.Name != "VbaCollection")
                    .ToList();

                foreach (var property in scriptProperties)
                {
                    try
                    {
                        var scriptCollection = property.GetValue(_zenonProject);
                        if (scriptCollection != null)
                        {
                            items.AddRange(ProcessScriptCollection(scriptCollection, property.Name));
                        }
                    }
                    catch
                    {
                        // Continue with next property
                    }
                }
            }
            catch
            {
                // Ignore errors when looking for other script types
            }

            return items;
        }

        private List<DuplicationItem> ProcessScriptCollection(object collection, string scriptType)
        {
            var items = new List<DuplicationItem>();

            try
            {
                // Use reflection to iterate through collection
                var collectionType = collection.GetType();
                
                // Try to get enumerator
                var getEnumeratorMethod = collectionType.GetMethod("GetEnumerator");
                if (getEnumeratorMethod != null)
                {
                    var enumerator = getEnumeratorMethod.Invoke(collection, null);
                    var enumeratorType = enumerator.GetType();
                    var moveNextMethod = enumeratorType.GetMethod("MoveNext");
                    var currentProperty = enumeratorType.GetProperty("Current");

                    if (moveNextMethod != null && currentProperty != null)
                    {
                        while ((bool)moveNextMethod.Invoke(enumerator, null))
                        {
                            var script = currentProperty.GetValue(enumerator);
                            if (script != null)
                            {
                                items.Add(new DuplicationItem
                                {
                                    Name = GetScriptName(script),
                                    Description = $"{scriptType} Script: {GetScriptDescription(script)}",
                                    Type = DuplicationItemType.Script,
                                    OriginalObject = script
                                });
                            }
                        }
                    }
                }
            }
            catch
            {
                // Ignore errors when processing collection
            }

            return items;
        }

        private string GetScriptName(object script)
        {
            try
            {
                var nameProperty = script.GetType().GetProperty("Name");
                return nameProperty?.GetValue(script)?.ToString() ?? "Unknown";
            }
            catch
            {
                return "Unknown";
            }
        }

        private string GetScriptDescription(object script)
        {
            try
            {
                var descProperty = script.GetType().GetProperty("Description") ??
                                  script.GetType().GetProperty("Comment");
                return descProperty?.GetValue(script)?.ToString() ?? "";
            }
            catch
            {
                return "";
            }
        }

        private object CreateScript(object scriptCollection, object originalScript, string newName)
        {
            try
            {
                // Try to create new script using reflection
                var collectionType = scriptCollection.GetType();
                
                // Look for Create method
                var createMethod = collectionType.GetMethod("Create", new[] { typeof(string) });
                if (createMethod != null)
                {
                    return createMethod.Invoke(scriptCollection, new object[] { newName });
                }

                // Look for Add method
                var addMethod = collectionType.GetMethod("Add", new[] { typeof(string) });
                if (addMethod != null)
                {
                    return addMethod.Invoke(scriptCollection, new object[] { newName });
                }

                // Try other common creation methods
                var creationMethods = collectionType.GetMethods()
                    .Where(m => (m.Name == "CreateNew" || m.Name == "AddNew" || m.Name == "Insert") 
                                && m.GetParameters().Length >= 1 
                                && m.GetParameters()[0].ParameterType == typeof(string))
                    .ToList();

                foreach (var method in creationMethods)
                {
                    try
                    {
                        return method.Invoke(scriptCollection, new object[] { newName });
                    }
                    catch
                    {
                        // Continue to next method
                    }
                }

                return null;
            }
            catch (Exception ex)
            {
                throw new Exception($"Error creating script: {ex.Message}", ex);
            }
        }

        private void CopyScriptProperties(object source, object target, DuplicationSettings settings)
        {
            try
            {
                var sourceType = source.GetType();
                var targetType = target.GetType();
                var sourceProperties = sourceType.GetProperties();

                foreach (var sourceProp in sourceProperties)
                {
                    // Skip read-only properties and Name (already set)
                    if (!sourceProp.CanRead || !sourceProp.CanWrite || sourceProp.Name == "Name")
                        continue;

                    // Find matching property in target
                    var targetProp = targetType.GetProperty(sourceProp.Name);
                    if (targetProp != null && targetProp.CanWrite && targetProp.PropertyType == sourceProp.PropertyType)
                    {
                        try
                        {
                            var value = sourceProp.GetValue(source);
                            
                            // Apply settings filters
                            if (sourceProp.Name == "Description" && !settings.CopyDescription)
                                continue;
                            if (sourceProp.Name == "Comment" && !settings.CopyComments)
                                continue;

                            // Copy the value
                            targetProp.SetValue(target, value);
                        }
                        catch
                        {
                            // Skip properties that can't be copied
                        }
                    }
                }

                // Copy script-specific properties
                CopyScriptCode(source, target);
                CopyScriptSettings(source, target, settings);
            }
            catch (Exception ex)
            {
                throw new Exception($"Error copying script properties: {ex.Message}", ex);
            }
        }

        private void CopyScriptCode(object source, object target)
        {
            try
            {
                var sourceType = source.GetType();
                var targetType = target.GetType();

                // Copy code/content
                var codeProperties = new[] { "Code", "Content", "Text", "Script" };
                
                foreach (var propName in codeProperties)
                {
                    var sourceCodeProp = sourceType.GetProperty(propName);
                    var targetCodeProp = targetType.GetProperty(propName);
                    
                    if (sourceCodeProp != null && targetCodeProp != null 
                        && sourceCodeProp.CanRead && targetCodeProp.CanWrite)
                    {
                        var code = sourceCodeProp.GetValue(source);
                        if (code != null)
                        {
                            targetCodeProp.SetValue(target, code);
                            break; // Found and copied code
                        }
                    }
                }
            }
            catch
            {
                // Ignore errors in code copying
            }
        }

        private void CopyScriptSettings(object source, object target, DuplicationSettings settings)
        {
            try
            {
                var sourceType = source.GetType();
                var targetType = target.GetType();

                // Copy execution settings
                var executionProperties = new[] { "ExecutionType", "TriggerType", "Enabled", "AutoStart" };
                
                foreach (var propName in executionProperties)
                {
                    var sourceProp = sourceType.GetProperty(propName);
                    var targetProp = targetType.GetProperty(propName);
                    
                    if (sourceProp != null && targetProp != null 
                        && sourceProp.CanRead && targetProp.CanWrite
                        && sourceProp.PropertyType == targetProp.PropertyType)
                    {
                        try
                        {
                            var value = sourceProp.GetValue(source);
                            targetProp.SetValue(target, value);
                        }
                        catch
                        {
                            // Continue with next property
                        }
                    }
                }

                // Copy parameters/variables if available
                CopyScriptParameters(source, target);
            }
            catch
            {
                // Ignore errors in settings copying
            }
        }

        private void CopyScriptParameters(object source, object target)
        {
            try
            {
                var sourceType = source.GetType();
                var targetType = target.GetType();

                // Look for parameter collections
                var parameterProperties = new[] { "Parameters", "Variables", "Arguments" };
                
                foreach (var propName in parameterProperties)
                {
                    var sourceProp = sourceType.GetProperty(propName);
                    var targetProp = targetType.GetProperty(propName);
                    
                    if (sourceProp != null && targetProp != null && sourceProp.CanRead)
                    {
                        var sourceParams = sourceProp.GetValue(source);
                        if (sourceParams != null)
                        {
                            // This would require deep copying of parameter collections
                            // Implementation depends on specific ZENON API structure
                            if (targetProp.CanWrite)
                            {
                                try
                                {
                                    targetProp.SetValue(target, sourceParams);
                                }
                                catch
                                {
                                    // Parameter copying failed, continue
                                }
                            }
                        }
                    }
                }
            }
            catch
            {
                // Ignore errors in parameter copying
            }
        }

        #endregion
    }
}