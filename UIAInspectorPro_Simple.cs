using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Automation;
using System.Windows.Forms;
using System.Diagnostics;

namespace UIAInspectorPro
{
    public partial class UIAInspectorForm : Form
    {
        private AutomationElement selectedWindow;
        private AutomationElement selectedElement;
        private Dictionary<TreeNode, AutomationElement> nodeToElement = new Dictionary<TreeNode, AutomationElement>();
        private List<Form> highlightOverlays = new List<Form>();
        private bool spyMode = false;
        private System.Windows.Forms.Timer spyTimer;
        private List<AutomationElement> allElementsList = new List<AutomationElement>();

        // UI Controls
        private TableLayoutPanel mainLayout;
        private TreeView winTreeView;
        private TreeView uiaTreeView;
        private ListBox winInfoList;
        private ListBox propsList;
        private ListBox patternsList;
        private ComboBox actionCombo;
        private TextBox macroText;
        private CheckBox visibleOnlyCheck;
        private CheckBox spyCheck;
        private Label statusLabel;
        private Button refreshBtn, focusWinBtn, focusElBtn, highlightElBtn, highlightAllBtn, addMacroBtn, runMacroBtn, copyMacroBtn, clearMacroBtn;
        private TextBox searchBox;

        public UIAInspectorForm()
        {
            this.Text = "C# UIA Inspector PRO - SIMPLE VERSION";
            this.Size = new Size(1400, 800);
            this.FormBorderStyle = FormBorderStyle.Sizable;
            this.StartPosition = FormStartPosition.CenterScreen;

            InitializeLayout();
            spyTimer = new System.Windows.Forms.Timer();
            spyTimer.Interval = 400;
            spyTimer.Tick += SpyTimerTick;
            ClearMacro();
            RefreshWindows();
        }

