using System;
using System.Windows;
using Scada.AddIn.Contracts;
using Scada.AddIn.Contracts.Variable;
using ZenonDuplicator.UI;

namespace ZenonDuplicator
{
    /// <summary>
    /// Main AddIn class for ZENON Duplicator
    /// Provides interactive GUI for duplicating variables, functions, scripts, screens, and symbols
    /// </summary>
    [AddInExtension("ZENON Duplicator", "Interactive tool for duplicating ZENON objects")]
    public class DuplicatorAddIn : IEditorApplication
    {
        #region Private Fields
        
        private IProject _zenonProject;
        private IEditorApplication _zenonEditor;
        
        #endregion

        #region IEditorApplication Implementation

        /// <summary>
        /// Called when the AddIn is started
        /// </summary>
        /// <param name="context">The editor application context</param>
        public void Run(IEditorApplicationContext context)
        {
            try
            {
                // Store reference to ZENON project and editor
                _zenonProject = context.WorkspaceApplication.ActiveWorkspace?.ActiveProject;
                _zenonEditor = context.WorkspaceApplication as IEditorApplication;

                if (_zenonProject == null)
                {
                    MessageBox.Show("No active ZENON project found. Please open a project first.", 
                                   "ZENON Duplicator", 
                                   MessageBoxButton.OK, 
                                   MessageBoxImage.Warning);
                    return;
                }

                // Show the main duplicator window
                ShowDuplicatorWindow();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error starting ZENON Duplicator: {ex.Message}", 
                               "Error", 
                               MessageBoxButton.OK, 
                               MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Called when the AddIn is stopped
        /// </summary>
        public void Stop()
        {
            // Cleanup resources if needed
            _zenonProject = null;
            _zenonEditor = null;
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Shows the main duplicator window
        /// </summary>
        private void ShowDuplicatorWindow()
        {
            try
            {
                var duplicatorWindow = new DuplicatorWindow(_zenonProject);
                duplicatorWindow.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error opening duplicator window: {ex.Message}", 
                               "Error", 
                               MessageBoxButton.OK, 
                               MessageBoxImage.Error);
            }
        }

        #endregion

        #region Public Properties

        /// <summary>
        /// Gets the current ZENON project
        /// </summary>
        public IProject ZenonProject => _zenonProject;

        /// <summary>
        /// Gets the current ZENON editor application
        /// </summary>
        public IEditorApplication ZenonEditor => _zenonEditor;

        #endregion
    }
}