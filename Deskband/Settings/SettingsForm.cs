using Deskband.Configuration;
using Deskband.Core.Configuration;
using Deskband.Core.Interfaces;
using Deskband.Core.WinApi;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

namespace Deskband.Settings
{
    [System.ComponentModel.DesignerCategory("Code")]
    public class SettingsForm : Form
    {
        private const string NewProfile = "< New profile >";

        readonly ConfigurationProvider _config;
        readonly IEnumerable<IModule> _modules;

        public event EventHandler OnApply;

        private SettingsModel _settingsModel;

        private readonly float _scaleFactor;
        private readonly Font _titleFont;

        private TreeView tvItems;
        private SettingsPage _page;
        private Label lblTitle;
        private FlowLayoutPanel _commands;
        private ComboBox cbProfiles;
        private Button btnLoad;
        private Button btnDeleteProfile;

        public SettingsForm(ConfigurationProvider config, IEnumerable<IModule> modules)
        {
            _config = config;
            _modules = modules;

            Application.EnableVisualStyles();

            Font = new Font("Segoe UI", 9F);
            _titleFont = new Font("Segoe UI", 11F, FontStyle.Bold);
            using (var g = CreateGraphics()) _scaleFactor = g.DpiX / WinApiTypes.USER_DEFAULT_SCREEN_DPI;

            CreateControls();
            LoadProfilesList();
            LoadConfiguration();
        }

        private int S(int value) => (int)Math.Round(value * _scaleFactor);

        private void CreateControls()
        {
            SuspendLayout();

            AutoScaleMode = AutoScaleMode.None; // sizes are scaled with S()
            Text = "Deskband Controls Settings";
            BackColor = SystemColors.Window;
            ClientSize = new Size(S(800), S(560));
            MinimumSize = new Size(S(780), S(420));
            MinimizeBox = false;
            ShowIcon = false;
            StartPosition = FormStartPosition.CenterScreen;

            tvItems = new TreeView
            {
                Dock = DockStyle.Left,
                Width = S(215),
                BorderStyle = BorderStyle.None,
                BackColor = SystemColors.Window,
                HideSelection = false,
                HotTracking = true,
                ShowLines = true,
                ShowRootLines = true,
                Indent = S(18),
                ItemHeight = S(20)
            };
            tvItems.HandleCreated += (s, e) => UxTheme.SetWindowTheme(tvItems.Handle, "Explorer", null);
            tvItems.AfterSelect += TvItems_AfterSelect;

            _page = new SettingsPage(S, Font) { Dock = DockStyle.Fill };
            _page.ValueEdited += Page_ValueEdited;

            // Page title and commands
            var header = new TableLayoutPanel { Dock = DockStyle.Top, Height = S(34), ColumnCount = 2, Padding = new Padding(S(6), 0, S(6), 0) };
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            header.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            lblTitle = new Label { Font = _titleFont, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true, UseMnemonic = false };
            _commands = CreateButtonPanel();
            header.Controls.Add(lblTitle, 0, 0);
            header.Controls.Add(_commands, 1, 0);

            // Profiles and dialog buttons
            var footer = new TableLayoutPanel { Dock = DockStyle.Bottom, Height = S(38), ColumnCount = 3, BackColor = SystemColors.Control, Padding = new Padding(S(10), 0, S(10), 0) };
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            footer.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            var profiles = CreateButtonPanel();
            cbProfiles = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = S(170), Margin = new Padding(0, S(1), S(6), 0) };
            cbProfiles.SelectedIndexChanged += (s, e) => UpdateProfileButtons();
            btnLoad = CreateButton("Load && Apply", 95, BtnLoad_Click);
            btnDeleteProfile = CreateButton("Delete", 65, BtnDeleteProfile_Click);
            profiles.Controls.Add(new Label { Text = "Profile:", AutoSize = true, Margin = new Padding(0, S(5), S(6), 0) });
            profiles.Controls.Add(cbProfiles);
            profiles.Controls.Add(btnLoad);
            profiles.Controls.Add(CreateButton("Apply && Save", 95, BtnSave_Click));
            profiles.Controls.Add(btnDeleteProfile);

            var dialogButtons = CreateButtonPanel();
            dialogButtons.Controls.Add(CreateButton("OK", 75, (s, e) => { Apply(); Close(); }));
            dialogButtons.Controls.Add(CreateButton("Cancel", 75, (s, e) => Close()));
            dialogButtons.Controls.Add(CreateButton("Apply", 75, (s, e) => Apply()));

            footer.Controls.Add(profiles, 0, 0);
            footer.Controls.Add(dialogButtons, 2, 0);

            // Docking is done from the last control to the first one
            Controls.Add(_page);
            Controls.Add(CreateLine(DockStyle.Top));
            Controls.Add(header);
            Controls.Add(CreateLine(DockStyle.Left));
            Controls.Add(tvItems);
            Controls.Add(CreateLine(DockStyle.Bottom));
            Controls.Add(footer);

