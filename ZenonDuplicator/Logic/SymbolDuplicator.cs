using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Scada.AddIn.Contracts;
using ZenonDuplicator.Models;

namespace ZenonDuplicator.Logic
{
    /// <summary>
    /// Handles duplication of ZENON symbols
    /// </summary>
    public class SymbolDuplicator
    {
        #region Private Fields

        private readonly IProject _zenonProject;

        #endregion

        #region Constructor

        public SymbolDuplicator(IProject zenonProject)
        {
            _zenonProject = zenonProject ?? throw new ArgumentNullException(nameof(zenonProject));
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Gets all available symbols that can be duplicated
        /// </summary>
        public List<DuplicationItem> GetAvailableItems()
        {
            var items = new List<DuplicationItem>();

            try
            {
                var symbolCollection = GetSymbolCollection();
                if (symbolCollection != null)
                {
                    foreach (var symbol in GetSymbolsFromCollection(symbolCollection))
                    {
                        items.Add(new DuplicationItem
                        {
                            Name = GetSymbolName(symbol),
                            Description = GetSymbolDescription(symbol),
                            Type = DuplicationItemType.Symbol,
                            OriginalObject = symbol
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Error retrieving symbols: {ex.Message}", ex);
            }

            return items;
        }

        /// <summary>
        /// Gets existing symbol names
        /// </summary>
        public List<string> GetExistingNames()
        {
            var names = new List<string>();

            try
            {
                var symbolCollection = GetSymbolCollection();
                if (symbolCollection != null)
                {
                    foreach (var symbol in GetSymbolsFromCollection(symbolCollection))
                    {
                        names.Add(GetSymbolName(symbol));
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Error retrieving symbol names: {ex.Message}", ex);
            }

            return names;
        }

        /// <summary>
        /// Validates symbol duplication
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
                            ErrorMessage = $"Invalid symbol object for item: {item.Name}"
                        };
                    }

                    // Validate symbol name length
                    if (item.NewName.Length > 128)
                    {
                        return new ValidationResult
                        {
                            IsValid = false,
                            ErrorMessage = $"Symbol name too long (max 128 characters): {item.NewName}"
                        };
                    }

                    // Validate symbol name doesn't contain invalid characters
                    var invalidChars = new char[] { '\\', '/', ':', '*', '?', '"', '<', '>', '|', ' ' };
                    if (item.NewName.IndexOfAny(invalidChars) >= 0)
                    {
                        return new ValidationResult
                        {
                            IsValid = false,
                            ErrorMessage = $"Symbol name contains invalid characters: {item.NewName}"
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
                    ErrorMessage = $"Symbol validation error: {ex.Message}"
                };
            }
        }

        /// <summary>
        /// Duplicates symbols
        /// </summary>
        public async Task<DuplicationResult> Duplicate(List<DuplicationItem> items, DuplicationSettings settings)
        {
            var result = new DuplicationResult();
            
            try
            {
                var symbolCollection = GetSymbolCollection();
                if (symbolCollection == null)
                {
                    result.IsSuccess = false;
                    result.ErrorMessage = "Symbol collection not available";
                    return result;
                }

                foreach (var item in items)
                {
                    var originalSymbol = item.OriginalObject;
                    if (originalSymbol == null)
                    {
                        continue;
                    }

                    await Task.Run(() =>
                    {
                        try
                        {
                            // Create new symbol
                            var newSymbol = CreateSymbol(symbolCollection, originalSymbol, item.NewName);
                            if (newSymbol != null)
                            {
                                // Copy properties
                                CopySymbolProperties(originalSymbol, newSymbol, settings);
                                
                                // Copy symbol elements
                                CopySymbolElements(originalSymbol, newSymbol, settings);
                                
                                result.ProcessedCount++;
                            }
                        }
                        catch (Exception ex)
                        {
                            throw new Exception($"Error duplicating symbol '{item.Name}': {ex.Message}", ex);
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

        private object GetSymbolCollection()
        {
            try
            {
                var projectType = _zenonProject.GetType();
                
                // Look for symbol-related properties
                var symbolProperties = new[] { "SymbolCollection", "Symbols", "SymbolLibrary", "Graphics" };
                
                foreach (var propName in symbolProperties)
                {
                    var property = projectType.GetProperty(propName);
                    if (property != null)
                    {
                        var collection = property.GetValue(_zenonProject);
                        if (collection != null)
                        {
                            return collection;
                        }
                    }
                }

                // Check for nested symbol collections
                var graphicsProperty = projectType.GetProperty("Graphics");
                if (graphicsProperty != null)
                {
                    var graphics = graphicsProperty.GetValue(_zenonProject);
                    if (graphics != null)
                    {
                        var symbolsProperty = graphics.GetType().GetProperty("Symbols");
                        if (symbolsProperty != null)
                        {
                            return symbolsProperty.GetValue(graphics);
                        }
                    }
                }

                return null;
            }
            catch
            {
                return null;
            }
        }

        private IEnumerable<object> GetSymbolsFromCollection(object collection)
        {
            var symbols = new List<object>();

            try
            {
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
                            var symbol = currentProperty.GetValue(enumerator);
                            if (symbol != null)
                            {
                                symbols.Add(symbol);
                            }
                        }
                    }
                }
                else
                {
                    // Try to access as indexable collection
                    var countProperty = collectionType.GetProperty("Count");
                    var indexerProperty = collectionType.GetProperties()
                        .FirstOrDefault(p => p.GetIndexParameters().Length == 1);

                    if (countProperty != null && indexerProperty != null)
                    {
                        var count = (int)countProperty.GetValue(collection);
                        for (int i = 0; i < count; i++)
                        {
                            var symbol = indexerProperty.GetValue(collection, new object[] { i });
                            if (symbol != null)
                            {
                                symbols.Add(symbol);
                            }
                        }
                    }
                }
            }
            catch
            {
                // Return empty list on error
            }

            return symbols;
        }

        private string GetSymbolName(object symbol)
        {
            try
            {
                var nameProperty = symbol.GetType().GetProperty("Name");
                return nameProperty?.GetValue(symbol)?.ToString() ?? "Unknown";
            }
            catch
            {
                return "Unknown";
            }
        }

        private string GetSymbolDescription(object symbol)
        {
            try
            {
                var descProperties = new[] { "Description", "Comment", "Title", "Info" };
                
                foreach (var propName in descProperties)
                {
                    var property = symbol.GetType().GetProperty(propName);
                    if (property != null)
                    {
                        var value = property.GetValue(symbol)?.ToString();
                        if (!string.IsNullOrEmpty(value))
                        {
                            return value;
                        }
                    }
                }
                
                return "";
            }
            catch
            {
                return "";
            }
        }

        private object CreateSymbol(object symbolCollection, object originalSymbol, string newName)
        {
            try
            {
                var collectionType = symbolCollection.GetType();
                
                // Try different creation methods
                var creationMethods = new[] { "Create", "Add", "CreateNew", "AddNew", "Insert" };
                
                foreach (var methodName in creationMethods)
                {
                    var method = collectionType.GetMethod(methodName, new[] { typeof(string) });
                    if (method != null)
                    {
                        try
                        {
                            return method.Invoke(symbolCollection, new object[] { newName });
                        }
                        catch
                        {
                            // Continue to next method
                        }
                    }
                }

                // Try copy/clone methods if available
                var cloneMethods = new[] { "Clone", "Copy", "Duplicate" };
                foreach (var methodName in cloneMethods)
                {
                    var method = collectionType.GetMethod(methodName);
                    if (method != null)
                    {
                        var parameters = method.GetParameters();
                        if (parameters.Length == 1 && parameters[0].ParameterType == originalSymbol.GetType())
                        {
                            try
                            {
                                var clonedSymbol = method.Invoke(symbolCollection, new object[] { originalSymbol });
                                if (clonedSymbol != null)
                                {
                                    // Try to set the name
                                    var nameProperty = clonedSymbol.GetType().GetProperty("Name");
                                    if (nameProperty != null && nameProperty.CanWrite)
                                    {
                                        nameProperty.SetValue(clonedSymbol, newName);
                                    }
                                    return clonedSymbol;
                                }
                            }
                            catch
                            {
                                // Continue to next method
                            }
                        }
                    }
                }

                // Try methods with additional parameters
                var createMethods = collectionType.GetMethods()
                    .Where(m => creationMethods.Contains(m.Name) && m.GetParameters().Length > 1)
                    .ToList();

                foreach (var method in createMethods)
                {
                    var parameters = method.GetParameters();
                    var args = new object[parameters.Length];
                    args[0] = newName;
                    
                    // Fill other parameters with default values
                    for (int i = 1; i < parameters.Length; i++)
                    {
                        args[i] = GetDefaultValue(parameters[i].ParameterType);
                    }

                    try
                    {
                        return method.Invoke(symbolCollection, args);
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
                throw new Exception($"Error creating symbol: {ex.Message}", ex);
            }
        }

        private void CopySymbolProperties(object source, object target, DuplicationSettings settings)
        {
            try
            {
                var sourceType = source.GetType();
                var targetType = target.GetType();
                var sourceProperties = sourceType.GetProperties();

                foreach (var sourceProp in sourceProperties)
                {
                    // Skip read-only properties, Name (already set), and complex objects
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

                            // Skip complex objects that need special handling
                            if (IsComplexObject(sourceProp.PropertyType))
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

                // Copy symbol-specific properties
                CopySymbolGeometry(source, target, settings);
                CopySymbolAppearance(source, target, settings);
            }
            catch (Exception ex)
            {
                throw new Exception($"Error copying symbol properties: {ex.Message}", ex);
            }
        }

        private void CopySymbolGeometry(object source, object target, DuplicationSettings settings)
        {
            try
            {
                var sourceType = source.GetType();
                var targetType = target.GetType();

                // Copy geometry properties
                var geometryProperties = new[] { "Width", "Height", "X", "Y", "Position", "Size", 
                                               "Rotation", "ScaleX", "ScaleY", "Bounds" };

                foreach (var propName in geometryProperties)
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
            }
            catch
            {
                // Ignore errors in geometry copying
            }
        }

        private void CopySymbolAppearance(object source, object target, DuplicationSettings settings)
        {
            try
            {
                var sourceType = source.GetType();
                var targetType = target.GetType();

                // Copy appearance properties
                var appearanceProperties = new[] { "FillColor", "BorderColor", "LineWidth", "LineStyle",
                                                 "Font", "FontSize", "FontColor", "TextAlign",
                                                 "BackgroundColor", "Transparency", "Visible" };

                foreach (var propName in appearanceProperties)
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
            }
            catch
            {
                // Ignore errors in appearance copying
            }
        }

        private void CopySymbolElements(object source, object target, DuplicationSettings settings)
        {
            try
            {
                var sourceType = source.GetType();
                var targetType = target.GetType();

                // Look for element collections
                var elementProperties = new[] { "Elements", "Children", "Objects", "Components", "Items" };

                foreach (var propName in elementProperties)
                {
                    var sourceProp = sourceType.GetProperty(propName);
                    var targetProp = targetType.GetProperty(propName);
                    
                    if (sourceProp != null && targetProp != null && sourceProp.CanRead)
                    {
                        var sourceElements = sourceProp.GetValue(source);
                        var targetElements = targetProp.GetValue(target);
                        
                        if (sourceElements != null && targetElements != null)
                        {
                            // Copy elements from source to target
                            CopyElementCollection(sourceElements, targetElements, settings);
                            break; // Found and processed elements
                        }
                    }
                }

                // Copy dynamic properties/variables if available
                CopySymbolVariables(source, target, settings);
            }
            catch
            {
                // Ignore errors in element copying
            }
        }

        private void CopyElementCollection(object sourceCollection, object targetCollection, DuplicationSettings settings)
        {
            try
            {
                // This is a complex operation that depends heavily on the specific ZENON API
                // In a real implementation, you would need to iterate through source elements
                // and create corresponding elements in the target collection
                
                // The actual implementation would require detailed knowledge of ZENON's symbol object model
                // and would involve deep copying of graphical elements, connections, etc.
            }
            catch
            {
                // Ignore errors in element collection copying
            }
        }

        private void CopySymbolVariables(object source, object target, DuplicationSettings settings)
        {
            try
            {
                var sourceType = source.GetType();
                var targetType = target.GetType();

                // Look for variable connections
                var variableProperties = new[] { "Variables", "Connections", "Links", "DataBindings" };

                foreach (var propName in variableProperties)
                {
                    var sourceProp = sourceType.GetProperty(propName);
                    var targetProp = targetType.GetProperty(propName);
                    
                    if (sourceProp != null && targetProp != null && sourceProp.CanRead)
                    {
                        var sourceVars = sourceProp.GetValue(source);
                        if (sourceVars != null)
                        {
                            // Copy variable connections
                            // Note: This would require careful handling to ensure variable references are valid
                            if (targetProp.CanWrite)
                            {
                                try
                                {
                                    targetProp.SetValue(target, sourceVars);
                                }
                                catch
                                {
                                    // Variable copying failed, continue
                                }
                            }
                        }
                    }
                }
            }
            catch
            {
                // Ignore errors in variable copying
            }
        }

        private bool IsComplexObject(Type type)
        {
            // Check if type is a complex object that should not be copied directly
            return !type.IsPrimitive && 
                   !type.IsEnum && 
                   type != typeof(string) && 
                   type != typeof(DateTime) && 
                   type != typeof(decimal) &&
                   !type.IsValueType;
        }

        private object GetDefaultValue(Type type)
        {
            if (type.IsValueType)
            {
                return Activator.CreateInstance(type);
            }
            return null;
        }

        #endregion
    }
}