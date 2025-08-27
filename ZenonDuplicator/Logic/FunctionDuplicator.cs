using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Scada.AddIn.Contracts;
using ZenonDuplicator.Models;

namespace ZenonDuplicator.Logic
{
    /// <summary>
    /// Handles duplication of ZENON functions
    /// </summary>
    public class FunctionDuplicator
    {
        #region Private Fields

        private readonly IProject _zenonProject;

        #endregion

        #region Constructor

        public FunctionDuplicator(IProject zenonProject)
        {
            _zenonProject = zenonProject ?? throw new ArgumentNullException(nameof(zenonProject));
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Gets all available functions that can be duplicated
        /// </summary>
        public List<DuplicationItem> GetAvailableItems()
        {
            var items = new List<DuplicationItem>();

            try
            {
                var functionCollection = _zenonProject.FunctionCollection;
                if (functionCollection != null)
                {
                    foreach (var function in functionCollection)
                    {
                        items.Add(new DuplicationItem
                        {
                            Name = GetFunctionName(function),
                            Description = GetFunctionDescription(function),
                            Type = DuplicationItemType.Function,
                            OriginalObject = function
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Error retrieving functions: {ex.Message}", ex);
            }

            return items;
        }

        /// <summary>
        /// Gets existing function names
        /// </summary>
        public List<string> GetExistingNames()
        {
            var names = new List<string>();

            try
            {
                var functionCollection = _zenonProject.FunctionCollection;
                if (functionCollection != null)
                {
                    foreach (var function in functionCollection)
                    {
                        names.Add(GetFunctionName(function));
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Error retrieving function names: {ex.Message}", ex);
            }

            return names;
        }

        /// <summary>
        /// Validates function duplication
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
                            ErrorMessage = $"Invalid function object for item: {item.Name}"
                        };
                    }

                    // Additional function-specific validation can be added here
                }

                return new ValidationResult { IsValid = true };
            }
            catch (Exception ex)
            {
                return new ValidationResult
                {
                    IsValid = false,
                    ErrorMessage = $"Function validation error: {ex.Message}"
                };
            }
        }

        /// <summary>
        /// Duplicates functions
        /// </summary>
        public async Task<DuplicationResult> Duplicate(List<DuplicationItem> items, DuplicationSettings settings)
        {
            var result = new DuplicationResult();
            
            try
            {
                var functionCollection = _zenonProject.FunctionCollection;
                if (functionCollection == null)
                {
                    result.IsSuccess = false;
                    result.ErrorMessage = "Function collection not available";
                    return result;
                }

                foreach (var item in items)
                {
                    var originalFunction = item.OriginalObject;
                    if (originalFunction == null)
                    {
                        continue;
                    }

                    await Task.Run(() =>
                    {
                        try
                        {
                            // Create new function based on type
                            var newFunction = CreateFunction(functionCollection, originalFunction, item.NewName);
                            if (newFunction != null)
                            {
                                // Copy properties
                                CopyFunctionProperties(originalFunction, newFunction, settings);
                                result.ProcessedCount++;
                            }
                        }
                        catch (Exception ex)
                        {
                            throw new Exception($"Error duplicating function '{item.Name}': {ex.Message}", ex);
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

        private string GetFunctionName(object function)
        {
            try
            {
                // Use reflection to get the Name property
                var nameProperty = function.GetType().GetProperty("Name");
                return nameProperty?.GetValue(function)?.ToString() ?? "Unknown";
            }
            catch
            {
                return "Unknown";
            }
        }

        private string GetFunctionDescription(object function)
        {
            try
            {
                // Use reflection to get the Description property
                var descProperty = function.GetType().GetProperty("Description");
                return descProperty?.GetValue(function)?.ToString() ?? "";
            }
            catch
            {
                return "";
            }
        }

        private object CreateFunction(object functionCollection, object originalFunction, string newName)
        {
            try
            {
                // Determine function type and create accordingly
                var functionType = originalFunction.GetType();
                
                // Use reflection to call the appropriate Create method
                var createMethod = functionCollection.GetType().GetMethod("Create", new[] { typeof(string) });
                if (createMethod != null)
                {
                    return createMethod.Invoke(functionCollection, new object[] { newName });
                }

                // Alternative approach: try to find type-specific create methods
                var createMethods = functionCollection.GetType().GetMethods()
                    .Where(m => m.Name.StartsWith("Create") && m.GetParameters().Length > 0)
                    .ToList();

                foreach (var method in createMethods)
                {
                    var parameters = method.GetParameters();
                    if (parameters.Length >= 1 && parameters[0].ParameterType == typeof(string))
                    {
                        try
                        {
                            return method.Invoke(functionCollection, new object[] { newName });
                        }
                        catch
                        {
                            // Continue to next method
                        }
                    }
                }

                return null;
            }
            catch (Exception ex)
            {
                throw new Exception($"Error creating function: {ex.Message}", ex);
            }
        }

        private void CopyFunctionProperties(object source, object target, DuplicationSettings settings)
        {
            try
            {
                // Get all properties from source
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

                            // Copy the value
                            targetProp.SetValue(target, value);
                        }
                        catch
                        {
                            // Skip properties that can't be copied
                        }
                    }
                }

                // Copy specific function properties if available
                CopySpecificFunctionProperties(source, target, settings);
            }
            catch (Exception ex)
            {
                throw new Exception($"Error copying function properties: {ex.Message}", ex);
            }
        }

        private void CopySpecificFunctionProperties(object source, object target, DuplicationSettings settings)
        {
            try
            {
                // Handle specific function types that might need special copying logic
                var sourceType = source.GetType().Name;
                
                switch (sourceType)
                {
                    case "FunctionVba":
                    case "FunctionCFunction":
                        CopyScriptFunctionProperties(source, target, settings);
                        break;
                    case "FunctionSystemFunction":
                        CopySystemFunctionProperties(source, target, settings);
                        break;
                    default:
                        // Generic function copying already handled above
                        break;
                }
            }
            catch
            {
                // Ignore errors in specific copying
            }
        }

        private void CopyScriptFunctionProperties(object source, object target, DuplicationSettings settings)
        {
            try
            {
                // Copy script-specific properties
                var sourceType = source.GetType();
                var targetType = target.GetType();

                // Copy script code
                var codeProperty = sourceType.GetProperty("Code");
                var targetCodeProperty = targetType.GetProperty("Code");
                
                if (codeProperty != null && targetCodeProperty != null)
                {
                    var code = codeProperty.GetValue(source);
                    targetCodeProperty.SetValue(target, code);
                }

                // Copy parameters
                var parametersProperty = sourceType.GetProperty("Parameters");
                var targetParametersProperty = targetType.GetProperty("Parameters");
                
                if (parametersProperty != null && targetParametersProperty != null)
                {
                    var parameters = parametersProperty.GetValue(source);
                    targetParametersProperty.SetValue(target, parameters);
                }
            }
            catch
            {
                // Ignore errors in script function copying
            }
        }

        private void CopySystemFunctionProperties(object source, object target, DuplicationSettings settings)
        {
            try
            {
                // Copy system function specific properties
                var sourceType = source.GetType();
                var targetType = target.GetType();

                // Copy function ID or type
                var functionIdProperty = sourceType.GetProperty("FunctionId");
                var targetFunctionIdProperty = targetType.GetProperty("FunctionId");
                
                if (functionIdProperty != null && targetFunctionIdProperty != null)
                {
                    var functionId = functionIdProperty.GetValue(source);
                    targetFunctionIdProperty.SetValue(target, functionId);
                }

                // Copy parameters
                var parametersProperty = sourceType.GetProperty("Parameters");
                var targetParametersProperty = targetType.GetProperty("Parameters");
                
                if (parametersProperty != null && targetParametersProperty != null)
                {
                    var parameters = parametersProperty.GetValue(source);
                    // Note: Parameters might need deep copying depending on the structure
                    targetParametersProperty.SetValue(target, parameters);
                }
            }
            catch
            {
                // Ignore errors in system function copying
            }
        }

        #endregion
    }
}