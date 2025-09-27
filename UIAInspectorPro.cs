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
        private Button refreshBtn, deepScanBtn, focusWinBtn, focusElBtn, highlightElBtn, highlightAllBtn, addMacroBtn, runMacroBtn, copyMacroBtn, clearMacroBtn, mapBrowserBtn, loadFullTreeBtn, cancelLoadBtn, rebuildTreeBtn;
        private NumericUpDown maxDepthSelector;

        public UIAInspectorForm()
        {
            this.Text = "C# UIA Inspector PRO";
            this.Size = new Size(1400, 800);
            this.FormBorderStyle = FormBorderStyle.Sizable;
            this.StartPosition = FormStartPosition.CenterScreen;

            InitializeLayout();
            spyTimer = new System.Windows.Forms.Timer();
            spyTimer.Interval = 400;
            spyTimer.Tick += SpyTimerTick;
            ClearMacro(); // Initial macro template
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
            mainLayout.Controls.Add(new Label { Text = "Windows and Controls", Font = new Font("Arial", 11, FontStyle.Bold), Dock = DockStyle.Fill }, 0, 0);

            winTreeView = new TreeView { Dock = DockStyle.Fill };
            mainLayout.Controls.Add(winTreeView, 0, 1);
            winTreeView.AfterSelect += OnWindowSelect;

            FlowLayoutPanel winButtons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight };
            refreshBtn = new Button { Text = "🔄 Refresh", BackColor = Color.FromArgb(76, 175, 80), ForeColor = Color.White, AutoSize = true };
            refreshBtn.Click += (s, e) => RefreshWindows();
            deepScanBtn = new Button { Text = "🔍 Deep Scan", BackColor = Color.FromArgb(33, 150, 243), ForeColor = Color.White, AutoSize = true };
            deepScanBtn.Click += (s, e) => DeepScanWindows();
            focusWinBtn = new Button { Text = "🎯 Focus Window", AutoSize = true };
            focusWinBtn.Click += (s, e) => FocusSelectedWindow();
            visibleOnlyCheck = new CheckBox { Text = "Visible Only", Checked = true, AutoSize = true };
            visibleOnlyCheck.CheckedChanged += (s, e) => RefreshWindows();
            winButtons.Controls.Add(refreshBtn);
            winButtons.Controls.Add(deepScanBtn);
            winButtons.Controls.Add(focusWinBtn);
            winButtons.Controls.Add(visibleOnlyCheck);
            mainLayout.Controls.Add(winButtons, 0, 2);

            // Column 1: Info
            mainLayout.Controls.Add(new Label { Text = "Info & Patterns", Font = new Font("Arial", 11, FontStyle.Bold), Dock = DockStyle.Fill }, 1, 0);

            TabControl infoTabs = new TabControl { Dock = DockStyle.Fill };
            TabPage basicTab = new TabPage("Basic Info");
            winInfoList = new ListBox { Dock = DockStyle.Fill, Font = new Font("Consolas", 9) };
            basicTab.Controls.Add(winInfoList);

            TabPage propsTab = new TabPage("Properties");
            propsList = new ListBox { Dock = DockStyle.Fill, Font = new Font("Consolas", 9) };
            propsTab.Controls.Add(propsList);

            TabPage patternsTab = new TabPage("Patterns");
            patternsList = new ListBox { Dock = DockStyle.Fill, Font = new Font("Consolas", 9) };
            patternsTab.Controls.Add(patternsList);

            infoTabs.TabPages.Add(basicTab);
            infoTabs.TabPages.Add(propsTab);
            infoTabs.TabPages.Add(patternsTab);
            mainLayout.Controls.Add(infoTabs, 1, 1);
            mainLayout.SetRowSpan(infoTabs, 2); // Span to buttons row for more space

            // Column 2: UIA Tree
            mainLayout.Controls.Add(new Label { Text = "UIA Element Tree", Font = new Font("Arial", 11, FontStyle.Bold), Dock = DockStyle.Fill }, 2, 0);

            uiaTreeView = new TreeView { Dock = DockStyle.Fill };
            mainLayout.Controls.Add(uiaTreeView, 2, 1);
            uiaTreeView.AfterSelect += OnElementSelect;
            uiaTreeView.NodeMouseDoubleClick += OnTreeExpand;

            FlowLayoutPanel treeButtons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, AutoScroll = true };
            focusElBtn = new Button { Text = "🎯 Focus", AutoSize = true };
            focusElBtn.Click += (s, e) => FocusSelectedElement();
            highlightElBtn = new Button { Text = "✨ Highlight", BackColor = Color.FromArgb(255, 152, 0), ForeColor = Color.White, AutoSize = true };
            highlightElBtn.Click += (s, e) => HighlightSelectedElement();
            highlightAllBtn = new Button { Text = "✨ All", BackColor = Color.FromArgb(156, 39, 176), ForeColor = Color.White, AutoSize = true };
            highlightAllBtn.Click += (s, e) => HighlightAllInWindow();
            loadFullTreeBtn = new Button { Text = "📊 Load Full", BackColor = Color.FromArgb(0, 123, 255), ForeColor = Color.White, AutoSize = true };
            loadFullTreeBtn.Click += (s, e) => LoadFullTree();
            rebuildTreeBtn = new Button { Text = "🔄 Rebuild Tree", BackColor = Color.FromArgb(40, 167, 69), ForeColor = Color.White, AutoSize = true };
            rebuildTreeBtn.Click += (s, e) => RebuildCompleteTree();
            cancelLoadBtn = new Button { Text = "⏹ Cancel", BackColor = Color.FromArgb(220, 53, 69), ForeColor = Color.White, AutoSize = true, Enabled = false };
            cancelLoadBtn.Click += (s, e) => CancelTreeLoad();
            Label depthLabel = new Label { Text = "Depth:", AutoSize = true };
            maxDepthSelector = new NumericUpDown { Minimum = 1, Maximum = 20, Value = 4, Width = 50 };
            spyCheck = new CheckBox { Text = "🕵 Spy", AutoSize = true };
            spyCheck.CheckedChanged += ToggleSpyMode;
            
            treeButtons.Controls.Add(focusElBtn);
            treeButtons.Controls.Add(highlightElBtn);
            treeButtons.Controls.Add(highlightAllBtn);
            treeButtons.Controls.Add(loadFullTreeBtn);
            treeButtons.Controls.Add(rebuildTreeBtn);
            treeButtons.Controls.Add(cancelLoadBtn);
            treeButtons.Controls.Add(depthLabel);
            treeButtons.Controls.Add(maxDepthSelector);
            treeButtons.Controls.Add(spyCheck);
            mainLayout.Controls.Add(treeButtons, 2, 2);

            // Column 3: Macro
            mainLayout.Controls.Add(new Label { Text = "Macro Creator", Font = new Font("Arial", 11, FontStyle.Bold), Dock = DockStyle.Fill }, 3, 0);

            Panel macroPanel = new Panel { Dock = DockStyle.Fill };
            
            FlowLayoutPanel macroTop = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 30, FlowDirection = FlowDirection.LeftToRight };
            Label actionLabel = new Label { Text = "Action:", AutoSize = true };
            actionCombo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 100 };
            actionCombo.Items.AddRange(new string[] { "Click", "DoubleClick", "RightClick", "SetFocus", "SetValue", "SendKeys", "Invoke", "Toggle", "Select", "GetText", "Highlight" });
            actionCombo.SelectedIndex = 0;
            addMacroBtn = new Button { Text = "Add Element", BackColor = Color.FromArgb(76, 175, 80), ForeColor = Color.White, AutoSize = true };
            addMacroBtn.Click += (s, e) => AddToMacro();
            macroTop.Controls.Add(actionLabel);
            macroTop.Controls.Add(actionCombo);
            macroTop.Controls.Add(addMacroBtn);

            macroText = new TextBox { Multiline = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill, Font = new Font("Consolas", 10) };
            
            FlowLayoutPanel macroButtons = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 60, FlowDirection = FlowDirection.LeftToRight, AutoScroll = true };
            runMacroBtn = new Button { Text = "▶ Run Script", BackColor = Color.FromArgb(40, 167, 69), ForeColor = Color.White, AutoSize = true, Font = new Font("Arial", 9, FontStyle.Bold) };
            runMacroBtn.Click += (s, e) => RunMacro();
            Button testElementBtn = new Button { Text = "🧪 Test Element", BackColor = Color.FromArgb(33, 150, 243), ForeColor = Color.White, AutoSize = true };
            testElementBtn.Click += (s, e) => TestSelectedElement();
            copyMacroBtn = new Button { Text = "📋 Copy", AutoSize = true };
            copyMacroBtn.Click += (s, e) => CopyMacro();
            clearMacroBtn = new Button { Text = "🗑 Clear", BackColor = Color.FromArgb(244, 67, 54), ForeColor = Color.White, AutoSize = true };
            clearMacroBtn.Click += (s, e) => ClearMacro();
            mapBrowserBtn = new Button { Text = "🌐 Map Browsers", AutoSize = true };
            mapBrowserBtn.Click += (s, e) => MapBrowsersToJson();
            macroButtons.Controls.Add(runMacroBtn);
            macroButtons.Controls.Add(testElementBtn);
            macroButtons.Controls.Add(copyMacroBtn);
            macroButtons.Controls.Add(clearMacroBtn);
            macroButtons.Controls.Add(mapBrowserBtn);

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

        // ---------------- Window Enumeration ----------------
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
                        catch
                        {
                            // Skip elements that throw exceptions
                            continue;
                        }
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
                            catch
                            {
                                // Skip if can't add node
                                continue;
                            }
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

        private void DeepScanWindows()
        {
            visibleOnlyCheck.Checked = false;
            RefreshWindows();
        }

        private void FocusSelectedWindow()
        {
            if (selectedWindow == null) { MessageBox.Show("No window selected", "Error"); return; }
            try { selectedWindow.SetFocus(); statusLabel.Text = "Focused window"; } catch (Exception ex) { MessageBox.Show($"Failed to focus window: {ex.Message}", "Error"); }
        }

        private void OnWindowSelect(object sender, TreeViewEventArgs e)
        {
            if (nodeToElement.ContainsKey(e.Node))
            {
                selectedWindow = nodeToElement[e.Node];
                if (selectedWindow == null) return;
                ShowWindowInfo(selectedWindow);
                BuildRootTree(selectedWindow);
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

        // ---------------- UIA Tree ----------------
        private CancellationTokenSource treeLoadCancellation;
        private readonly object treeLock = new object();
        
        private void BuildRootTree(AutomationElement root)
        {
            // Cancel any existing tree load operation
            treeLoadCancellation?.Cancel();
            treeLoadCancellation = new CancellationTokenSource();
            var token = treeLoadCancellation.Token;
            
            uiaTreeView.BeginUpdate();
            uiaTreeView.Nodes.Clear();
            nodeToElement.Clear();
            
            var rootNode = uiaTreeView.Nodes.Add(GetNodeText(root));
            rootNode.Tag = root;
            nodeToElement[rootNode] = root;
            
            statusLabel.Text = "Building complete element tree...";
            
            // Use the SAME method as highlight to build the complete tree
            Task.Run(() => BuildCompleteTree(rootNode, root, token));
        }
        
        private void BuildCompleteTree(TreeNode rootNode, AutomationElement rootElement, CancellationToken token)
        {
            try
            {
                // Get ALL elements using the same FindAll method as highlighting
                var allElements = new List<AutomationElement>();
                try
                {
                    var found = rootElement.FindAll(TreeScope.Descendants, Condition.TrueCondition);
                    foreach (AutomationElement element in found)
                    {
                        allElements.Add(element);
                    }
                }
                catch
                {
                    // Fallback to tree walking if FindAll fails
                    UIA.WalkTree(rootElement, el => allElements.Add(el), maxDepth: 10);
                }
                
                // Build a hierarchical tree structure
                var elementMap = new Dictionary<AutomationElement, TreeNode>();
                elementMap[rootElement] = rootNode;
                
                this.Invoke((Action)(() =>
                {
                    uiaTreeView.BeginUpdate();
                    
                    foreach (var element in allElements)
                    {
                        if (token.IsCancellationRequested) break;
                        
                        try
                        {
                            // Find the parent of this element
                            TreeNode parentNode = rootNode;
                            AutomationElement parentElement = FindParentInList(element, allElements);
                            
                            if (parentElement != null && elementMap.ContainsKey(parentElement))
                            {
                                parentNode = elementMap[parentElement];
                            }
                            
                            // Create node for this element
                            var node = parentNode.Nodes.Add(GetNodeText(element));
                            node.Tag = element;
                            lock (treeLock)
                            {
                                nodeToElement[node] = element;
                            }
                            elementMap[element] = node;
                        }
                        catch { }
                    }
                    
                    uiaTreeView.EndUpdate();
                    rootNode.ExpandAll();
                    statusLabel.Text = $"Tree loaded with {allElements.Count} elements";
                }));
            }
            catch (Exception ex)
            {
                this.Invoke((Action)(() => statusLabel.Text = $"Error building tree: {ex.Message}"));
            }
        }
        
        private AutomationElement FindParentInList(AutomationElement element, List<AutomationElement> allElements)
        {
            try
            {
                var walker = TreeWalker.RawViewWalker;
                var parent = walker.GetParent(element);
                return allElements.FirstOrDefault(el => el.Equals(parent));
            }
            catch
            {
                return null;
            }
        }
        
        private string GetNodeText(AutomationElement element)
        {
            try
            {
                var name = element.Current.Name;
                var controlType = element.Current.ControlType.LocalizedControlType;
                var className = element.Current.ClassName;
                
                if (!string.IsNullOrEmpty(name))
                    return $"{name} [{controlType}]";
                else if (!string.IsNullOrEmpty(className))
                    return $"({className}) [{controlType}]";
                else
                    return $"[{controlType}]";
            }
            catch
            {
                return "(unknown)";
            }
        }
        
        private void LoadChildrenImmediate(TreeNode parentNode, AutomationElement parentElement, int depth, CancellationToken token)
        {
            if (token.IsCancellationRequested) return;
            
            try
            {
                // First try FindAll for complete discovery
                var allChildren = new List<AutomationElement>();
                try
                {
                    var found = parentElement.FindAll(TreeScope.Children, Condition.TrueCondition);
                    foreach (AutomationElement child in found)
                    {
                        allChildren.Add(child);
                    }
                }
                catch
                {
                    // Fallback to GetChildrenCached if FindAll fails
                    allChildren = UIA.GetChildrenCached(parentElement);
                }
                
                foreach (var child in allChildren)
                {
                    if (token.IsCancellationRequested) break;
                    
                    try
                    {
                        var childNode = parentNode.Nodes.Add(GetNodeText(child));
                        childNode.Tag = child;
                        nodeToElement[childNode] = child;
                        
                        // Always check for children
                        bool hasChildren = false;
                        try
                        {
                            var testChildren = child.FindAll(TreeScope.Children, Condition.TrueCondition);
                            hasChildren = testChildren.Count > 0;
                        }
                        catch
                        {
                            hasChildren = UIA.HasChildren(child);
                        }
                        
                        if (depth < 2 && hasChildren)
                        {
                            // For first two levels, load immediately
                            LoadChildrenImmediate(childNode, child, depth + 1, token);
                        }
                        else if (hasChildren)
                        {
                            // Add placeholder for lazy loading
                            childNode.Nodes.Add("(loading...)");
                        }
                    }
                    catch { }
                }
            }
            catch { }
        }
        
        private async Task LoadTreeAsync(TreeNode rootNode, AutomationElement rootElement, int startDepth, int maxDepth, CancellationToken token)
        {
            var nodesToProcess = new Queue<(TreeNode node, AutomationElement element, int depth)>();
            nodesToProcess.Enqueue((rootNode, rootElement, 1));
            
            int processedCount = 0;
            
            while (nodesToProcess.Count > 0 && !token.IsCancellationRequested)
            {
                var (parentNode, parentElement, depth) = nodesToProcess.Dequeue();
                
                if (depth > maxDepth) continue;
                
                try
                {
                    var children = await Task.Run(() => UIA.GetChildrenCached(parentElement), token);
                    
                    if (children.Count > 0)
                    {
                        await Task.Run(() =>
                        {
                            this.Invoke((Action)(() =>
                            {
                                if (!token.IsCancellationRequested && parentNode.Nodes.Count == 1 && parentNode.Nodes[0].Text == "(loading...)")
                                {
                                    parentNode.Nodes.Clear();
                                }
                                
                                foreach (var child in children)
                                {
                                    if (token.IsCancellationRequested) break;
                                    
                                    try
                                    {
                                        // Check if node already exists
                                        bool exists = false;
                                        foreach (TreeNode existingNode in parentNode.Nodes)
                                        {
                                            if (nodeToElement.ContainsKey(existingNode) && nodeToElement[existingNode] == child)
                                            {
                                                exists = true;
                                                break;
                                            }
                                        }
                                        
                                        if (!exists)
                                        {
                                            var childNode = parentNode.Nodes.Add(GetNodeText(child));
                                            childNode.Tag = child;
                                            lock (treeLock)
                                            {
                                                nodeToElement[childNode] = child;
                                            }
                                            
                                            if (depth < maxDepth && UIA.HasChildren(child))
                                            {
                                                nodesToProcess.Enqueue((childNode, child, depth + 1));
                                                childNode.Nodes.Add("(loading...)");
                                            }
                                        }
                                    }
                                    catch { }
                                }
                                
                                processedCount++;
                                if (processedCount % 10 == 0)
                                {
                                    statusLabel.Text = $"Loaded {processedCount} element groups...";
                                }
                            }));
                        }, token);
                    }
                }
                catch { }
                
                // Small delay to prevent UI freezing
                await Task.Delay(10, token);
            }
            
            if (!token.IsCancellationRequested)
            {
                this.Invoke((Action)(() => statusLabel.Text = $"Tree loaded ({nodeToElement.Count} elements)"));
            }
        }

        private void OnTreeExpand(object sender, TreeNodeMouseClickEventArgs e)
        {
            if (e.Node.Nodes.Count != 1 || e.Node.Nodes[0].Text != "(loading...)") return;
            
            e.Node.Nodes.Clear();
            if (!nodeToElement.ContainsKey(e.Node)) return;
            
            var el = nodeToElement[e.Node];
            if (el == null) return;
            
            statusLabel.Text = "Loading children...";
            
            // Use cached loading for better performance
            Task.Run(() =>
            {
                var children = UIA.GetChildrenCached(el);
                this.Invoke((Action)(() =>
                {
                    uiaTreeView.BeginUpdate();
                    foreach (var child in children)
                    {
                        try
                        {
                            var childNode = e.Node.Nodes.Add(GetNodeText(child));
                            childNode.Tag = child;
                            lock (treeLock)
                            {
                                nodeToElement[childNode] = child;
                            }
                            if (UIA.HasChildren(child))
                            {
                                childNode.Nodes.Add("(loading...)");
                            }
                        }
                        catch { }
                    }
                    uiaTreeView.EndUpdate();
                    e.Node.Expand();
                    statusLabel.Text = $"Loaded {children.Count} children";
                }));
            });
        }

        private void OnElementSelect(object sender, TreeViewEventArgs e)
        {
            if (nodeToElement.ContainsKey(e.Node))
            {
                selectedElement = nodeToElement[e.Node];
                if (selectedElement == null) return;
                ShowElementProperties(selectedElement);
                
                // Auto-highlight the selected element
                if (ModifierKeys != Keys.Control) // Hold Ctrl to skip auto-highlight
                {
                    HighlightSelectedElement();
                }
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
            
            Task.Run(() =>
            {
                try 
                { 
                    selectedElement.SetFocus(); 
                    
                    // Also scroll into view if possible
                    try
                    {
                        var scrollPattern = selectedElement.GetCurrentPattern(ScrollItemPattern.Pattern) as ScrollItemPattern;
                        scrollPattern?.ScrollIntoView();
                    }
                    catch { }
                    
                    this.Invoke((Action)(() => 
                    {
                        statusLabel.Text = "Focused element";
                        // Also highlight it to show which one was focused
                        HighlightSelectedElement();
                    }));
                } 
                catch (Exception ex) 
                { 
                    this.Invoke((Action)(() => MessageBox.Show($"Failed to focus element: {ex.Message}", "Error")));
                }
            });
        }

        private void HighlightSelectedElement()
        {
            if (selectedElement == null) { MessageBox.Show("No element selected", "Error"); return; }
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
            catch (Exception ex) { MessageBox.Show($"Failed to highlight: {ex.Message}", "Error"); }
        }
        
        private Form CreateBorderOverlay(System.Windows.Rect rect, Color color, int thickness)
        {
            // Fix the dimensions - ensure we're using the actual element size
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
                    // Draw rectangle that properly fits the actual element bounds
                    e.Graphics.DrawRectangle(pen, thickness / 2, thickness / 2, 
                        actualWidth + thickness, actualHeight + thickness);
                }
            };
            
            return overlay;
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
            
            statusLabel.Text = "Finding all elements...";
            
            Task.Run(() =>
            {
                var elements = new List<AutomationElement>();
                var random = new Random();
                
                // Get ALL elements using FindAll - much more reliable than tree walking
                try
                {
                    var allElements = selectedWindow.FindAll(TreeScope.Descendants, Condition.TrueCondition);
                    foreach (AutomationElement element in allElements)
                    {
                        elements.Add(element);
                    }
                }
                catch
                {
                    // Fallback to tree walking if FindAll fails
                    UIA.WalkTree(selectedWindow, el => elements.Add(el), maxDepth: 10);
                }
                
                int count = 0;
                this.Invoke((Action)(() =>
                {
                    foreach (var el in elements.Take(200)) // Limit to 200 for performance
                    {
                        try
                        {
                            var rect = el.Current.BoundingRectangle;
                            if (!rect.IsEmpty && rect.Width > 1 && rect.Height > 1)
                            {
                                // Generate random color for each element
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
                    
                    statusLabel.Text = $"Highlighted {count} elements (found {elements.Count} total)";
                }));
                
                // Keep highlights visible for longer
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

        private void ToggleSpyMode(object sender, EventArgs e)
        {
            spyMode = spyCheck.Checked;
            if (spyMode)
            {
                statusLabel.Text = "Spy Mode ON - hover controls to capture";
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

        // ---------------- Macro ----------------
        private void AddToMacro()
        {
            if (selectedElement == null) { MessageBox.Show("No element selected", "Error"); return; }
            string action = actionCombo.Text;
            var el = selectedElement;
            
            // Build a more reliable finding strategy
            string finding = "";
            string elementInfo = "";
            
            if (!string.IsNullOrEmpty(el.Current.AutomationId))
            {
                finding = $"var element = root.FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.AutomationIdProperty, \"{el.Current.AutomationId}\"));";
                elementInfo = $"// Finding by AutomationId: {el.Current.AutomationId}";
            }
            else if (!string.IsNullOrEmpty(el.Current.Name))
            {
                var escapedName = el.Current.Name.Replace("\"", "\\\"");
                finding = $"var element = root.FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.NameProperty, \"{escapedName}\"));";
                elementInfo = $"// Finding by Name: {el.Current.Name}";
            }
            else if (!string.IsNullOrEmpty(el.Current.ClassName))
            {
                finding = $"var element = root.FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.ClassNameProperty, \"{el.Current.ClassName}\"));";
                elementInfo = $"// Finding by ClassName: {el.Current.ClassName}";
            }
            else
            {
                finding = "var element = // TODO: Refine search criteria;";
                elementInfo = $"// Control Type: {el.Current.ControlType.LocalizedControlType}";
            }

            string actCode = action switch
            {
                "Click" => "var pattern = (InvokePattern)element.GetCurrentPattern(InvokePattern.Pattern);\n    pattern.Invoke();",
                "DoubleClick" => "// DoubleClick not direct; use mouse simulation",
                "RightClick" => "// RightClick via mouse",
                "SetFocus" => "element.SetFocus();",
                "SetValue" => "var pattern = (ValuePattern)element.GetCurrentPattern(ValuePattern.Pattern);\n    pattern.SetValue(\"Your value here\");",
                "SendKeys" => "element.SetFocus();\n    Thread.Sleep(100);\n    System.Windows.Forms.SendKeys.SendWait(\"Your text here\");",
                "Invoke" => "var pattern = (InvokePattern)element.GetCurrentPattern(InvokePattern.Pattern);\n    pattern.Invoke();",
                "Toggle" => "var pattern = (TogglePattern)element.GetCurrentPattern(TogglePattern.Pattern);\n    pattern.Toggle();",
                "Select" => "var pattern = (SelectionItemPattern)element.GetCurrentPattern(SelectionItemPattern.Pattern);\n    pattern.Select();",
                "GetText" => "var text = element.Current.Name;\n    Console.WriteLine($\"Element text: {text}\");",
                "Highlight" => "// Highlight element (custom implementation needed)",
                _ => $"// {action} - not implemented;"
            };

            string code = 
$@"{elementInfo}
{finding}
if (element != null)
{{
    {actCode}
    Thread.Sleep(300);
}}
else
{{
    throw new Exception(""Element not found"");
}}
";
            macroText.AppendText(code + Environment.NewLine);
            statusLabel.Text = $"Added {action} to macro for {el.Current.Name ?? el.Current.ControlType.LocalizedControlType}";
            
            // Auto-highlight the element that was added
            HighlightSelectedElement();
        }

        private async void RunMacro()
        {
            statusLabel.Text = "Executing macro...";
            string code = macroText.Text;
            
            // Parse and execute the macro code
            await Task.Run(() =>
            {
                try
                {
                    ExecuteMacroCode(code);
                    this.Invoke((Action)(() => 
                    {
                        MessageBox.Show("Macro executed successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        statusLabel.Text = "Macro execution completed";
                    }));
                }
                catch (Exception ex)
                {
                    this.Invoke((Action)(() => 
                    {
                        MessageBox.Show($"Error executing macro: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        statusLabel.Text = "Macro execution failed";
                    }));
                }
            });
        }
        
        private void ExecuteMacroCode(string macroCode)
        {
            // Parse the macro code and execute UIA commands
            var lines = macroCode.Split(new[] { Environment.NewLine }, StringSplitOptions.RemoveEmptyEntries);
            AutomationElement root = AutomationElement.RootElement;
            
            foreach (var line in lines)
            {
                var trimmedLine = line.Trim();
                
                // Skip comments and empty lines
                if (string.IsNullOrWhiteSpace(trimmedLine) || trimmedLine.StartsWith("//") || trimmedLine.StartsWith("using"))
                    continue;
                    
                // Parse FindFirst commands
                if (trimmedLine.Contains("FindFirst") && trimmedLine.Contains("PropertyCondition"))
                {
                    ExecuteFindAndAction(trimmedLine, root);
                }
                // Parse element actions
                else if (trimmedLine.Contains("element") && trimmedLine.Contains("("))
                {
                    ExecuteElementAction(trimmedLine);
                }
            }
        }
        
        private AutomationElement lastFoundElement = null;
        
        private void ExecuteFindAndAction(string line, AutomationElement root)
        {
            try
            {
                // Extract property type and value
                PropertyCondition condition = null;
                
                if (line.Contains("AutomationIdProperty"))
                {
                    var value = ExtractQuotedValue(line);
                    condition = new PropertyCondition(AutomationElement.AutomationIdProperty, value);
                }
                else if (line.Contains("NameProperty"))
                {
                    var value = ExtractQuotedValue(line);
                    condition = new PropertyCondition(AutomationElement.NameProperty, value);
                }
                else if (line.Contains("ClassNameProperty"))
                {
                    var value = ExtractQuotedValue(line);
                    condition = new PropertyCondition(AutomationElement.ClassNameProperty, value);
                }
                
                if (condition != null)
                {
                    lastFoundElement = root.FindFirst(TreeScope.Descendants, condition);
                    if (lastFoundElement == null)
                    {
                        throw new Exception($"Element not found with condition in line: {line}");
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Error finding element: {ex.Message}");
            }
        }
        
        private void ExecuteElementAction(string line)
        {
            if (lastFoundElement == null)
            {
                throw new Exception("No element found to perform action on");
            }
            
            try
            {
                // Execute different actions based on the line content
                if (line.Contains("SetFocus"))
                {
                    lastFoundElement.SetFocus();
                    Thread.Sleep(300);
                }
                else if (line.Contains("InvokePattern") && line.Contains("Invoke"))
                {
                    var pattern = lastFoundElement.GetCurrentPattern(InvokePattern.Pattern) as InvokePattern;
                    pattern?.Invoke();
                    Thread.Sleep(300);
                }
                else if (line.Contains("ValuePattern") && line.Contains("SetValue"))
                {
                    var value = ExtractQuotedValue(line);
                    var pattern = lastFoundElement.GetCurrentPattern(ValuePattern.Pattern) as ValuePattern;
                    pattern?.SetValue(value);
                    Thread.Sleep(300);
                }
                else if (line.Contains("TogglePattern") && line.Contains("Toggle"))
                {
                    var pattern = lastFoundElement.GetCurrentPattern(TogglePattern.Pattern) as TogglePattern;
                    pattern?.Toggle();
                    Thread.Sleep(300);
                }
                else if (line.Contains("SelectionItemPattern") && line.Contains("Select"))
                {
                    var pattern = lastFoundElement.GetCurrentPattern(SelectionItemPattern.Pattern) as SelectionItemPattern;
                    pattern?.Select();
                    Thread.Sleep(300);
                }
                else if (line.Contains("SendKeys"))
                {
                    lastFoundElement.SetFocus();
                    Thread.Sleep(100);
                    var keys = ExtractQuotedValue(line);
                    SendKeys.SendWait(keys);
                    Thread.Sleep(300);
                }
                else if (line.Contains("ExpandCollapsePattern"))
                {
                    var pattern = lastFoundElement.GetCurrentPattern(ExpandCollapsePattern.Pattern) as ExpandCollapsePattern;
                    if (line.Contains("Expand"))
                        pattern?.Expand();
                    else if (line.Contains("Collapse"))
                        pattern?.Collapse();
                    Thread.Sleep(300);
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Error executing action: {ex.Message}");
            }
        }
        
        private string ExtractQuotedValue(string line)
        {
            int startIndex = line.IndexOf('"') + 1;
            if (startIndex > 0)
            {
                int endIndex = line.IndexOf('"', startIndex);
                if (endIndex > startIndex)
                {
                    return line.Substring(startIndex, endIndex - startIndex);
                }
            }
            return "";
        }

        private void TestSelectedElement()
        {
            if (selectedElement == null)
            {
                MessageBox.Show("Please select an element from the tree first", "No Element Selected", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            
            string action = actionCombo.Text;
            statusLabel.Text = $"Testing {action} on element...";
            
            Task.Run(() =>
            {
                try
                {
                    switch (action)
                    {
                        case "Click":
                        case "Invoke":
                            var invokePattern = selectedElement.GetCurrentPattern(InvokePattern.Pattern) as InvokePattern;
                            if (invokePattern != null)
                            {
                                invokePattern.Invoke();
                                this.Invoke((Action)(() => statusLabel.Text = "Element clicked/invoked successfully"));
                            }
                            else
                            {
                                throw new Exception("Element doesn't support Invoke pattern");
                            }
                            break;
                            
                        case "SetFocus":
                            selectedElement.SetFocus();
                            this.Invoke((Action)(() => statusLabel.Text = "Focus set successfully"));
                            break;
                            
                        case "Toggle":
                            var togglePattern = selectedElement.GetCurrentPattern(TogglePattern.Pattern) as TogglePattern;
                            if (togglePattern != null)
                            {
                                togglePattern.Toggle();
                                this.Invoke((Action)(() => statusLabel.Text = "Element toggled successfully"));
                            }
                            else
                            {
                                throw new Exception("Element doesn't support Toggle pattern");
                            }
                            break;
                            
                        case "Select":
                            var selectPattern = selectedElement.GetCurrentPattern(SelectionItemPattern.Pattern) as SelectionItemPattern;
                            if (selectPattern != null)
                            {
                                selectPattern.Select();
                                this.Invoke((Action)(() => statusLabel.Text = "Element selected successfully"));
                            }
                            else
                            {
                                throw new Exception("Element doesn't support Selection pattern");
                            }
                            break;
                            
                        case "SetValue":
                            this.Invoke((Action)(() =>
                            {
                                string value = Microsoft.VisualBasic.Interaction.InputBox(
                                    "Enter value to set:", "Set Value", "", -1, -1);
                                if (!string.IsNullOrEmpty(value))
                                {
                                    Task.Run(() =>
                                    {
                                        var valuePattern = selectedElement.GetCurrentPattern(ValuePattern.Pattern) as ValuePattern;
                                        if (valuePattern != null)
                                        {
                                            valuePattern.SetValue(value);
                                            this.Invoke((Action)(() => statusLabel.Text = $"Value set to: {value}"));
                                        }
                                        else
                                        {
                                            this.Invoke((Action)(() => MessageBox.Show("Element doesn't support Value pattern", "Error")));
                                        }
                                    });
                                }
                            }));
                            break;
                            
                        case "SendKeys":
                            this.Invoke((Action)(() =>
                            {
                                string keys = Microsoft.VisualBasic.Interaction.InputBox(
                                    "Enter keys to send:", "Send Keys", "", -1, -1);
                                if (!string.IsNullOrEmpty(keys))
                                {
                                    Task.Run(() =>
                                    {
                                        selectedElement.SetFocus();
                                        Thread.Sleep(100);
                                        SendKeys.SendWait(keys);
                                        this.Invoke((Action)(() => statusLabel.Text = $"Sent keys: {keys}"));
                                    });
                                }
                            }));
                            break;
                            
                        case "GetText":
                            string text = selectedElement.Current.Name;
                            this.Invoke((Action)(() => 
                            {
                                MessageBox.Show($"Element text: {text ?? "(empty)"}", "Element Text", MessageBoxButtons.OK, MessageBoxIcon.Information);
                                statusLabel.Text = "Text retrieved";
                            }));
                            break;
                            
                        case "Highlight":
                            this.Invoke((Action)(() => 
                            {
                                HighlightSelectedElement();
                                statusLabel.Text = "Element highlighted";
                            }));
                            break;
                            
                        default:
                            throw new Exception($"Action {action} not implemented for testing");
                    }
                }
                catch (Exception ex)
                {
                    this.Invoke((Action)(() => 
                    {
                        MessageBox.Show($"Error testing element: {ex.Message}", "Test Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        statusLabel.Text = "Test failed";
                    }));
                }
            });
        }
        
        private void CopyMacro()
        {
            Clipboard.SetText(macroText.Text);
            MessageBox.Show("Macro copied to clipboard");
        }

        private void ClearMacro()
        {
            macroText.Text = @"// C# UIA Automation Macro
// This macro will be executed line by line
// Supported actions: Click, SetFocus, SetValue, SendKeys, Toggle, Select

// Example:
// var element = root.FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.NameProperty, ""Button Name""));
// var pattern = (InvokePattern)element.GetCurrentPattern(InvokePattern.Pattern);
// pattern.Invoke();

var root = AutomationElement.RootElement;

// Your automation code will be added below:
";
            statusLabel.Text = "Macro cleared - ready for new automation";
        }

        // ---------------- Browser Mapping ----------------
        private void MapBrowsersToJson()
        {
            Task.Run(() =>
            {
                var browsers = UIABrowser.GetAllBrowsers();
                var summary = new
                {
                    total_windows = browsers.Count,
                    total_tabs = browsers.Sum(b => b.GetAllTabs().Count),
                    timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                };
                var output = new
                {
                    summary,
                    browsers = browsers.Select(b => b.MapToJson()).ToList()
                };
                string json = JsonSerializer.Serialize(output, new JsonSerializerOptions { WriteIndented = true });
                string filePath = Path.Combine(Application.StartupPath, "browser_dump_detailed.json");
                File.WriteAllText(filePath, json);
                this.Invoke((Action)(() => MessageBox.Show($"Browsers mapped to JSON!\nFile: {filePath}", "Success")));
            });
        }

        private void LoadFullTree()
        {
            if (selectedWindow == null)
            {
                MessageBox.Show("Please select a window first", "Info");
                return;
            }
            
            loadFullTreeBtn.Enabled = false;
            cancelLoadBtn.Enabled = true;
            
            // Cancel existing load and start new one with selected depth
            treeLoadCancellation?.Cancel();
            treeLoadCancellation = new CancellationTokenSource();
            var token = treeLoadCancellation.Token;
            
            int maxDepth = (int)maxDepthSelector.Value;
            statusLabel.Text = $"Loading tree to depth {maxDepth}...";
            
            Task.Run(async () =>
            {
                try
                {
                    await LoadTreeAsync(uiaTreeView.Nodes[0], selectedWindow, 1, maxDepth, token);
                }
                finally
                {
                    this.Invoke((Action)(() =>
                    {
                        loadFullTreeBtn.Enabled = true;
                        cancelLoadBtn.Enabled = false;
                        if (!token.IsCancellationRequested)
                            statusLabel.Text = $"Tree fully loaded to depth {maxDepth}";
                    }));
                }
            });
        }
        
        private void RebuildCompleteTree()
        {
            if (selectedWindow == null)
            {
                MessageBox.Show("Please select a window first", "Info");
                return;
            }
            
            statusLabel.Text = "Rebuilding complete tree...";
            BuildRootTree(selectedWindow);
        }
        
        private void CancelTreeLoad()
        {
            treeLoadCancellation?.Cancel();
            cancelLoadBtn.Enabled = false;
            loadFullTreeBtn.Enabled = true;
            rebuildTreeBtn.Enabled = true;
            statusLabel.Text = "Tree loading cancelled";
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            treeLoadCancellation?.Cancel();
            spyTimer?.Dispose();
            foreach (var overlay in highlightOverlays.ToList())
            {
                overlay.Close();
            }
            base.OnFormClosed(e);
        }
    }

    public static class UIA
    {
        public static AutomationElement RootElement => AutomationElement.RootElement;
        
        // Cache request for better performance
        private static CacheRequest CreateCacheRequest()
        {
            var cacheRequest = new CacheRequest();
            cacheRequest.Add(AutomationElement.NameProperty);
            cacheRequest.Add(AutomationElement.ClassNameProperty);
            cacheRequest.Add(AutomationElement.ControlTypeProperty);
            cacheRequest.Add(AutomationElement.AutomationIdProperty);
            cacheRequest.Add(AutomationElement.BoundingRectangleProperty);
            cacheRequest.Add(AutomationElement.IsEnabledProperty);
            cacheRequest.Add(AutomationElement.IsOffscreenProperty);
            cacheRequest.TreeScope = TreeScope.Element | TreeScope.Children;
            return cacheRequest;
        }

        public static List<AutomationElement> GetChildren(AutomationElement el)
        {
            var children = new List<AutomationElement>();
            try
            {
                var walker = TreeWalker.RawViewWalker;
                var child = walker.GetFirstChild(el);
                while (child != null)
                {
                    children.Add(child);
                    child = walker.GetNextSibling(child);
                }
            }
            catch { }
            return children;
        }
        
        public static List<AutomationElement> GetChildrenCached(AutomationElement el)
        {
            var children = new List<AutomationElement>();
            CacheRequest cacheRequest = null;
            try
            {
                cacheRequest = CreateCacheRequest();
                using (cacheRequest.Activate())
                {
                    // Use FindAll for complete discovery - this gets ALL children
                    var childrenCollection = el.FindAll(TreeScope.Children, Condition.TrueCondition);
                    foreach (AutomationElement child in childrenCollection)
                    {
                        children.Add(child);
                    }
                    
                    // If FindAll returns nothing, try different walkers
                    if (children.Count == 0)
                    {
                        // Try RawViewWalker first - gets EVERYTHING
                        var rawWalker = TreeWalker.RawViewWalker;
                        var child = rawWalker.GetFirstChild(el);
                        while (child != null)
                        {
                            children.Add(child);
                            child = rawWalker.GetNextSibling(child);
                        }
                        
                        // If still nothing, try ControlViewWalker
                        if (children.Count == 0)
                        {
                            var controlWalker = TreeWalker.ControlViewWalker;
                            child = controlWalker.GetFirstChild(el);
                            while (child != null)
                            {
                                children.Add(child);
                                child = controlWalker.GetNextSibling(child);
                            }
                        }
                    }
                }
            }
            catch
            {
                // Fallback to regular GetChildren if caching fails
                return GetChildren(el);
            }
            return children;
        }

        public static bool HasChildren(AutomationElement el)
        {
            try
            {
                return TreeWalker.RawViewWalker.GetFirstChild(el) != null;
            }
            catch
            {
                return false;
            }
        }

        public static void WalkTree(AutomationElement root, Action<AutomationElement> action, int maxDepth = int.MaxValue, int depth = 0)
        {
            if (depth > maxDepth) return;
            try
            {
                action(root);
                foreach (var child in GetChildren(root))
                    WalkTree(child, action, maxDepth, depth + 1);
            }
            catch { }
        }

        public static AutomationElement FindFirst(AutomationElement root, Condition condition, TreeScope scope = TreeScope.Descendants)
        {
            try
            {
                return root.FindFirst(scope, condition);
            }
            catch
            {
                return null;
            }
        }

        public static string GetAllText(AutomationElement el)
        {
            var text = new StringBuilder();
            try
            {
                WalkTree(el, element =>
                {
                    if (!string.IsNullOrEmpty(element.Current.Name))
                        text.AppendLine(element.Current.Name);
                }, maxDepth: 3);
            }
            catch { }
            return text.ToString();
        }

        public static List<AutomationElement> GetAllLinks(AutomationElement el)
        {
            var links = new List<AutomationElement>();
            try
            {
                var condition = new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Hyperlink);
                var linkElements = el.FindAll(TreeScope.Descendants, condition);
                foreach (AutomationElement link in linkElements)
                {
                    links.Add(link);
                }
            }
            catch { }
            return links;
        }

        public static List<object> GetClickableElements(AutomationElement el)
        {
            var clickables = new List<object>();
            try
            {
                var condition = new OrCondition(
                    new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button),
                    new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Hyperlink)
                );
                var elements = el.FindAll(TreeScope.Descendants, condition);
                foreach (AutomationElement element in elements)
                {
                    clickables.Add(new { text = element.Current.Name, type = element.Current.ControlType.LocalizedControlType });
                }
            }
            catch { }
            return clickables;
        }
    }

    public class UIABrowser
    {
        public AutomationElement BrowserElement { get; private set; }
        public string BrowserType { get; private set; }

        public UIABrowser(AutomationElement element)
        {
            BrowserElement = element;
            BrowserType = DetectBrowserType(element);
        }

        private string DetectBrowserType(AutomationElement el)
        {
            try
            {
                var processId = el.Current.ProcessId;
                var process = Process.GetProcessById(processId);
                var processName = process.ProcessName.ToLower();
                
                if (processName.Contains("chrome")) return "Chrome";
                if (processName.Contains("firefox")) return "Firefox";
                if (processName.Contains("msedge")) return "Edge";
                if (processName.Contains("iexplore")) return "Internet Explorer";
                if (processName.Contains("opera")) return "Opera";
            }
            catch { }
            return "Unknown";
        }

        public static List<UIABrowser> GetAllBrowsers()
        {
            var browsers = new List<UIABrowser>();
            try
            {
                var browserProcesses = new[] { "chrome", "firefox", "msedge", "iexplore", "opera" };
                var desktop = AutomationElement.RootElement;
                var condition = new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Window);
                var windows = desktop.FindAll(TreeScope.Children, condition);
                
                foreach (AutomationElement window in windows)
                {
                    try
                    {
                        var processId = window.Current.ProcessId;
                        var process = Process.GetProcessById(processId);
                        if (browserProcesses.Any(bp => process.ProcessName.ToLower().Contains(bp)))
                        {
                            browsers.Add(new UIABrowser(window));
                        }
                    }
                    catch { }
                }
            }
            catch { }
            return browsers;
        }

        public List<AutomationElement> GetAllTabs()
        {
            var tabs = new List<AutomationElement>();
            try
            {
                var tabCondition = new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.TabItem);
                var tabElements = BrowserElement.FindAll(TreeScope.Descendants, tabCondition);
                foreach (AutomationElement tab in tabElements)
                {
                    tabs.Add(tab);
                }
            }
            catch { }
            return tabs;
        }

        public string GetCurrentURL()
        {
            try
            {
                // Common URL bar identifiers
                var urlConditions = new[]
                {
                    new PropertyCondition(AutomationElement.AutomationIdProperty, "addressEditBox"),
                    new PropertyCondition(AutomationElement.NameProperty, "Address bar"),
                    new PropertyCondition(AutomationElement.ClassNameProperty, "Chrome_OmniboxView")
                };

                foreach (var condition in urlConditions)
                {
                    var urlElement = BrowserElement.FindFirst(TreeScope.Descendants, condition);
                    if (urlElement != null)
                    {
                        try
                        {
                            var pattern = (ValuePattern)urlElement.GetCurrentPattern(ValuePattern.Pattern);
                            return pattern.Current.Value;
                        }
                        catch { }
                    }
                }
            }
            catch { }
            return "";
        }

        public Dictionary<string, object> MapToJson()
        {
            var tabs = GetAllTabs().Select(t =>
            {
                try
                {
                    return (object)new
                    {
                        name = t.Current.Name ?? "",
                        url = "",
                        text = UIA.GetAllText(t),
                        links = UIA.GetAllLinks(t).Select(l => new { text = l.Current.Name, href = "" }).ToList(),
                        clickables = UIA.GetClickableElements(t)
                    };
                }
                catch
                {
                    return (object)new { name = "Error", url = "", text = "", links = new List<object>(), clickables = new List<object>() };
                }
            }).ToList();

            return new Dictionary<string, object>
            {
                ["window_id"] = BrowserElement.Current.NativeWindowHandle,
                ["title"] = BrowserElement.Current.Name ?? "",
                ["type"] = BrowserType,
                ["url"] = GetCurrentURL(),
                ["tabs"] = tabs,
                ["tab_count"] = tabs.Count
            };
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