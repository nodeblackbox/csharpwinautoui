# C# UIA Inspector PRO

A comprehensive Windows UI Automation inspector and macro generator built in C# with Windows Forms.

## Features

### 🔍 Window Discovery
- **Refresh Windows**: Scan all visible windows and applications
- **Deep Scan**: Include hidden/background windows
- **Visible Only Filter**: Toggle to show/hide offscreen windows
- **Process Information**: View process ID, class name, and window properties

### 🌳 UIA Element Tree
- **Lazy Loading**: Efficient tree expansion with on-demand loading
- **Element Selection**: Click to select and inspect UI elements
- **Property Inspector**: View detailed element properties and automation patterns
- **Focus Control**: Set focus to selected elements

### ✨ Visual Highlighting
- **Highlight Element**: Overlay red highlight on selected element
- **Highlight All**: Show all elements in a window with yellow overlays
- **Spy Mode**: Real-time inspection by hovering over UI elements
- **Auto-dismiss**: Highlights automatically disappear after 2-3 seconds

### 🤖 Macro Generation
- **Code Templates**: Generate C# UI Automation code snippets
- **Multiple Actions**: Click, SetFocus, SetValue, SendKeys, Toggle, Select, etc.
- **Smart Finding**: Use AutomationId, Name, or ClassName for element location
- **Copy to Clipboard**: Easy export of generated automation scripts

### 🌐 Browser Analysis
- **Multi-Browser Support**: Detect Chrome, Firefox, Edge, Opera
- **Tab Detection**: Find and analyze browser tabs
- **JSON Export**: Export browser structure to detailed JSON files
- **URL Extraction**: Attempt to get current page URLs

## Requirements

- .NET 6.0 or higher
- Windows 10/11
- Visual Studio 2022 or .NET SDK

## Quick Start

### Option 1: Using Batch File
1. Double-click `build_and_run.bat`
2. The application will build and launch automatically

### Option 2: Using Command Line
```bash
# Build the project
dotnet build UIAInspectorPro.csproj

# Run the application
dotnet run --project UIAInspectorPro.csproj
```

### Option 3: Using Visual Studio
1. Open `UIAInspectorPro.csproj` in Visual Studio
2. Press F5 to build and run

## Usage Guide

### Basic Workflow
1. **Discover Windows**: Click "🔄 Refresh" to scan available windows
2. **Select Window**: Click on a window in the left tree view
3. **Browse Elements**: Expand the UIA tree (middle panel) by double-clicking nodes
4. **Inspect Properties**: Select elements to view their properties and patterns
5. **Generate Code**: Choose an action and click "Add Element" to generate automation code

### Spy Mode
1. Enable "🕵 Spy Mode" checkbox
2. Hover your mouse over any UI element
3. Properties will update in real-time showing element details
4. Disable spy mode when finished

### Macro Creation
1. Select a UI element from the tree
2. Choose an action from the dropdown (Click, SetValue, etc.)
3. Click "Add Element" to generate code
4. Copy the generated code to use in your automation projects

### Browser Mapping
1. Open some browser windows/tabs
2. Click "Map Browsers to JSON"
3. A detailed JSON file will be created in the application directory
4. Use this for web automation analysis

## Code Structure

The application is organized in a single file with these main components:

- **UIAInspectorForm**: Main Windows Forms UI
- **UIA**: Static helper class for UI Automation operations
- **UIABrowser**: Browser-specific functionality and JSON mapping
- **Program**: Application entry point

## Key Features Explained

### Window Enumeration
- Scans desktop for Window and Pane control types
- Filters by visibility and process information
- Sorts by process ID and window name

### Tree Expansion
- Implements lazy loading for performance
- Uses TreeWalker for efficient element traversal
- Handles exceptions gracefully for problematic elements

### Pattern Detection
- Automatically detects supported UI Automation patterns
- Shows available interaction methods (Invoke, Value, Toggle, etc.)
- Provides pattern-specific code generation

### Error Handling
- Comprehensive try-catch blocks prevent crashes
- Graceful degradation for inaccessible elements
- User-friendly error messages

## Troubleshooting

### Common Issues
1. **Build Errors**: Ensure .NET 6.0+ SDK is installed
2. **UI Automation Access**: Run as administrator if needed for some applications
3. **Element Not Found**: Some UI elements may be protected or use custom controls

### Performance Tips
- Use "Visible Only" filter for better performance
- Limit tree expansion depth for complex applications
- Close highlight overlays before selecting many elements

## Extensions

The code is designed to be easily extensible:

- Add new automation patterns in the macro generator
- Extend browser detection for additional browsers
- Add export formats beyond JSON
- Implement advanced element selection criteria

## License

This project is provided as-is for educational and development purposes.