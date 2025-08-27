using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Scada.AddIn.Contracts;
using Scada.AddIn.Contracts.Variable;
using ZenonDuplicator.Models;

namespace ZenonDuplicator.Logic
{
    /// <summary>
    /// Handles duplication of ZENON variables
    /// </summary>
    public class VariableDuplicator
    {
        #region Private Fields

        private readonly IProject _zenonProject;

        #endregion

        #region Constructor

        public VariableDuplicator(IProject zenonProject)
        {
            _zenonProject = zenonProject ?? throw new ArgumentNullException(nameof(zenonProject));
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Gets all available variables that can be duplicated
        /// </summary>
        public List<DuplicationItem> GetAvailableItems()
        {
            var items = new List<DuplicationItem>();

            try
            {
                var variableCollection = _zenonProject.VariableCollection;
                if (variableCollection != null)
                {
                    foreach (IVariable variable in variableCollection)
                    {
                        items.Add(new DuplicationItem
                        {
                            Name = variable.Name,
                            Description = variable.Description ?? "",
                            Type = DuplicationItemType.Variable,
                            OriginalObject = variable
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Error retrieving variables: {ex.Message}", ex);
            }

            return items;
        }

        /// <summary>
        /// Gets existing variable names
        /// </summary>
        public List<string> GetExistingNames()
        {
            var names = new List<string>();

            try
            {
                var variableCollection = _zenonProject.VariableCollection;
                if (variableCollection != null)
                {
                    foreach (IVariable variable in variableCollection)
                    {
                        names.Add(variable.Name);
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Error retrieving variable names: {ex.Message}", ex);
            }

            return names;
        }

        /// <summary>
        /// Validates variable duplication
        /// </summary>
        public ValidationResult Validate(List<DuplicationItem> items)
        {
            try
            {
                foreach (var item in items)
                {
                    if (!(item.OriginalObject is IVariable variable))
                    {
                        return new ValidationResult
                        {
                            IsValid = false,
                            ErrorMessage = $"Invalid variable object for item: {item.Name}"
                        };
                    }

                    // Additional variable-specific validation can be added here
                }

                return new ValidationResult { IsValid = true };
            }
            catch (Exception ex)
            {
                return new ValidationResult
                {
                    IsValid = false,
                    ErrorMessage = $"Variable validation error: {ex.Message}"
                };
            }
        }

        /// <summary>
        /// Duplicates variables
        /// </summary>
        public async Task<DuplicationResult> Duplicate(List<DuplicationItem> items, DuplicationSettings settings)
        {
            var result = new DuplicationResult();
            
            try
            {
                var variableCollection = _zenonProject.VariableCollection;
                if (variableCollection == null)
                {
                    result.IsSuccess = false;
                    result.ErrorMessage = "Variable collection not available";
                    return result;
                }

                foreach (var item in items)
                {
                    if (!(item.OriginalObject is IVariable originalVariable))
                    {
                        continue;
                    }

                    await Task.Run(() =>
                    {
                        try
                        {
                            // Create new variable
                            var newVariable = variableCollection.Create(item.NewName);
                            if (newVariable != null)
                            {
                                // Copy properties
                                CopyVariableProperties(originalVariable, newVariable, settings);
                                result.ProcessedCount++;
                            }
                        }
                        catch (Exception ex)
                        {
                            throw new Exception($"Error duplicating variable '{item.Name}': {ex.Message}", ex);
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

        private void CopyVariableProperties(IVariable source, IVariable target, DuplicationSettings settings)
        {
            try
            {
                // Copy basic properties
                target.DataType = source.DataType;
                target.DriverFlags = source.DriverFlags;
                target.NetAddress = source.NetAddress;
                target.Offset = source.Offset;
                target.Unit = source.Unit;
                target.ScalingType = source.ScalingType;

                // Copy description if requested
                if (settings.CopyDescription && !string.IsNullOrEmpty(source.Description))
                {
                    target.Description = source.Description;
                }

                // Copy limits if requested
                if (settings.CopyLimits)
                {
                    target.MinValue = source.MinValue;
                    target.MaxValue = source.MaxValue;
                    target.LimitValues = source.LimitValues;
                }

                // Copy additional properties
                target.InitialValue = source.InitialValue;
                target.Factor = source.Factor;
                target.Offset = source.Offset;
                target.Substitution = source.Substitution;

                // Copy alarm settings
                target.AlarmSettings = source.AlarmSettings;

                // Copy archive settings if available
                if (source.Archive != null)
                {
                    target.Archive = source.Archive;
                }

                // Copy reaction matrix if requested and available
                if (settings.CopyReactionMatrix && source.ReactionMatrix != null)
                {
                    // Note: Reaction matrix copying would require specific ZENON API calls
                    // This is a simplified implementation
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Error copying variable properties: {ex.Message}", ex);
            }
        }

        #endregion
    }
}