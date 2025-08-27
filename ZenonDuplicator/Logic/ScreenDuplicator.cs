using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Scada.AddIn.Contracts;
using ZenonDuplicator.Models;

namespace ZenonDuplicator.Logic
{
    /// <summary>
    /// Handles duplication of ZENON screens
    /// </summary>
    public class ScreenDuplicator
    {
        #region Private Fields

        private readonly IProject _zenonProject;

        #endregion

        #region Constructor

        public ScreenDuplicator(IProject zenonProject)
        {
            _zenonProject = zenonProject ?? throw new ArgumentNullException(nameof(zenonProject));
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Gets all available screens that can be duplicated
        /// </summary>
        public List<DuplicationItem> GetAvailableItems()
        {
            var items = new List<DuplicationItem>();

            try
            {
                var screenCollection = GetScreenCollection();
                if (screenCollection != null)
                {
                    foreach (var screen in GetScreensFromCollection(screenCollection))
                    {
                        items.Add(new DuplicationItem
                        {
                            Name = GetScreenName(screen),
                            Description = GetScreenDescription(screen),
                            Type = DuplicationItemType.Screen,
                            OriginalObject = screen
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Error retrieving screens: {ex.Message}", ex);
            }

            return items;
        }

        /// <summary>
        /// Gets existing screen names
        /// </summary>
        public List<string> GetExistingNames()
        {
            var names = new List<string>();

            try
            {
                var screenCollection = GetScreenCollection();
                if (screenCollection != null)
                {
                    foreach (var screen in GetScreensFromCollection(screenCollection))
                    {
                        names.Add(GetScreenName(screen));
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Error retrieving screen names: {ex.Message}", ex);
            }

            return names;
        }

        /// <summary>
        /// Validates screen duplication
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
                            ErrorMessage = $"Invalid screen object for item: {item.Name}"
                        };
                    }

                    // Validate screen name length (ZENON screens typically have length limits)
                    if (item.NewName.Length > 64)
                    {
                        return new ValidationResult
                        {
                            IsValid = false,
                            ErrorMessage = $"Screen name too long (max 64 characters): {item.NewName}"
                        };
                    }

                    // Validate screen name doesn't contain invalid characters
                    var invalidChars = new char[] { '\\', '/', ':', '*', '?', '"', '<', '>', '|' };
                    if (item.NewName.IndexOfAny(invalidChars) >= 0)
                    {
                        return new ValidationResult
                        {
                            IsValid = false,
                            ErrorMessage = $"Screen name contains invalid characters: {item.NewName}"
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
                    ErrorMessage = $"Screen validation error: {ex.Message}"
                };
            }
        }

        /// <summary>
        /// Duplicates screens
        /// </summary>
        public async Task<DuplicationResult> Duplicate(List<DuplicationItem> items, DuplicationSettings settings)
        {
            var result = new DuplicationResult();
            
            try
            {
                var screenCollection = GetScreenCollection();
                if (screenCollection == null)
                {
                    result.IsSuccess = false;
                    result.ErrorMessage = "Screen collection not available";
                    return result;
                }

                foreach (var item in items)
                {
                    var originalScreen = item.OriginalObject;
                    if (originalScreen == null)
                    {
                        continue;
                    }

                    await Task.Run(() =>
                    {
                        try
                        {
                            // Create new screen
                            var newScreen = CreateScreen(screenCollection, originalScreen, item.NewName);
                            if (newScreen != null)
                            {
                                // Copy properties
                                CopyScreenProperties(originalScreen, newScreen, settings);
                                
                                // Copy screen elements
                                CopyScreenElements(originalScreen, newScreen, settings);
                                
                                result.ProcessedCount++;
                            }
                        }
                        catch (Exception ex)
                        {
                            throw new Exception($"Error duplicating screen '{item.Name}': {ex.Message}", ex);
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

        private object GetScreenCollection()
        {
            try
            {
                var projectType = _zenonProject.GetType();
                
                // Look for screen-related properties
                var screenProperties = new[] { "ScreenCollection", "Screens", "Pictures", "PictureCollection" };
                
                foreach (var propName in screenProperties)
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

                return null;
            }
            catch
            {
                return null;
            }
        }

        private IEnumerable<object> GetScreensFromCollection(object collection)
        {
            var screens = new List<object>();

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
                            var screen = currentProperty.GetValue(enumerator);
                            if (screen != null)
                            {
                                screens.Add(screen);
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
                            var screen = indexerProperty.GetValue(collection, new object[] { i });
                            if (screen != null)
                            {
                                screens.Add(screen);
                            }
                        }
                    }
                }
            }
            catch
            {
                // Return empty list on error
            }

            return screens;
        }

        private string GetScreenName(object screen)
        {
            try
            {
                var nameProperty = screen.GetType().GetProperty("Name");
                return nameProperty?.GetValue(screen)?.ToString() ?? "Unknown";
            }
            catch
            {
                return "Unknown";
            }
        }

        private string GetScreenDescription(object screen)
        {
            try
            {
                var descProperties = new[] { "Description", "Comment", "Title" };
                
                foreach (var propName in descProperties)
                {
                    var property = screen.GetType().GetProperty(propName);
                    if (property != null)
                    {
                        var value = property.GetValue(screen)?.ToString();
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

        private object CreateScreen(object screenCollection, object originalScreen, string newName)
        {
            try
            {
                var collectionType = screenCollection.GetType();
                
                // Try different creation methods
                var creationMethods = new[] { "Create", "Add", "CreateNew", "AddNew" };
                
                foreach (var methodName in creationMethods)
                {
                    var method = collectionType.GetMethod(methodName, new[] { typeof(string) });
                    if (method != null)
                    {
                        try
                        {
                            return method.Invoke(screenCollection, new object[] { newName });
                        }
                        catch
                        {
                            // Continue to next method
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
                        return method.Invoke(screenCollection, args);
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
                throw new Exception($"Error creating screen: {ex.Message}", ex);
            }
        }

        private void CopyScreenProperties(object source, object target, DuplicationSettings settings)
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

                // Copy screen-specific properties
                CopyScreenLayout(source, target, settings);
                CopyScreenSettings(source, target, settings);
            }
            catch (Exception ex)
            {
                throw new Exception($"Error copying screen properties: {ex.Message}", ex);
            }
        }

        private void CopyScreenLayout(object source, object target, DuplicationSettings settings)
        {
            try
            {
                var sourceType = source.GetType();
                var targetType = target.GetType();

                // Copy layout properties
                var layoutProperties = new[] { "Width", "Height", "BackgroundColor", "BackgroundImage", 
                                             "GridSize", "ShowGrid", "SnapToGrid" };

                foreach (var propName in layoutProperties)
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
                // Ignore errors in layout copying
            }
        }

        private void CopyScreenSettings(object source, object target, DuplicationSettings settings)
        {
            try
            {
                var sourceType = source.GetType();
                var targetType = target.GetType();

                // Copy screen settings
                var settingsProperties = new[] { "RefreshRate", "Scaling", "Position", "ZoomFactor",
                                               "ShowInFullscreen", "ShowTitleBar", "Resizable" };

                foreach (var propName in settingsProperties)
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
                // Ignore errors in settings copying
            }
        }

        private void CopyScreenElements(object source, object target, DuplicationSettings settings)
        {
            try
            {
                var sourceType = source.GetType();
                var targetType = target.GetType();

                // Look for element collections
                var elementProperties = new[] { "Elements", "Controls", "Objects", "Items" };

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
            }
            catch
            {
                // Ignore errors in element copying - this is complex and may not always work
            }
        }

        private void CopyElementCollection(object sourceCollection, object targetCollection, DuplicationSettings settings)
        {
            try
            {
                // This is a complex operation that depends heavily on the specific ZENON API
                // In a real implementation, you would need to iterate through source elements
                // and create corresponding elements in the target collection
                
                // For now, we'll leave this as a placeholder
                // The actual implementation would require detailed knowledge of ZENON's object model
            }
            catch
            {
                // Ignore errors in element collection copying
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