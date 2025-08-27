using System;
using System.ComponentModel;

namespace ZenonDuplicator.Models
{
    /// <summary>
    /// Represents an item that can be duplicated
    /// </summary>
    public class DuplicationItem : INotifyPropertyChanged
    {
        private bool _isSelected;
        private string _name;
        private string _newName;
        private string _description;
        private DuplicationItemType _type;

        #region Properties

        /// <summary>
        /// Gets or sets whether this item is selected for duplication
        /// </summary>
        public bool IsSelected
        {
            get => _isSelected;
            set
            {
                if (_isSelected != value)
                {
                    _isSelected = value;
                    OnPropertyChanged(nameof(IsSelected));
                }
            }
        }

        /// <summary>
        /// Gets or sets the original name of the item
        /// </summary>
        public string Name
        {
            get => _name;
            set
            {
                if (_name != value)
                {
                    _name = value;
                    OnPropertyChanged(nameof(Name));
                    
                    // Auto-generate new name if not set
                    if (string.IsNullOrEmpty(_newName))
                    {
                        NewName = GenerateNewName(value);
                    }
                }
            }
        }

        /// <summary>
        /// Gets or sets the new name for the duplicated item
        /// </summary>
        public string NewName
        {
            get => _newName;
            set
            {
                if (_newName != value)
                {
                    _newName = value;
                    OnPropertyChanged(nameof(NewName));
                }
            }
        }

        /// <summary>
        /// Gets or sets the description of the item
        /// </summary>
        public string Description
        {
            get => _description;
            set
            {
                if (_description != value)
                {
                    _description = value;
                    OnPropertyChanged(nameof(Description));
                }
            }
        }

        /// <summary>
        /// Gets or sets the type of the item
        /// </summary>
        public DuplicationItemType Type
        {
            get => _type;
            set
            {
                if (_type != value)
                {
                    _type = value;
                    OnPropertyChanged(nameof(Type));
                }
            }
        }

        /// <summary>
        /// Gets the display name including type information
        /// </summary>
        public string DisplayName => $"[{Type}] {Name}";

        /// <summary>
        /// Gets or sets the original ZENON object reference
        /// </summary>
        public object OriginalObject { get; set; }

        #endregion

        #region Methods

        /// <summary>
        /// Generates a new name based on the original name
        /// </summary>
        private string GenerateNewName(string originalName)
        {
            if (string.IsNullOrEmpty(originalName))
                return "Copy_" + DateTime.Now.ToString("yyyyMMdd_HHmmss");

            return $"{originalName}_Copy";
        }

        /// <summary>
        /// Validates the duplication item
        /// </summary>
        public bool IsValid()
        {
            return !string.IsNullOrWhiteSpace(Name) && 
                   !string.IsNullOrWhiteSpace(NewName) && 
                   Name != NewName;
        }

        #endregion

        #region INotifyPropertyChanged Implementation

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        #endregion
    }

    /// <summary>
    /// Enumeration of duplication item types
    /// </summary>
    public enum DuplicationItemType
    {
        Variable,
        Function,
        Script,
        Screen,
        Symbol,
        Archive,
        Recipe,
        Report,
        AlarmGroup,
        Driver
    }
}