# ZENON Duplicator AddIn

A comprehensive COPA-DATA ZENON AddIn for duplicating variables, functions, scripts, screens, symbols, and other objects with an interactive GUI.

## Features

- **Interactive GUI**: User-friendly WPF interface for selecting and configuring duplication operations
- **Multi-Object Support**: Duplicate variables, functions, scripts, screens, and symbols
- **Flexible Naming**: Configurable naming conventions with prefix/suffix options
- **Batch Operations**: Select and duplicate multiple objects simultaneously
- **Validation**: Comprehensive validation before duplication to prevent conflicts
- **Backup Creation**: Optional backup creation before performing duplication
- **Progress Tracking**: Real-time progress indication and status updates
- **Error Handling**: Robust error handling with detailed error messages

## Supported Object Types

- **Variables**: All variable types with properties, limits, and alarm settings
- **Functions**: VBA functions, C functions, and system functions
- **Scripts**: VBA scripts and other script types
- **Screens**: Complete screen duplication including layout and elements
- **Symbols**: Symbol duplication with geometry and appearance properties

## Requirements

- COPA-DATA ZENON 12 or later
- .NET Framework 4.8 or later
- Microsoft Visual Studio 2019 or later (for building)

## Installation

### From Release
1. Download the latest release from the releases page
2. Extract the files to your desired location
3. Copy `ZenonDuplicator.dll` to your ZENON AddIn directory (typically `C:\Program Files (x86)\COPA-DATA\zenon [version]\AddIn\`)
4. Register the AddIn in ZENON Editor:
   - Open ZENON Editor
   - Go to Tools → Options → AddIns
   - Add the `ZenonDuplicator.dll` file
5. Restart ZENON Editor

### Building from Source
1. Clone or download the repository
2. Open `ZenonDuplicator.sln` in Visual Studio
3. Adjust ZENON API references in the project file if needed:
   - Update paths to `Scada.AddIn.Contracts.dll` and `SCADA.Common.dll`
4. Build the solution (Release configuration recommended)
5. Follow installation steps above using the built DLL

### Quick Build
Run `Build.bat` for automated building with MSBuild.

## Usage

1. Open ZENON Editor with an active project
2. Launch the ZENON Duplicator from the Tools menu or AddIn manager
3. **Object Selection**:
   - Browse available objects in the left panel
   - Use filters to narrow down the list
   - Select objects to duplicate and move them to the right panel
4. **Configure Settings**:
   - Set naming conventions (prefix, suffix, or both)
   - Choose what properties to copy (descriptions, comments, limits, etc.)
   - Configure backup options
5. **Preview & Execute**:
   - Review the duplication preview
   - Validate the operation
   - Execute the duplication

## Configuration

### Naming Conventions
- **Suffix**: Adds text to the end of object names (e.g., `Motor1` → `Motor1_Copy`)
- **Prefix**: Adds text to the beginning of object names (e.g., `Motor1` → `Copy_Motor1`)
- **Prefix and Suffix**: Combines both approaches

### Copy Options
- **Copy Descriptions**: Include object descriptions in duplicated objects
- **Copy Comments**: Include comments and documentation
- **Copy Limits**: Copy value limits and ranges for variables
- **Copy Reaction Matrix**: Copy alarm and event reaction matrices (where applicable)

### Backup Settings
- **Create Backup**: Automatically create a project backup before duplication
- **Backup Path**: Specify where to store backup files

## Technical Details

### Architecture
- **AddIn Framework**: Implements ZENON's IEditorApplication interface
- **WPF GUI**: Modern, responsive user interface
- **Modular Design**: Separate duplicators for each object type
- **Async Operations**: Non-blocking operations with progress feedback

### Object Duplication Process
1. **Discovery**: Scan project for available objects using ZENON API
2. **Validation**: Check for naming conflicts and invalid configurations
3. **Backup**: Create project backup if enabled
4. **Duplication**: Create new objects with copied properties
5. **Verification**: Confirm successful creation

### Error Handling
- Comprehensive validation before operations
- Graceful handling of API limitations
- Detailed error messages and logging
- Recovery mechanisms for partial failures

## Development

### Project Structure
```
ZenonDuplicator/
├── DuplicatorAddIn.cs          # Main AddIn entry point
├── UI/
│   ├── DuplicatorWindow.xaml   # Main GUI window
│   └── DuplicatorWindow.xaml.cs
├── Logic/
│   ├── DuplicationManager.cs   # Core duplication logic
│   ├── VariableDuplicator.cs   # Variable-specific operations
│   ├── FunctionDuplicator.cs   # Function-specific operations
│   ├── ScriptDuplicator.cs     # Script-specific operations
│   ├── ScreenDuplicator.cs     # Screen-specific operations
│   └── SymbolDuplicator.cs     # Symbol-specific operations
└── Models/
    ├── DuplicationItem.cs      # Data model for objects
    └── DuplicationSettings.cs  # Configuration model
```

### Extending the AddIn
To add support for new object types:
1. Create a new duplicator class in the `Logic` folder
2. Implement the standard interface (GetAvailableItems, Validate, Duplicate)
3. Add the new type to `DuplicationItemType` enum
4. Update `DuplicationManager` to handle the new type
5. Add UI filters and options as needed

### API Compatibility
The AddIn uses reflection extensively to maintain compatibility across ZENON versions. Object property copying is designed to be resilient to API changes.

## Troubleshooting

### Common Issues

**AddIn doesn't appear in ZENON Editor**
- Verify the DLL is in the correct AddIn directory
- Check that all dependencies are available
- Ensure ZENON Editor was restarted after installation
- Check ZENON version compatibility

**"No active project" error**
- Ensure a ZENON project is open before launching the AddIn
- Verify the project is fully loaded

**Objects not appearing in the list**
- Check object type filters
- Verify objects exist in the current project
- Try refreshing the object list

**Duplication fails with validation errors**
- Check for naming conflicts
- Ensure new names meet ZENON naming requirements
- Verify sufficient permissions

### Debugging
Enable detailed logging in `app.config`:
```xml
<add key="EnableDetailedLogging" value="true" />
```

## License

This project is provided as-is for educational and development purposes. Please ensure compliance with COPA-DATA licensing terms when using with ZENON.

## Contributing

Contributions are welcome! Please:
1. Fork the repository
2. Create a feature branch
3. Make your changes with appropriate tests
4. Submit a pull request

## Support

For issues, questions, or feature requests, please create an issue in the repository.

## Acknowledgments

- COPA-DATA for the ZENON platform and API
- Microsoft for the .NET Framework and WPF
- The ZENON community for testing and feedback