        private void InitializeLayout()
        {
            mainLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 4 };
            mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
            mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
            mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
            mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F)); // Headers
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F)); // Content
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F)); // Buttons
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 20F)); // Status
            this.Controls.Add(mainLayout);

            // Column 0: Windows
            mainLayout.Controls.Add(new Label { Text = "Windows", Font = new Font("Arial", 11, FontStyle.Bold), Dock = DockStyle.Fill }, 0, 0);
            winTreeView = new TreeView { Dock = DockStyle.Fill };
            mainLayout.Controls.Add(winTreeView, 0, 1);
            winTreeView.AfterSelect += OnWindowSelect;

            FlowLayoutPanel winButtons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight };
            refreshBtn = new Button { Text = "Refresh", AutoSize = true };
            refreshBtn.Click += (s, e) => RefreshWindows();
            focusWinBtn = new Button { Text = "Focus Window", AutoSize = true };
            focusWinBtn.Click += (s, e) => FocusSelectedWindow();
            visibleOnlyCheck = new CheckBox { Text = "Visible Only", Checked = true, AutoSize = true };
            visibleOnlyCheck.CheckedChanged += (s, e) => RefreshWindows();
            winButtons.Controls.Add(refreshBtn);
            winButtons.Controls.Add(focusWinBtn);
            winButtons.Controls.Add(visibleOnlyCheck);
            mainLayout.Controls.Add(winButtons, 0, 2);

            // Column 1: Info
            mainLayout.Controls.Add(new Label { Text = "Properties", Font = new Font("Arial", 11, FontStyle.Bold), Dock = DockStyle.Fill }, 1, 0);
            TabControl infoTabs = new TabControl { Dock = DockStyle.Fill };
            TabPage basicTab = new TabPage("Basic Info");
            winInfoList = new ListBox { Dock = DockStyle.Fill, Font = new Font("Consolas", 8) };
            basicTab.Controls.Add(winInfoList);
            TabPage propsTab = new TabPage("Properties");
            propsList = new ListBox { Dock = DockStyle.Fill, Font = new Font("Consolas", 8) };
            propsTab.Controls.Add(propsList);
            TabPage patternsTab = new TabPage("Patterns");
            patternsList = new ListBox { Dock = DockStyle.Fill, Font = new Font("Consolas", 8) };
            patternsTab.Controls.Add(patternsList);
            infoTabs.TabPages.Add(basicTab);
            infoTabs.TabPages.Add(propsTab);
            infoTabs.TabPages.Add(patternsTab);
            mainLayout.Controls.Add(infoTabs, 1, 1);
            mainLayout.SetRowSpan(infoTabs, 2);

            // Column 2: Elements List
            mainLayout.Controls.Add(new Label { Text = "ALL Elements List", Font = new Font("Arial", 11, FontStyle.Bold), Dock = DockStyle.Fill }, 2, 0);
            Panel elementsPanel = new Panel { Dock = DockStyle.Fill };
            
            // Search box
            searchBox = new TextBox { Dock = DockStyle.Top, Font = new Font("Consolas", 9) };
            searchBox.Text = "Type to search...";
            searchBox.ForeColor = Color.Gray;
            searchBox.GotFocus += (s, e) => { if (searchBox.Text == "Type to search...") { searchBox.Text = ""; searchBox.ForeColor = Color.Black; } };
            searchBox.LostFocus += (s, e) => { if (string.IsNullOrEmpty(searchBox.Text)) { searchBox.Text = "Type to search..."; searchBox.ForeColor = Color.Gray; } };
            searchBox.TextChanged += (s, e) => FilterElements(searchBox.Text == "Type to search..." ? "" : searchBox.Text);
            
            // Elements tree
            uiaTreeView = new TreeView { Dock = DockStyle.Fill, Font = new Font("Consolas", 7) };
            uiaTreeView.AfterSelect += OnElementSelect;
            
            elementsPanel.Controls.Add(uiaTreeView);
            elementsPanel.Controls.Add(searchBox);
            mainLayout.Controls.Add(elementsPanel, 2, 1);

            FlowLayoutPanel treeButtons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight };
            focusElBtn = new Button { Text = "Focus Element", AutoSize = true };
            focusElBtn.Click += (s, e) => FocusSelectedElement();
            highlightElBtn = new Button { Text = "Highlight Element", AutoSize = true };
            highlightElBtn.Click += (s, e) => HighlightSelectedElement();
            highlightAllBtn = new Button { Text = "Highlight ALL", BackColor = Color.Orange, AutoSize = true };
            highlightAllBtn.Click += (s, e) => HighlightAllInWindow();
            spyCheck = new CheckBox { Text = "Spy Mode", AutoSize = true };
            spyCheck.CheckedChanged += ToggleSpyMode;
            treeButtons.Controls.Add(focusElBtn);
            treeButtons.Controls.Add(highlightElBtn);
            treeButtons.Controls.Add(highlightAllBtn);
            treeButtons.Controls.Add(spyCheck);
            mainLayout.Controls.Add(treeButtons, 2, 2);

            // Column 3: Macro
            mainLayout.Controls.Add(new Label { Text = "Macro", Font = new Font("Arial", 11, FontStyle.Bold), Dock = DockStyle.Fill }, 3, 0);
            Panel macroPanel = new Panel { Dock = DockStyle.Fill };
            
            FlowLayoutPanel macroTop = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 30, FlowDirection = FlowDirection.LeftToRight };
            Label actionLabel = new Label { Text = "Action:", AutoSize = true };
            actionCombo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 100 };
            actionCombo.Items.AddRange(new string[] { "Click", "SetFocus", "SetValue", "SendKeys", "Toggle", "Select", "GetText", "Highlight" });
            actionCombo.SelectedIndex = 0;
            addMacroBtn = new Button { Text = "Add Element", BackColor = Color.Green, ForeColor = Color.White, AutoSize = true };
            addMacroBtn.Click += (s, e) => AddToMacro();
            macroTop.Controls.Add(actionLabel);
            macroTop.Controls.Add(actionCombo);
            macroTop.Controls.Add(addMacroBtn);

            macroText = new TextBox { Multiline = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill, Font = new Font("Consolas", 9) };
            
            FlowLayoutPanel macroButtons = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 30, FlowDirection = FlowDirection.LeftToRight };
            runMacroBtn = new Button { Text = "Run Script", BackColor = Color.Blue, ForeColor = Color.White, AutoSize = true };
            runMacroBtn.Click += (s, e) => RunMacro();
            copyMacroBtn = new Button { Text = "Copy", AutoSize = true };
            copyMacroBtn.Click += (s, e) => CopyMacro();
            clearMacroBtn = new Button { Text = "Clear", BackColor = Color.Red, ForeColor = Color.White, AutoSize = true };
            clearMacroBtn.Click += (s, e) => ClearMacro();
            macroButtons.Controls.Add(runMacroBtn);
            macroButtons.Controls.Add(copyMacroBtn);
            macroButtons.Controls.Add(clearMacroBtn);

            macroPanel.Controls.Add(macroTop);
            macroPanel.Controls.Add(macroText);
            macroPanel.Controls.Add(macroButtons);
            mainLayout.Controls.Add(macroPanel, 3, 1);
            mainLayout.SetRowSpan(macroPanel, 2);

            // Status
            statusLabel = new Label { Text = "Ready", Dock = DockStyle.Fill, BorderStyle = BorderStyle.Fixed3D };
            mainLayout.Controls.Add(statusLabel, 0, 3);
            mainLayout.SetColumnSpan(statusLabel, 4);
        }

        private void RefreshWindows()
        {
            statusLabel.Text = "Refreshing windows...";
            winTreeView.Nodes.Clear();
            nodeToElement.Clear();

            Task.Run(() =>
            {
                var windows = new List<AutomationElement>();
                var desktop = AutomationElement.RootElement;
                var condition = new OrCondition(
                    new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Window),
                    new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Pane)
                );
                
                try
                {
                    var allWindows = desktop.FindAll(TreeScope.Children, condition);
                    foreach (AutomationElement w in allWindows)
                    {
                        try
                        {
                            if (visibleOnlyCheck.Checked && w.Current.IsOffscreen) continue;
                            if (string.IsNullOrEmpty(w.Current.Name)) continue;
                            windows.Add(w);
                        }
                        catch { continue; }
                    }

                    windows = windows.OrderBy(w => w.Current.ProcessId).ThenBy(w => w.Current.Name).ToList();

                    this.Invoke((Action)(() =>
                    {
                        foreach (var w in windows)
                        {
                            try
                            {
                                var node = winTreeView.Nodes.Add(w.Current.Name ?? "(No title)");
                                nodeToElement[node] = w;
                            }
                            catch { continue; }
                        }
                        statusLabel.Text = $"Found {windows.Count} windows";
                    }));
                }
                catch (Exception ex)
                {
                    this.Invoke((Action)(() => statusLabel.Text = $"Error refreshing: {ex.Message}"));
                }
            });
        }

        private void FocusSelectedWindow()
        {
            if (selectedWindow == null) { MessageBox.Show("No window selected", "Error"); return; }
            try { selectedWindow.SetFocus(); statusLabel.Text = "Focused window"; } 
            catch (Exception ex) { MessageBox.Show($"Failed to focus window: {ex.Message}", "Error"); }
        }

        private void OnWindowSelect(object sender, TreeViewEventArgs e)
        {
            if (nodeToElement.ContainsKey(e.Node))
            {
                selectedWindow = nodeToElement[e.Node];
                if (selectedWindow == null) return;
                ShowWindowInfo(selectedWindow);
                BuildElementsList(selectedWindow); // THIS WILL SHOW ALL ELEMENTS!
            }
        }

        private void ShowWindowInfo(AutomationElement ctrl)
        {
            winInfoList.Items.Clear();
            try
            {
                winInfoList.Items.Add($"Title: {ctrl.Current.Name ?? "N/A"}");
                winInfoList.Items.Add($"Class: {ctrl.Current.ClassName ?? "N/A"}");
                winInfoList.Items.Add($"Process: {ctrl.Current.ProcessId}");
                winInfoList.Items.Add($"ControlType: {ctrl.Current.ControlType.LocalizedControlType ?? "N/A"}");
                winInfoList.Items.Add($"Visible: {!ctrl.Current.IsOffscreen}");
                winInfoList.Items.Add($"Enabled: {ctrl.Current.IsEnabled}");
                winInfoList.Items.Add($"Bounds: {ctrl.Current.BoundingRectangle}");
            }
            catch (Exception ex)
            {
                winInfoList.Items.Add($"Error: {ex.Message}");
            }
        }

        // MAIN METHOD - LOADS ALL ELEMENTS!
        private void BuildElementsList(AutomationElement root)
        {
            statusLabel.Text = "Loading ALL elements...";
            
            Task.Run(() =>
            {
                try
                {
                    // Get ALL elements using SAME method as highlighting!
                    var elements = new List<AutomationElement>();
                    elements.Add(root); // Add root first
                    
                    // THIS IS THE KEY - SAME AS HIGHLIGHTING
                    var found = root.FindAll(TreeScope.Descendants, Condition.TrueCondition);
                    foreach (AutomationElement element in found)
                    {
                        elements.Add(element);
                    }
                    
                    allElementsList = elements;
                    
                    this.Invoke((Action)(() =>
                    {
                        uiaTreeView.BeginUpdate();
                        uiaTreeView.Nodes.Clear();
                        nodeToElement.Clear();
                        
                        // Add ALL elements to list
                        foreach (var element in elements)
                        {
                            try
                            {
                                var nodeText = GetElementDescription(element);
                                var node = uiaTreeView.Nodes.Add(nodeText);
                                node.Tag = element;
                                nodeToElement[node] = element;
                            }
                            catch { }
                        }
                        
                        uiaTreeView.EndUpdate();
                        statusLabel.Text = $"SUCCESS! Loaded {elements.Count} elements!";
                    }));
                }
                catch (Exception ex)
                {
                    this.Invoke((Action)(() => statusLabel.Text = $"Error: {ex.Message}"));
                }
            });
        }

        private string GetElementDescription(AutomationElement element)
        {
            try
            {
                var name = element.Current.Name ?? "";
                var controlType = element.Current.ControlType.LocalizedControlType ?? "Unknown";
                var className = element.Current.ClassName ?? "";
                var automationId = element.Current.AutomationId ?? "";
                var bounds = element.Current.BoundingRectangle;
                
                var details = $"[{controlType}]";
                
                if (!string.IsNullOrEmpty(name))
                    details += $" '{name}'";
                    
                if (!string.IsNullOrEmpty(automationId))
                    details += $" ID:{automationId}";
                    
                if (!string.IsNullOrEmpty(className))
                    details += $" {className}";
                    
                details += $" ({bounds.X},{bounds.Y},{bounds.Width}x{bounds.Height})";
                
                return details;
            }
            catch
            {
                return "[Error reading element]";
            }
        }

        private void FilterElements(string searchText)
        {
            if (allElementsList.Count == 0) return;
            
            uiaTreeView.BeginUpdate();
            uiaTreeView.Nodes.Clear();
            nodeToElement.Clear();
            
            foreach (var element in allElementsList)
            {
                try
                {
                    var nodeText = GetElementDescription(element);
                    if (string.IsNullOrEmpty(searchText) || nodeText.ToLower().Contains(searchText.ToLower()))
                    {
                        var node = uiaTreeView.Nodes.Add(nodeText);
                        node.Tag = element;
                        nodeToElement[node] = element;
                    }
                }
                catch { }
            }
            
            uiaTreeView.EndUpdate();
            statusLabel.Text = $"Showing {uiaTreeView.Nodes.Count} of {allElementsList.Count} elements";
        }

        private void OnElementSelect(object sender, TreeViewEventArgs e)
        {
            if (nodeToElement.ContainsKey(e.Node))
            {
                selectedElement = nodeToElement[e.Node];
                if (selectedElement == null) return;
                ShowElementProperties(selectedElement);
                // Auto highlight when selected
                HighlightSelectedElement();
            }
        }

        private void ShowElementProperties(AutomationElement el)
        {
            propsList.Items.Clear();
            patternsList.Items.Clear();
            try
            {
                propsList.Items.Add($"Name: {el.Current.Name ?? "N/A"}");
                propsList.Items.Add($"ClassName: {el.Current.ClassName ?? "N/A"}");
                propsList.Items.Add($"AutomationId: {el.Current.AutomationId ?? "N/A"}");
                propsList.Items.Add($"ControlType: {el.Current.ControlType.LocalizedControlType ?? "N/A"}");
                propsList.Items.Add($"ProcessId: {el.Current.ProcessId}");
                propsList.Items.Add($"Visible: {!el.Current.IsOffscreen}");
                propsList.Items.Add($"Enabled: {el.Current.IsEnabled}");
                propsList.Items.Add($"HasKeyboardFocus: {el.Current.HasKeyboardFocus}");
                propsList.Items.Add($"Bounds: {el.Current.BoundingRectangle}");

                var supportedPatterns = el.GetSupportedPatterns();
                foreach (var pat in supportedPatterns)
                {
                    patternsList.Items.Add($"✓ {pat.ProgrammaticName.Replace("PatternIdentifiers.Pattern", "")}");
                }
            }
            catch (Exception ex)
            {
                propsList.Items.Add($"Error: {ex.Message}");
            }
        }

        private void FocusSelectedElement()
        {
            if (selectedElement == null) { MessageBox.Show("No element selected", "Error"); return; }
            try 
            { 
                selectedElement.SetFocus(); 
                statusLabel.Text = "Focused element"; 
                HighlightSelectedElement(); // Also highlight to show which was focused
            } 
            catch (Exception ex) { MessageBox.Show($"Failed to focus element: {ex.Message}", "Error"); }
        }

        private void HighlightSelectedElement()
        {
            if (selectedElement == null) return;
            try
            {
                var rect = selectedElement.Current.BoundingRectangle;
                if (rect.IsEmpty) return;
                
                var overlay = CreateBorderOverlay(rect, Color.Red, 3);
                overlay.Show();
                highlightOverlays.Add(overlay);
                
                Task.Delay(2000).ContinueWith(t =>
                {
                    this.Invoke((Action)(() =>
                    {
                        overlay.Close();
                        highlightOverlays.Remove(overlay);
                    }));
                });
                statusLabel.Text = "Highlighted element";
            }
            catch (Exception ex) { statusLabel.Text = $"Highlight failed: {ex.Message}"; }
        }

        private void HighlightAllInWindow()
        {
            if (selectedWindow == null) { MessageBox.Show("No window selected", "Error"); return; }
            
            // Clear existing highlights
            foreach (var overlay in highlightOverlays.ToList())
            {
                overlay.Close();
            }
            highlightOverlays.Clear();
            
            statusLabel.Text = "Highlighting all elements...";
            
            Task.Run(() =>
            {
                var elements = new List<AutomationElement>();
                var random = new Random();
                
                // Use SAME method as element list
                try
                {
                    var found = selectedWindow.FindAll(TreeScope.Descendants, Condition.TrueCondition);
                    foreach (AutomationElement element in found)
                    {
                        elements.Add(element);
                    }
                }
                catch { return; }
                
                int count = 0;
                this.Invoke((Action)(() =>
                {
                    foreach (var el in elements.Take(150)) // Limit for performance
                    {
                        try
                        {
                            var rect = el.Current.BoundingRectangle;
                            if (!rect.IsEmpty && rect.Width > 1 && rect.Height > 1)
                            {
                                // Random color for each element
                                var color = Color.FromArgb(
                                    random.Next(128, 255),
                                    random.Next(128, 255),
                                    random.Next(128, 255)
                                );
                                
                                var overlay = CreateBorderOverlay(rect, color, 2);
                                overlay.Show();
                                highlightOverlays.Add(overlay);
                                count++;
                            }
                        }
                        catch { }
                    }
                    
                    statusLabel.Text = $"Highlighted {count} elements! (Total found: {elements.Count})";
                }));
                
                // Keep highlights for 5 seconds
                Thread.Sleep(5000);
                
                this.Invoke((Action)(() =>
                {
                    foreach (var overlay in highlightOverlays.ToList())
                    {
                        overlay.Close();
                    }
                    highlightOverlays.Clear();
                    statusLabel.Text = "Highlights cleared";
                }));
            });
        }

        private Form CreateBorderOverlay(System.Windows.Rect rect, Color color, int thickness)
        {
            int actualWidth = Math.Max(1, (int)rect.Width);
            int actualHeight = Math.Max(1, (int)rect.Height);
            int actualLeft = (int)rect.Left;
            int actualTop = (int)rect.Top;
            
            var overlay = new Form
            {
                FormBorderStyle = FormBorderStyle.None,
                StartPosition = FormStartPosition.Manual,
                Location = new Point(actualLeft - thickness, actualTop - thickness),
                Size = new Size(actualWidth + thickness * 2, actualHeight + thickness * 2),
                TopMost = true,
                ShowInTaskbar = false,
                BackColor = Color.Magenta,
                TransparencyKey = Color.Magenta,
                AllowTransparency = true
            };
            
            overlay.Paint += (sender, e) =>
            {
                using (var pen = new Pen(color, thickness))
                {
                    e.Graphics.DrawRectangle(pen, thickness / 2, thickness / 2, 
                        actualWidth + thickness, actualHeight + thickness);
                }
            };
            
            return overlay;
        }

        private void ToggleSpyMode(object sender, EventArgs e)
        {
            spyMode = spyCheck.Checked;
            if (spyMode)
            {
                statusLabel.Text = "Spy Mode ON - hover over elements";
                spyTimer.Start();
            }
            else
            {
                statusLabel.Text = "Spy Mode OFF";
                spyTimer.Stop();
            }
        }

        private void SpyTimerTick(object sender, EventArgs e)
        {
            try
            {
                Point cursor = Cursor.Position;
                var el = AutomationElement.FromPoint(new System.Windows.Point(cursor.X, cursor.Y));
                if (el != null)
                {
                    statusLabel.Text = $"Spy: {el.Current.Name ?? "(No name)"}";
                    selectedElement = el;
                    ShowElementProperties(el);
                }
            }
            catch { }
        }

        private void AddToMacro()
        {
            if (selectedElement == null) { MessageBox.Show("No element selected", "Error"); return; }
            
            string action = actionCombo.Text;
            var el = selectedElement;
            
            // Generate finding code with proper escaping
            string finding = "";
            string comment = "";
            
            if (!string.IsNullOrEmpty(el.Current.AutomationId))
            {
                var escapedId = el.Current.AutomationId.Replace("\"", "\\\"").Replace("\\", "\\\\");
                finding = $"var element = root.FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.AutomationIdProperty, \"{escapedId}\"));";
                comment = $"// Finding by AutomationId: {el.Current.AutomationId}";
            }
            else if (!string.IsNullOrEmpty(el.Current.Name))
            {
                var escapedName = el.Current.Name.Replace("\"", "\\\"").Replace("\\", "\\\\");
                finding = $"var element = root.FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.NameProperty, \"{escapedName}\"));";
                comment = $"// Finding by Name: {el.Current.Name}";
            }
            else if (!string.IsNullOrEmpty(el.Current.ClassName))
            {
                var escapedClass = el.Current.ClassName.Replace("\"", "\\\"").Replace("\\", "\\\\");
                finding = $"var element = root.FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.ClassNameProperty, \"{escapedClass}\"));";
                comment = $"// Finding by ClassName: {el.Current.ClassName}";
            }
            else
            {
                finding = "// TODO: No reliable property found for this element";
                comment = $"// Element: {el.Current.ControlType.LocalizedControlType}";
            }

            // Generate action code that matches what ExecuteMacroCode expects
            string actCode = action switch
            {
                "Click" => "var pattern = (InvokePattern)element.GetCurrentPattern(InvokePattern.Pattern);\npattern.Invoke();",
                "SetFocus" => "element.SetFocus();",
                "SetValue" => "var pattern = (ValuePattern)element.GetCurrentPattern(ValuePattern.Pattern);\npattern.SetValue(\"Enter your text here\");",
                "SendKeys" => "element.SetFocus();\nSendKeys.SendWait(\"Enter your keys here\");",
                "Toggle" => "var pattern = (TogglePattern)element.GetCurrentPattern(TogglePattern.Pattern);\npattern.Toggle();",
                "Select" => "var pattern = (SelectionItemPattern)element.GetCurrentPattern(SelectionItemPattern.Pattern);\npattern.Select();",
                "GetText" => "var text = element.Current.Name;\nConsole.WriteLine($\"Text: {text}\");",
                "Highlight" => "// Custom highlight code would go here",
                _ => $"// {action} - not implemented"
            };

            // Check if element supports the required pattern
            string patternCheck = "";
            var supportedPatterns = el.GetSupportedPatterns().Select(p => p.ProgrammaticName).ToList();
            
            switch (action)
            {
                case "Click":
                    if (!supportedPatterns.Any(p => p.Contains("Invoke")))
                        patternCheck = "// WARNING: This element may not support InvokePattern (Click)";
                    break;
                case "SetValue":
                    if (!supportedPatterns.Any(p => p.Contains("Value")))
                        patternCheck = "// WARNING: This element may not support ValuePattern (SetValue)";
                    break;
                case "Toggle":
                    if (!supportedPatterns.Any(p => p.Contains("Toggle")))
                        patternCheck = "// WARNING: This element may not support TogglePattern (Toggle)";
                    break;
                case "Select":
                    if (!supportedPatterns.Any(p => p.Contains("SelectionItem")))
                        patternCheck = "// WARNING: This element may not support SelectionItemPattern (Select)";
                    break;
            }

            string code = $@"
{comment}
{patternCheck}
{finding}
if (element != null)
{{
    {actCode}
    Thread.Sleep(300);
}}
else
{{
    throw new Exception(\"Element not found\");
}}
";
            macroText.AppendText(code + Environment.NewLine);
            statusLabel.Text = $"Added {action} to macro ({el.Current.ControlType.LocalizedControlType})";
            HighlightSelectedElement(); // Show which element was added
        }

        private async void RunMacro()
        {
            // Execute the macro text line-by-line using UIA patterns
            var code = macroText.Text;
            statusLabel.Text = "Running macro...";
            runMacroBtn.Enabled = false;
            try
            {
                await Task.Run(() => ExecuteMacroCode(code));
                MessageBox.Show("Macro executed successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                statusLabel.Text = "Macro finished";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Macro failed: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                statusLabel.Text = "Macro failed";
            }
            finally
            {
                runMacroBtn.Enabled = true;
            }
        }

        private AutomationElement lastFoundElement = null;

        private void ExecuteMacroCode(string macroCode)
        {
            var lines = macroCode.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
            var root = AutomationElement.RootElement;

            foreach (var line in lines.Select(l => l.Trim()))
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                if (line.StartsWith("//") || line.StartsWith("using ")) continue;

                // Find element lines
                if (line.Contains("FindFirst") && line.Contains("PropertyCondition"))
                {
                    PropertyCondition cond = null;
                    if (line.Contains("AutomationIdProperty"))
                    {
                        var val = ExtractQuotedValue(line);
                        cond = new PropertyCondition(AutomationElement.AutomationIdProperty, val);
                    }
                    else if (line.Contains("NameProperty"))
                    {
                        var val = ExtractQuotedValue(line);
                        cond = new PropertyCondition(AutomationElement.NameProperty, val);
                    }
                    else if (line.Contains("ClassNameProperty"))
                    {
                        var val = ExtractQuotedValue(line);
                        cond = new PropertyCondition(AutomationElement.ClassNameProperty, val);
                    }

                    if (cond != null)
                    {
                        lastFoundElement = root.FindFirst(TreeScope.Descendants, cond);
                        if (lastFoundElement == null)
                            throw new Exception($"Element not found for condition: {line}");
                        Thread.Sleep(100);
                        continue;
                    }
                }

                // Action lines
                if (line.Contains("SetFocus"))
                {
                    EnsureTarget();
                    lastFoundElement.SetFocus();
                    Thread.Sleep(200);
                    continue;
                }

                if (line.Contains("InvokePattern") && line.Contains("Invoke"))
                {
                    EnsureTarget();
                    (lastFoundElement.GetCurrentPattern(InvokePattern.Pattern) as InvokePattern)?.Invoke();
                    Thread.Sleep(300);
                    continue;
                }

                if (line.Contains("ValuePattern") && line.Contains("SetValue"))
                {
                    EnsureTarget();
                    var value = ExtractQuotedValue(line);
                    (lastFoundElement.GetCurrentPattern(ValuePattern.Pattern) as ValuePattern)?.SetValue(value);
                    Thread.Sleep(300);
                    continue;
                }

                if (line.Contains("TogglePattern") && line.Contains("Toggle"))
                {
                    EnsureTarget();
                    (lastFoundElement.GetCurrentPattern(TogglePattern.Pattern) as TogglePattern)?.Toggle();
                    Thread.Sleep(300);
                    continue;
                }

                if (line.Contains("SelectionItemPattern") && line.Contains("Select"))
                {
                    EnsureTarget();
                    (lastFoundElement.GetCurrentPattern(SelectionItemPattern.Pattern) as SelectionItemPattern)?.Select();
                    Thread.Sleep(300);
                    continue;
                }

                if (line.Contains("ExpandCollapsePattern") && (line.Contains("Expand") || line.Contains("Collapse")))
                {
                    EnsureTarget();
                    var p = (lastFoundElement.GetCurrentPattern(ExpandCollapsePattern.Pattern) as ExpandCollapsePattern);
                    if (line.Contains("Expand")) p?.Expand(); else p?.Collapse();
                    Thread.Sleep(300);
                    continue;
                }

                if (line.Contains("SendKeys"))
                {
                    EnsureTarget();
                    lastFoundElement.SetFocus();
                    Thread.Sleep(100);
                    var keys = ExtractQuotedValue(line);
                    SendKeys.SendWait(keys);
                    Thread.Sleep(300);
                    continue;
                }
            }
        }

        private void EnsureTarget()
        {
            if (lastFoundElement == null)
                throw new Exception("No element selected/found to act on. Add a FindFirst line before actions.");
        }

        private string ExtractQuotedValue(string line)
        {
            var first = line.IndexOf('"');
            if (first < 0) return string.Empty;
            var second = line.IndexOf('"', first + 1);
            if (second <= first) return string.Empty;
            return line.Substring(first + 1, second - first - 1);
        }

        private void CopyMacro()
        {
            Clipboard.SetText(macroText.Text);
            MessageBox.Show("Macro copied to clipboard");
        }

        private void ClearMacro()
        {
            macroText.Text = @"// UI Automation Macro - Ready to Execute!
// This macro can be run directly from the 'Run Script' button

var root = AutomationElement.RootElement;

// Example usage:
// 1. Select elements from the list
// 2. Choose actions (Click, SetFocus, SetValue, etc.)
// 3. Click 'Add Element' to generate code
// 4. Click 'Run Script' to execute!

// Your automation steps will be added below:
";
            statusLabel.Text = "Macro cleared - ready for automation!";
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            spyTimer?.Dispose();
            foreach (var overlay in highlightOverlays.ToList())
            {
                overlay.Close();
            }
            base.OnFormClosed(e);
        }
    }

    // Program entry point
    public class Program
    {
        [STAThread]
        public static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new UIAInspectorForm());
        }
    }
}