            // Explorer runs the message loop, so dialog keys are not processed by Windows Forms
            KeyPreview = true;
            KeyDown += SettingsForm_KeyDown;

            ResumeLayout(true);
        }

        private static Control CreateLine(DockStyle dock)
        {
            return new Panel { Dock = dock, Size = new Size(1, 1), BackColor = SystemColors.ControlDark };
        }

        private static FlowLayoutPanel CreateButtonPanel()
        {
            return new FlowLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = false, Anchor = AnchorStyles.None };
        }

        private Button CreateButton(string text, int width, EventHandler onClick)
        {
            var button = new Button { Text = text, FlatStyle = FlatStyle.System, Size = new Size(S(width), S(26)), Margin = new Padding(S(3), 0, S(3), 0) };
            button.Click += onClick;
            return button;
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            tvItems.Focus();
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing) _titleFont.Dispose();
        }

        private void SettingsForm_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Tab && !e.Control && !e.Alt)
            {
                SelectNextControl(ActiveControl, !e.Shift, true, true, true);
                e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.Escape && (ActiveControl as ComboBox)?.DroppedDown != true)
            {
                e.SuppressKeyPress = true;
                Close();
            }
        }

        private void LoadConfiguration()
        {
            var cfg = _config.GetConfiguration(Guid.Empty, ConfigurationModel.Default);
            var sm = new SettingsModel { SettingsModels = new List<ConfigurationObjectBase> { cfg } };
            sm.SettingsModels.AddRange(_modules.Select(x => x.GetConfiguration()).OrderBy(x => x.Order));
            _settingsModel = sm;

            BuildTreeView();
            tvItems.SelectedNode = tvItems.Nodes[0];
        }

        private void LoadProfilesList()
        {
            cbProfiles.Items.Clear();
            cbProfiles.Items.Add(NewProfile);
            foreach (var p in _config.GetProfiles()) cbProfiles.Items.Add(p);
            cbProfiles.SelectedIndex = 0;
            UpdateProfileButtons();
        }

        private void UpdateProfileButtons()
        {
            var isNew = cbProfiles.SelectedIndex == 0;
            btnLoad.Enabled = !isNew;
            btnDeleteProfile.Enabled = !isNew;
        }

        private void BtnDeleteProfile_Click(object sender, EventArgs e)
        {
            var profileName = cbProfiles.SelectedItem.ToString();
            var q = MessageBox.Show(this, $"Are you sure to delete profile \"{profileName}\"?", Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (q != DialogResult.Yes)
                return;

            _config.Delete(profileName);
            LoadProfilesList();
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            var profileName = cbProfiles.SelectedIndex == 0
                ? Microsoft.VisualBasic.Interaction.InputBox("Enter new profile name:", Text, "", -1, -1)
                : cbProfiles.SelectedItem.ToString();
            if (String.IsNullOrWhiteSpace(profileName))
                return;

            if (_config.ProfileExists(profileName))
            {
                var q = MessageBox.Show(this, $"Profile \"{profileName}\" already exists. Overwrite?", Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (q != DialogResult.Yes)
                    return;
            }

            Apply();
            _config.Save(profileName);
            LoadProfilesList();
        }

        private void BtnLoad_Click(object sender, EventArgs e)
        {
            _config.Load(cbProfiles.SelectedItem.ToString());

            LoadConfiguration();
            Apply();
        }

        private void Apply()
        {
            foreach (var m in _settingsModel.SettingsModels)
                _config.UpdateConfiguration(m);

            OnApply?.Invoke(this, EventArgs.Empty);
        }

        private void Page_ValueEdited(string propertyName)
        {
            // Keep the name of text items up to date in the tree
            var node = tvItems.SelectedNode;
            if (propertyName == nameof(SettingsObject.Name) && node?.Tag is NodeData nodeData && nodeData.DataType == NodeDataType.Item)
            {
                node.Text = nodeData.ItemData.ToString();
                lblTitle.Text = node.Text;
            }
        }

        private void TvItems_AfterSelect(object sender, TreeViewEventArgs ea)
        {
            var node = ea.Node;
            var nodeData = node.Tag as NodeData;
            object settings = null;
            if (nodeData == null)
            {
                settings = node.Tag;
                BindCommands(null, null, null);
            }
            else if (nodeData.DataType == NodeDataType.Item)
            {
                settings = nodeData.ItemData;
                BindCommands(nodeData.ItemData.GetType(), nodeData.ParentData, nodeData.ItemData);
            }
            else if (nodeData.DataType == NodeDataType.List)
            {
                BindCommands(nodeData.ListPropertyInfo, nodeData.ItemData, null);
            }

            lblTitle.Text = node.Text;
            _page.ShowObject(settings, node.Nodes.Cast<TreeNode>()
                .Select(n => new KeyValuePair<string, Action>(n.Text, () => tvItems.SelectedNode = n)));
        }

        private void BindCommands(MemberInfo memberInfo, object cmdInstance, object cmdArgument)
        {
            foreach (var button in _commands.Controls.Cast<Control>().ToList()) button.Dispose();
            if (memberInfo == null) return;

            var commands = memberInfo.GetCustomAttributes(typeof(SettingsCommandAttribute), true).Cast<SettingsCommandAttribute>();
            foreach (var cmd in commands.Where(x => x.IsAvailable(cmdInstance, cmdArgument)))
            {
                // The command replaces its own button, so run it once the click has been processed
                _commands.Controls.Add(CreateButton(cmd.Name, 100, (s, e) => BeginInvoke((Action)(() =>
                {
                    var r = cmd.ExecuteCommand(cmdInstance, cmdArgument);
                    BuildTreeView();
                    SelectNodeForObject(r);
                }))));
            }
        }

        private void BuildTreeView()
        {
            tvItems.Nodes.Clear();

            AddTreeNode(_settingsModel, "ROOT", null, true);

            // Remove root node
            var rootNode = tvItems.Nodes[0];
            tvItems.Nodes.Remove(rootNode);
            for (int i = rootNode.Nodes.Count - 1; i >= 0; i--)
            {
                var n = rootNode.Nodes[i];
                rootNode.Nodes.Remove(n);
                tvItems.Nodes.Insert(0, n);
            }

            tvItems.ExpandAll();
        }

        private void SelectNodeForObject(object obj)
        {
            if (obj != null)
            {
                var node = FindNode(tvItems.Nodes, obj);
                if (node != null)
                {
                    tvItems.SelectedNode = node;
                }
            }
        }

        private TreeNode FindNode(TreeNodeCollection nodes, object obj)
        {
            foreach (TreeNode n in nodes)
            {
                if (n.Tag == obj) return n;

                var nodeData = n.Tag as NodeData;
                if (nodeData != null)
                {
                    if (nodeData.ItemData == obj) return n;
                    if (nodeData.DataType == NodeDataType.List
                        && nodeData.ListPropertyInfo.GetValue(nodeData.ItemData, null) == obj) return n;
                }

                var nn = FindNode(n.Nodes, obj);
                if (nn != null) return nn;
            }
            return null;
        }

        private TreeNode GetTreeNodeByModuleId(TreeNodeCollection nodes, Guid id)
        {
            foreach (TreeNode node in nodes)
            {
                var ms = node.Tag as ModuleSettings;
                if (ms == null) continue;
                if (ms.Id != id) continue;
                return node;
            }
            foreach (TreeNode node in nodes)
            {
                var result = GetTreeNodeByModuleId(node.Nodes, id);
                if (result != null) return result;
            }
            return null;
        }

        private TreeNode AddTreeNode(object data, string text, TreeNode parentNode,
            bool isRootNode = false, bool doNotCheckForModuleNode = false, object parentData = null)
        {
            // Search for node with specified Id, if found - use it as parent node
            var confModelData = data as ConfigurationObjectBase;
            if (!doNotCheckForModuleNode && confModelData != null && confModelData.ModuleId != Guid.Empty)
            {
                var moduleNode = GetTreeNodeByModuleId(tvItems.Nodes, confModelData.ModuleId);
                if (moduleNode != null)
                {
                    return AddTreeNode(data, text, moduleNode, isRootNode, true);
                }
            }

            var node = isRootNode ? null : new TreeNode { Text = text, Tag = parentData == null ? data : new NodeData(data, parentData) };
            if (!isRootNode)
            {
                if (parentNode == null)
                    tvItems.Nodes.Add(node);
                else
                    parentNode.Nodes.Add(node);
            }

            if (data != null)
            {
                var props = data.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance);
                foreach (var prop in props)
                {
                    foreach (var a in prop.GetCustomAttributes(typeof(SettingsNodeAttribute), false).Cast<SettingsNodeAttribute>())
                    {
                        var propData = prop.GetValue(data, null);
                        AddTreeNode(propData, a.Name, node);
                    }

                    foreach (var a in prop.GetCustomAttributes(typeof(SettingsNodeListAttribute), false).Cast<SettingsNodeListAttribute>())
                    {
                        var list = prop.GetValue(data, null) as IEnumerable<object>;
                        if (list != null)
                        {
                            var nodeData = new NodeData(data, prop);
                            var listNode = AddTreeNode(nodeData, a.Name, node);
                            foreach (var item in list)
                            {
                                AddTreeNode(item, item.ToString(), listNode, parentData: data);
                            }
                        }
                    }
                }
            }
            return node;
        }

    }
}