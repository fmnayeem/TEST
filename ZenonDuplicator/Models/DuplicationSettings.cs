using System;
using System.ComponentModel;

namespace ZenonDuplicator.Models
{
    /// <summary>
    /// Settings for the duplication process
    /// </summary>
    public class DuplicationSettings : INotifyPropertyChanged
    {
        private string _namePrefix;
        private string _nameSuffix;
        private bool _includeVariables;
        private bool _includeFunctions;
        private bool _includeScripts;
        private bool _includeScreens;
        private bool _includeSymbols;
        private bool _includeArchives;
        private bool _includeRecipes;
        private bool _includeReports;
        private bool _includeAlarmGroups;
        private bool _includeDrivers;
        private bool _copyDescription;
        private bool _copyComments;
        private bool _copyLimits;
        private bool _copyReactionMatrix;
        private bool _createBackup;
        private string _backupPath;
        private NamingConvention _namingConvention;

        #region Constructor

        public DuplicationSettings()
        {
            // Set default values
            _namePrefix = "";
            _nameSuffix = "_Copy";
            _includeVariables = true;
            _includeFunctions = true;
            _includeScripts = true;
            _includeScreens = true;
            _includeSymbols = true;
            _includeArchives = false;
            _includeRecipes = false;
            _includeReports = false;
            _includeAlarmGroups = false;
            _includeDrivers = false;
            _copyDescription = true;
            _copyComments = true;
            _copyLimits = true;
            _copyReactionMatrix = false;
            _createBackup = true;
            _backupPath = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            _namingConvention = NamingConvention.Suffix;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets or sets the prefix to add to duplicated item names
        /// </summary>
        public string NamePrefix
        {
            get => _namePrefix;
            set
            {
                if (_namePrefix != value)
                {
                    _namePrefix = value;
                    OnPropertyChanged(nameof(NamePrefix));
                }
            }
        }

        /// <summary>
        /// Gets or sets the suffix to add to duplicated item names
        /// </summary>
        public string NameSuffix
        {
            get => _nameSuffix;
            set
            {
                if (_nameSuffix != value)
                {
                    _nameSuffix = value;
                    OnPropertyChanged(nameof(NameSuffix));
                }
            }
        }

        /// <summary>
        /// Gets or sets whether to include variables in duplication
        /// </summary>
        public bool IncludeVariables
        {
            get => _includeVariables;
            set
            {
                if (_includeVariables != value)
                {
                    _includeVariables = value;
                    OnPropertyChanged(nameof(IncludeVariables));
                }
            }
        }

        /// <summary>
        /// Gets or sets whether to include functions in duplication
        /// </summary>
        public bool IncludeFunctions
        {
            get => _includeFunctions;
            set
            {
                if (_includeFunctions != value)
                {
                    _includeFunctions = value;
                    OnPropertyChanged(nameof(IncludeFunctions));
                }
            }
        }

        /// <summary>
        /// Gets or sets whether to include scripts in duplication
        /// </summary>
        public bool IncludeScripts
        {
            get => _includeScripts;
            set
            {
                if (_includeScripts != value)
                {
                    _includeScripts = value;
                    OnPropertyChanged(nameof(IncludeScripts));
                }
            }
        }

        /// <summary>
        /// Gets or sets whether to include screens in duplication
        /// </summary>
        public bool IncludeScreens
        {
            get => _includeScreens;
            set
            {
                if (_includeScreens != value)
                {
                    _includeScreens = value;
                    OnPropertyChanged(nameof(IncludeScreens));
                }
            }
        }

        /// <summary>
        /// Gets or sets whether to include symbols in duplication
        /// </summary>
        public bool IncludeSymbols
        {
            get => _includeSymbols;
            set
            {
                if (_includeSymbols != value)
                {
                    _includeSymbols = value;
                    OnPropertyChanged(nameof(IncludeSymbols));
                }
            }
        }

        /// <summary>
        /// Gets or sets whether to include archives in duplication
        /// </summary>
        public bool IncludeArchives
        {
            get => _includeArchives;
            set
            {
                if (_includeArchives != value)
                {
                    _includeArchives = value;
                    OnPropertyChanged(nameof(IncludeArchives));
                }
            }
        }

        /// <summary>
        /// Gets or sets whether to include recipes in duplication
        /// </summary>
        public bool IncludeRecipes
        {
            get => _includeRecipes;
            set
            {
                if (_includeRecipes != value)
                {
                    _includeRecipes = value;
                    OnPropertyChanged(nameof(IncludeRecipes));
                }
            }
        }

        /// <summary>
        /// Gets or sets whether to include reports in duplication
        /// </summary>
        public bool IncludeReports
        {
            get => _includeReports;
            set
            {
                if (_includeReports != value)
                {
                    _includeReports = value;
                    OnPropertyChanged(nameof(IncludeReports));
                }
            }
        }

        /// <summary>
        /// Gets or sets whether to include alarm groups in duplication
        /// </summary>
        public bool IncludeAlarmGroups
        {
            get => _includeAlarmGroups;
            set
            {
                if (_includeAlarmGroups != value)
                {
                    _includeAlarmGroups = value;
                    OnPropertyChanged(nameof(IncludeAlarmGroups));
                }
            }
        }

        /// <summary>
        /// Gets or sets whether to include drivers in duplication
        /// </summary>
        public bool IncludeDrivers
        {
            get => _includeDrivers;
            set
            {
                if (_includeDrivers != value)
                {
                    _includeDrivers = value;
                    OnPropertyChanged(nameof(IncludeDrivers));
                }
            }
        }

        /// <summary>
        /// Gets or sets whether to copy descriptions
        /// </summary>
        public bool CopyDescription
        {
            get => _copyDescription;
            set
            {
                if (_copyDescription != value)
                {
                    _copyDescription = value;
                    OnPropertyChanged(nameof(CopyDescription));
                }
            }
        }

        /// <summary>
        /// Gets or sets whether to copy comments
        /// </summary>
        public bool CopyComments
        {
            get => _copyComments;
            set
            {
                if (_copyComments != value)
                {
                    _copyComments = value;
                    OnPropertyChanged(nameof(CopyComments));
                }
            }
        }

        /// <summary>
        /// Gets or sets whether to copy limits
        /// </summary>
        public bool CopyLimits
        {
            get => _copyLimits;
            set
            {
                if (_copyLimits != value)
                {
                    _copyLimits = value;
                    OnPropertyChanged(nameof(CopyLimits));
                }
            }
        }

        /// <summary>
        /// Gets or sets whether to copy reaction matrix
        /// </summary>
        public bool CopyReactionMatrix
        {
            get => _copyReactionMatrix;
            set
            {
                if (_copyReactionMatrix != value)
                {
                    _copyReactionMatrix = value;
                    OnPropertyChanged(nameof(CopyReactionMatrix));
                }
            }
        }

        /// <summary>
        /// Gets or sets whether to create a backup before duplication
        /// </summary>
        public bool CreateBackup
        {
            get => _createBackup;
            set
            {
                if (_createBackup != value)
                {
                    _createBackup = value;
                    OnPropertyChanged(nameof(CreateBackup));
                }
            }
        }

        /// <summary>
        /// Gets or sets the backup path
        /// </summary>
        public string BackupPath
        {
            get => _backupPath;
            set
            {
                if (_backupPath != value)
                {
                    _backupPath = value;
                    OnPropertyChanged(nameof(BackupPath));
                }
            }
        }

        /// <summary>
        /// Gets or sets the naming convention
        /// </summary>
        public NamingConvention NamingConvention
        {
            get => _namingConvention;
            set
            {
                if (_namingConvention != value)
                {
                    _namingConvention = value;
                    OnPropertyChanged(nameof(NamingConvention));
                }
            }
        }

        #endregion

        #region Methods

        /// <summary>
        /// Generates a new name based on the settings
        /// </summary>
        public string GenerateNewName(string originalName)
        {
            if (string.IsNullOrEmpty(originalName))
                return "UnnamedCopy";

            switch (NamingConvention)
            {
                case NamingConvention.Prefix:
                    return $"{NamePrefix}{originalName}";
                case NamingConvention.Suffix:
                    return $"{originalName}{NameSuffix}";
                case NamingConvention.PrefixAndSuffix:
                    return $"{NamePrefix}{originalName}{NameSuffix}";
                default:
                    return $"{originalName}_Copy";
            }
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
    /// Naming convention for duplicated items
    /// </summary>
    public enum NamingConvention
    {
        Prefix,
        Suffix,
        PrefixAndSuffix
    }
}