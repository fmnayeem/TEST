# Changelog

All notable changes to the ZENON Duplicator AddIn will be documented in this file.

## [1.0.0] - 2024-12-19

### Added
- Initial release of ZENON Duplicator AddIn
- Support for duplicating variables with full property copying
- Support for duplicating functions (VBA, C, System functions)
- Support for duplicating scripts with code and settings
- Support for duplicating screens with layout preservation
- Support for duplicating symbols with geometry and appearance
- Interactive WPF GUI with tabbed interface
- Object selection with filtering capabilities
- Flexible naming conventions (prefix, suffix, both)
- Comprehensive validation system
- Backup creation before duplication
- Progress tracking and status updates
- Robust error handling and recovery
- Batch operations for multiple objects
- Real-time preview of duplication operations

### Features
- **Object Types**: Variables, Functions, Scripts, Screens, Symbols
- **GUI Components**: 
  - Object selection with filters
  - Duplication settings configuration
  - Preview and execution interface
- **Validation**: 
  - Name conflict detection
  - Invalid character checking
  - Object-specific validation rules
- **Safety Features**:
  - Automatic backup creation
  - Confirmation dialogs
  - Rollback capabilities (where possible)
- **User Experience**:
  - Progress indicators
  - Status messages
  - Error reporting
  - Context-sensitive help

### Technical Details
- Built with .NET Framework 4.8
- WPF GUI framework
- Modular architecture with separate duplicators
- Reflection-based API interaction for compatibility
- Async operations for responsive UI
- Comprehensive error handling

### Known Limitations
- Complex object relationships may require manual adjustment
- Some advanced properties may not be copied automatically
- Large-scale operations may take significant time
- ZENON API limitations may prevent certain operations

## [Planned for 1.1.0]

### Planned Features
- Support for additional object types (Archives, Recipes, Reports)
- Enhanced symbol element copying
- Improved performance for large operations
- Advanced filtering and search capabilities
- Export/import of duplication configurations
- Scheduled duplication operations
- Integration with ZENON version control

### Planned Improvements
- Better error recovery mechanisms
- Enhanced validation rules
- Improved UI responsiveness
- Additional naming convention options
- Batch configuration management
- Enhanced logging and diagnostics

### Planned Bug Fixes
- Address any reported compatibility issues
- Improve memory usage for large projects
- Enhanced error messages
- UI stability improvements