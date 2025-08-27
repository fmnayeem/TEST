using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using Microsoft.Win32;
using Scada.AddIn.Contracts;
using ZenonDuplicator.Logic;
using ZenonDuplicator.Models;

namespace ZenonDuplicator.UI
{
    /// <summary>
    /// Interaction logic for DuplicatorWindow.xaml
    /// </summary>
    public partial class DuplicatorWindow : Window
    {
        #region Private Fields

        private readonly IProject _zenonProject;
        private readonly DuplicationManager _duplicationManager;
        private readonly DuplicationSettings _settings;
        private readonly ObservableCollection<DuplicationItem> _availableObjects;
        private readonly ObservableCollection<DuplicationItem> _selectedObjects;
        private readonly CollectionViewSource _availableObjectsView;

        #endregion

        #region Constructor

        public DuplicatorWindow(IProject zenonProject)
        {
            InitializeComponent();
            
            _zenonProject = zenonProject ?? throw new ArgumentNullException(nameof(zenonProject));
            _duplicationManager = new DuplicationManager(_zenonProject);
            _settings = new DuplicationSettings();
            _availableObjects = new ObservableCollection<DuplicationItem>();
            _selectedObjects = new ObservableCollection<DuplicationItem>();
            
            // Set up collection view for filtering
            _availableObjectsView = new CollectionViewSource { Source = _availableObjects };
            _availableObjectsView.Filter += AvailableObjectsView_Filter;
            
            InitializeUI();
            LoadAvailableObjects();
        }

        #endregion

        #region Initialization

        private void InitializeUI()
        {
            // Bind data grids
            AvailableObjectsGrid.ItemsSource = _availableObjectsView.View;
            SelectedObjectsGrid.ItemsSource = _selectedObjects;
            PreviewGrid.ItemsSource = _selectedObjects;
            
            // Initialize settings controls
            NamingConventionCombo.SelectedIndex = 0; // Suffix
            NameSuffixBox.Text = _settings.NameSuffix;
            NamePrefixBox.Text = _settings.NamePrefix;
            BackupPathBox.Text = _settings.BackupPath;
            
            // Subscribe to collection changed events
            _selectedObjects.CollectionChanged += SelectedObjects_CollectionChanged;
            
            UpdateUI();
        }

        private async void LoadAvailableObjects()
        {
            try
            {
                StatusText.Text = "Loading objects...";
                ProgressBar.Visibility = Visibility.Visible;
                ProgressBar.IsIndeterminate = true;
                
                await Task.Run(() =>
                {
                    var objects = _duplicationManager.GetAvailableObjects();
                    
                    Dispatcher.Invoke(() =>
                    {
                        _availableObjects.Clear();
                        foreach (var obj in objects)
                        {
                            _availableObjects.Add(obj);
                        }
                    });
                });
                
                StatusText.Text = $"Loaded {_availableObjects.Count} objects";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading objects: {ex.Message}", "Error", 
                              MessageBoxButton.OK, MessageBoxImage.Error);
                StatusText.Text = "Error loading objects";
            }
            finally
            {
                ProgressBar.Visibility = Visibility.Collapsed;
                ProgressBar.IsIndeterminate = false;
            }
        }

        #endregion

        #region Event Handlers - Object Selection

