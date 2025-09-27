# UIA Inspector PRO - Macro Features

## ✅ Improvements Implemented

### 1. **Working Macro Execution**
- Removed the "Roslyn scripting required" message
- Implemented a real macro parser and executor
- Parses and executes the generated C# UIA code line by line
- Supports all major UI Automation patterns

### 2. **Auto-Highlight on Selection**
- When you click on any element in the tree, it automatically highlights it
- Hold `Ctrl` while clicking to skip auto-highlight
- Visual feedback makes it easy to identify which element you're working with

### 3. **Test Element Button** 🧪
- New button to test actions on the selected element immediately
- No need to add to macro first - test directly
- Supports all actions: Click, SetFocus, SetValue, SendKeys, Toggle, Select, etc.
- Interactive prompts for SetValue and SendKeys actions

### 4. **Enhanced Macro Generation**
- Better element identification with escaped strings
- Adds comments showing which property is being used to find elements
- More readable generated code with proper formatting
- Auto-highlights elements when added to macro

### 5. **Improved UI Layout**
- Larger macro button panel (60px height) for better visibility
- Run Script button with green color and play icon ▶
- Test Element button with blue color and test tube icon 🧪
- Better button organization with icons

## How to Use the Macro Features

### Creating a Macro:
1. **Select a Window** - Click on a window from the left panel
2. **Browse Elements** - Navigate the UIA tree (elements auto-highlight when selected)
3. **Choose Action** - Select action from dropdown (Click, SetValue, etc.)
4. **Add to Macro** - Click "Add Element" button
5. **Review Code** - Generated code appears in the macro editor

### Testing Elements:
1. **Select Element** - Click any element in the tree
2. **Choose Action** - Select from the dropdown
3. **Click Test Element** - Executes the action immediately
4. **For SetValue/SendKeys** - Enter value in the popup dialog

### Running Macros:
1. **Build Your Macro** - Add multiple elements and actions
2. **Click Run Script** - Green play button executes the entire macro
3. **Watch Status** - Status bar shows execution progress
4. **Success/Error Messages** - Popup shows result

## Supported Actions

| Action | Description | Pattern Used |
|--------|-------------|--------------|
| **Click** | Clicks/invokes the element | InvokePattern |
| **SetFocus** | Sets keyboard focus to element | SetFocus() |
| **SetValue** | Sets text value (with popup) | ValuePattern |
| **SendKeys** | Sends keystrokes (with popup) | SendKeys.SendWait() |
| **Toggle** | Toggles checkboxes/switches | TogglePattern |
| **Select** | Selects list/combo items | SelectionItemPattern |
| **Invoke** | Invokes button action | InvokePattern |
| **GetText** | Retrieves element text | Current.Name |
| **Highlight** | Highlights element visually | Custom overlay |

## Macro Code Structure

Generated macros follow this structure:

```csharp
// Finding by AutomationId: button1
var element = root.FindFirst(TreeScope.Descendants, 
    new PropertyCondition(AutomationElement.AutomationIdProperty, "button1"));
if (element != null)
{
    var pattern = (InvokePattern)element.GetCurrentPattern(InvokePattern.Pattern);
    pattern.Invoke();
    Thread.Sleep(300);
}
else
{
    throw new Exception("Element not found");
}
```

## Advanced Features

### Element Finding Priority:
1. **AutomationId** - Most reliable, unique identifier
2. **Name** - Element text/label
3. **ClassName** - Window class name
4. **ControlType** - Added as comment for reference

### Error Handling:
- Each element action wrapped in try/catch
- Clear error messages showing which element failed
- Continues execution after errors (configurable)

### Execution Flow:
1. Parse macro line by line
2. Skip comments and empty lines
3. Find elements using PropertyCondition
4. Execute actions on found elements
5. Add delays between actions (300ms default)

## Tips for Best Results

### For Reliable Macros:
- Use elements with AutomationId when possible
- Test each element individually before adding to macro
- Add appropriate delays between actions
- Use SetFocus before SendKeys

### For Complex Automation:
- Break down into smaller macros
- Test frequently using Test Element button
- Use the highlight feature to verify correct elements
- Check pattern support in the Properties tab

### Troubleshooting:
- **Element not found**: Verify the element is visible and the property hasn't changed
- **Pattern not supported**: Check Patterns tab to see supported patterns
- **Timing issues**: Increase Thread.Sleep values in generated code
- **Focus issues**: Add explicit SetFocus before keyboard actions

## Keyboard Shortcuts

- **Click element**: Auto-highlights
- **Ctrl + Click element**: Select without highlight
- **Double-click tree node**: Expand and load children

## Future Enhancements Possible

- Record mode to capture user actions
- Conditional logic (if/else)
- Loops and iterations
- Variables and data-driven testing
- Export to standalone C# application
- Import/export macro files
- Macro templates library