        private void FilterTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            _availableObjectsView.View.Refresh();
        }

        private void ObjectTypeFilter_Changed(object sender, RoutedEventArgs e)
        {
            _availableObjectsView.View.Refresh();
        }

        private void ClearFilter_Click(object sender, RoutedEventArgs e)
        {
            FilterTextBox.Text = "";
            FilterVariables.IsChecked = true;
            FilterFunctions.IsChecked = true;
            FilterScripts.IsChecked = true;
            FilterScreens.IsChecked = true;
            FilterSymbols.IsChecked = true;
            _availableObjectsView.View.Refresh();
        }

        private void SelectAll_Click(object sender, RoutedEventArgs e)
        {
            foreach (DuplicationItem item in _availableObjectsView.View)
            {
                item.IsSelected = true;
            }
        }

        private void SelectNone_Click(object sender, RoutedEventArgs e)
        {
            foreach (DuplicationItem item in _availableObjectsView.View)
            {
                item.IsSelected = false;
            }
        }

        private void Refresh_Click(object sender, RoutedEventArgs e)
        {
            LoadAvailableObjects();
        }

        private void AddSelected_Click(object sender, RoutedEventArgs e)
        {
            var selectedItems = _availableObjects.Where(x => x.IsSelected).ToList();
            foreach (var item in selectedItems)
            {
                if (!_selectedObjects.Contains(item))
                {
                    _selectedObjects.Add(item);
                }
            }
        }

        private void RemoveSelected_Click(object sender, RoutedEventArgs e)
        {
            var itemsToRemove = SelectedObjectsGrid.SelectedItems.Cast<DuplicationItem>().ToList();
            foreach (var item in itemsToRemove)
            {
                _selectedObjects.Remove(item);
                item.IsSelected = false;
            }
        }

        private void AddAll_Click(object sender, RoutedEventArgs e)
        {
            foreach (DuplicationItem item in _availableObjectsView.View)
            {
                if (!_selectedObjects.Contains(item))
                {
                    _selectedObjects.Add(item);
                    item.IsSelected = true;
                }
            }
        }

        private void RemoveAll_Click(object sender, RoutedEventArgs e)
        {
            foreach (var item in _selectedObjects.ToList())
            {
                item.IsSelected = false;
            }
            _selectedObjects.Clear();
        }

        #endregion

        #region Event Handlers - Settings

        private void NamingConvention_Changed(object sender, SelectionChangedEventArgs e)
        {
            var selectedItem = NamingConventionCombo.SelectedItem as ComboBoxItem;
            if (selectedItem != null && Enum.TryParse<NamingConvention>(selectedItem.Tag.ToString(), out var convention))
            {
                _settings.NamingConvention = convention;
                UpdateNamingControls();
            }
        }

        private void NamingSettings_Changed(object sender, TextChangedEventArgs e)
        {
            _settings.NamePrefix = NamePrefixBox.Text;
            _settings.NameSuffix = NameSuffixBox.Text;
        }

        private void ApplyNamingToAll_Click(object sender, RoutedEventArgs e)
        {
            foreach (var item in _selectedObjects)
            {
                item.NewName = _settings.GenerateNewName(item.Name);
            }
        }

        private void ResetNames_Click(object sender, RoutedEventArgs e)
        {
            foreach (var item in _selectedObjects)
            {
                item.NewName = item.Name + "_Copy";
            }
        }

        private void CreateBackup_Changed(object sender, RoutedEventArgs e)
        {
            _settings.CreateBackup = CreateBackupCheck.IsChecked == true;
        }

        private void BrowseBackupPath_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new System.Windows.Forms.FolderBrowserDialog
            {
                Description = "Select backup folder",
                SelectedPath = _settings.BackupPath
            };
            
            if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            {
                _settings.BackupPath = dialog.SelectedPath;
                BackupPathBox.Text = _settings.BackupPath;
            }
        }

        #endregion

        #region Event Handlers - Preview & Execute

        private async void Validate_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                StatusText.Text = "Validating...";
                ValidateButton.IsEnabled = false;
                
                var result = await Task.Run(() => _duplicationManager.ValidateDuplication(_selectedObjects.ToList()));
                
                if (result.IsValid)
                {
                    StatusText.Text = "Validation successful. Ready to execute.";
                    ExecuteButton.IsEnabled = true;
                }
                else
                {
                    StatusText.Text = $"Validation failed: {result.ErrorMessage}";
                    MessageBox.Show($"Validation failed:\n{result.ErrorMessage}", "Validation Error",
                                  MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            catch (Exception ex)
            {
                StatusText.Text = "Validation error";
                MessageBox.Show($"Error during validation: {ex.Message}", "Error",
                              MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                ValidateButton.IsEnabled = true;
            }
        }

        private async void Execute_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show("Are you sure you want to proceed with duplication? This action cannot be undone.",
                               "Confirm Duplication", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            {
                return;
            }

            try
            {
                StatusText.Text = "Executing duplication...";
                ExecuteButton.IsEnabled = false;
                ProgressBar.Visibility = Visibility.Visible;
                ProgressBar.IsIndeterminate = true;
                
                // Update settings from UI
                UpdateSettingsFromUI();
                
                var result = await Task.Run(() => _duplicationManager.ExecuteDuplication(_selectedObjects.ToList(), _settings));
                
                if (result.IsSuccess)
                {
                    StatusText.Text = $"Duplication completed successfully. {result.ProcessedCount} objects duplicated.";
                    MessageBox.Show($"Duplication completed successfully!\n{result.ProcessedCount} objects were duplicated.",
                                  "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                    
                    // Refresh available objects
                    LoadAvailableObjects();
                }
                else
                {
                    StatusText.Text = $"Duplication failed: {result.ErrorMessage}";
                    MessageBox.Show($"Duplication failed:\n{result.ErrorMessage}", "Error",
                                  MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                StatusText.Text = "Duplication error";
                MessageBox.Show($"Error during duplication: {ex.Message}", "Error",
                              MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                ExecuteButton.IsEnabled = false;
                ProgressBar.Visibility = Visibility.Collapsed;
                ProgressBar.IsIndeterminate = false;
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        #endregion

        #region Private Methods

        private void AvailableObjectsView_Filter(object sender, FilterEventArgs e)
        {
            var item = e.Item as DuplicationItem;
            if (item == null)
            {
                e.Accepted = false;
                return;
            }

            // Text filter
            var filterText = FilterTextBox?.Text?.ToLower() ?? "";
            var textMatch = string.IsNullOrEmpty(filterText) || 
                           item.Name.ToLower().Contains(filterText) ||
                           item.Description?.ToLower().Contains(filterText) == true;

            // Type filter
            var typeMatch = (item.Type == DuplicationItemType.Variable && FilterVariables?.IsChecked == true) ||
                           (item.Type == DuplicationItemType.Function && FilterFunctions?.IsChecked == true) ||
                           (item.Type == DuplicationItemType.Script && FilterScripts?.IsChecked == true) ||
                           (item.Type == DuplicationItemType.Screen && FilterScreens?.IsChecked == true) ||
                           (item.Type == DuplicationItemType.Symbol && FilterSymbols?.IsChecked == true);

            e.Accepted = textMatch && typeMatch;
        }

        private void SelectedObjects_CollectionChanged(object sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            UpdateUI();
        }

        private void UpdateUI()
        {
            SelectionSummary.Text = $"{_selectedObjects.Count} objects selected for duplication";
            ExecuteButton.IsEnabled = false; // Will be enabled after validation
        }

        private void UpdateNamingControls()
        {
            switch (_settings.NamingConvention)
            {
                case NamingConvention.Prefix:
                    NamePrefixBox.IsEnabled = true;
                    NameSuffixBox.IsEnabled = false;
                    break;
                case NamingConvention.Suffix:
                    NamePrefixBox.IsEnabled = false;
                    NameSuffixBox.IsEnabled = true;
                    break;
                case NamingConvention.PrefixAndSuffix:
                    NamePrefixBox.IsEnabled = true;
                    NameSuffixBox.IsEnabled = true;
                    break;
            }
        }

        private void UpdateSettingsFromUI()
        {
            _settings.CopyDescription = CopyDescriptionCheck.IsChecked == true;
            _settings.CopyComments = CopyCommentsCheck.IsChecked == true;
            _settings.CopyLimits = CopyLimitsCheck.IsChecked == true;
            _settings.CopyReactionMatrix = CopyReactionMatrixCheck.IsChecked == true;
            _settings.CreateBackup = CreateBackupCheck.IsChecked == true;
            _settings.BackupPath = BackupPathBox.Text;
            _settings.NamePrefix = NamePrefixBox.Text;
            _settings.NameSuffix = NameSuffixBox.Text;
        }

        #endregion
    }
}