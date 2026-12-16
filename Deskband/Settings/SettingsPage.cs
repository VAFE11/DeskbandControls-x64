using Deskband.Core.Configuration;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Design;
using System.Linq;
using System.Windows.Forms;
using System.Windows.Forms.Design;

namespace Deskband.Settings
{
    /// <summary>
    /// Scrollable page that shows the browsable properties of a settings object with standard controls.
    /// Values are written to the object as soon as they are edited.
    /// </summary>
    public class SettingsPage : Panel
    {
        private const string GeneralCategory = "General";
        private static readonly string[] FirstCategories = { GeneralCategory, "Visibility", "Position", "Size" };

        private readonly Func<int, int> _scale;
        private readonly Font _sectionFont;
        private GridPanel _table;

        /// <summary>Raised when the user changes a value, the argument is the property name.</summary>
        public event Action<string> ValueEdited;

        public SettingsPage(Func<int, int> scale, Font font)
        {
            _scale = scale;
            _sectionFont = new Font(font.FontFamily, font.Size, FontStyle.Bold);
            BackColor = SystemColors.Window;
            AutoScroll = true;
            DoubleBuffered = true;
        }

        public void ShowObject(object settings, IEnumerable<KeyValuePair<string, Action>> links)
        {
            SuspendLayout();

            var oldTable = _table;
            AutoScrollPosition = Point.Empty;

            _table = new GridPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                Padding = new Padding(_scale(8))
            };
            _table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, _scale(240)));
            _table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            _table.SuspendLayout();

            if (settings != null) AddProperties(settings);
            AddLinks(links.ToList());

            _table.ResumeLayout(false);
            Controls.Add(_table);
            if (oldTable != null)
            {
                Controls.Remove(oldTable);
                oldTable.Dispose();
            }
            ResumeLayout(true);
        }

        public void ScrollByWheel(int delta)
        {
            AutoScrollPosition = new Point(0, -AutoScrollPosition.Y - delta * _scale(60) / 120);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _sectionFont.Dispose();
            base.Dispose(disposing);
        }

        private void AddProperties(object settings)
        {
            var groups = TypeDescriptor.GetProperties(settings).Cast<PropertyDescriptor>()
                .Where(p => p.IsBrowsable && !p.IsReadOnly)
                .GroupBy(GetCategory)
                .OrderBy(g => { var i = Array.IndexOf(FirstCategories, g.Key); return i < 0 ? FirstCategories.Length : i; });

            foreach (var group in groups)
            {
                AddSection(group.Key);
                foreach (var property in group) AddProperty(settings, property);
            }
        }

        // CategoryAttribute.Category may be translated by the framework, so read the original name
        private static string GetCategory(PropertyDescriptor property)
        {
            var data = property.ComponentType.GetProperty(property.Name)?.CustomAttributes
                .FirstOrDefault(a => a.AttributeType == typeof(CategoryAttribute));
            return data?.ConstructorArguments.FirstOrDefault().Value as string ?? GeneralCategory;
        }

        private void AddSection(string name)
        {
            AddRow(new Label
            {
                Text = name,
                Font = _sectionFont,
                AutoSize = true,
                BackColor = SystemColors.Control,
                Margin = new Padding(_scale(6), _scale(4), 0, _scale(4))
            }, GridRow.Section);
        }

        private void AddProperty(object settings, PropertyDescriptor property)
        {
            Action<object> setValue = value =>
            {
                property.SetValue(settings, value);
                ValueEdited?.Invoke(property.Name);
            };
            var current = property.GetValue(settings);

            if (property.PropertyType == typeof(bool))
            {
                var checkBox = new CheckBox
                {
                    AccessibleName = property.DisplayName,
                    Checked = (bool)current,
                    AutoSize = true,
                    Anchor = AnchorStyles.Left,
                    Margin = new Padding(_scale(7), _scale(4), 0, _scale(4))
                };
                checkBox.CheckedChanged += (s, e) => setValue(checkBox.Checked);
                var caption = AddRow(checkBox, property.DisplayName);
                caption.Click += (s, e) => { checkBox.Focus(); checkBox.Checked = !checkBox.Checked; };
                return;
            }

            var editor = CreateEditor(settings, property, current, setValue);
            if (editor == null) return;

            editor.AccessibleName = property.DisplayName;
            // Lists become slightly higher than their preferred height once they are created
            editor.Margin = new Padding(_scale(6), _scale(2), _scale(6), _scale(editor is ComboBox ? 5 : 2));
            AddRow(editor, property.DisplayName);
        }

        private Control CreateEditor(object settings, PropertyDescriptor property, object current, Action<object> setValue)
        {
            var type = property.PropertyType;

            if (type.IsEnum) return CreateEnumEditor(property, current, setValue);
            if (type == typeof(Color)) return new ColorEditor(_scale, (Color)current, c => setValue(c)) { Anchor = AnchorStyles.Left };
            if (type == typeof(int)) return CreateIntEditor(property, (int)current, setValue);
            if (type == typeof(double)) return CreateFractionEditor((double)current, setValue);
            if (type != typeof(string)) return null;

            var text = (string)current ?? "";
            if (property.Converter.GetStandardValuesSupported()) return CreateListEditor(property, text, setValue);

            var editor = property.GetEditor(typeof(UITypeEditor));
            if (editor is FileNameEditor || editor is FolderNameEditor)
            {
                return new PathEditor(_scale, text, editor is FolderNameEditor, setValue, () => (string)property.GetValue(settings))
                {
                    Anchor = AnchorStyles.Left | AnchorStyles.Right
                };
            }

            var textBox = new TextBox { Text = text, Anchor = AnchorStyles.Left | AnchorStyles.Right };
            textBox.TextChanged += (s, e) => setValue(textBox.Text);
            return textBox;
        }

        private Control CreateEnumEditor(PropertyDescriptor property, object current, Action<object> setValue)
        {
            var values = Enum.GetValues(property.PropertyType).Cast<object>().ToList();
            var combo = CreateCombo(values.Select(v => property.Converter.ConvertToString(v)), _scale(200));
            combo.SelectedIndex = values.IndexOf(current);
            combo.SelectedIndexChanged += (s, e) => setValue(values[combo.SelectedIndex]);
            return combo;
        }

        private Control CreateListEditor(PropertyDescriptor property, string current, Action<object> setValue)
        {
            var values = property.Converter.GetStandardValues().Cast<string>().ToList();
            if (!values.Contains(current)) values.Insert(0, current); // e.g. font is not installed on this computer
            var combo = CreateCombo(values, _scale(260));
            combo.SelectedIndex = values.IndexOf(current);
            combo.SelectedIndexChanged += (s, e) => setValue(values[combo.SelectedIndex]);
            return combo;
        }

        private ComboBox CreateCombo(IEnumerable<string> items, int width)
        {
            var combo = new PageComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = width, Anchor = AnchorStyles.Left };
            combo.Items.AddRange(items.Cast<object>().ToArray());
            return combo;
        }

        private Control CreateIntEditor(PropertyDescriptor property, int current, Action<object> setValue)
        {
            var range = property.Attributes.OfType<MinMaxAttribute>().FirstOrDefault();
            var numeric = CreateNumeric(current, range?.Min ?? -100000, range?.Max ?? 100000);
            numeric.Increment = range?.Increment ?? 1;
            numeric.ValueChanged += (s, e) => setValue((int)numeric.Value);
            return numeric;
        }

        // The only fractional setting is the opacity of the floating window
        private Control CreateFractionEditor(double current, Action<object> setValue)
        {
            var numeric = CreateNumeric((decimal)current, 0, 1, 2);
            numeric.Increment = 0.05m;
            numeric.ValueChanged += (s, e) => setValue((double)numeric.Value);
            return numeric;
        }

        private NumericUpDown CreateNumeric(decimal current, decimal min, decimal max, int decimalPlaces = 0)
        {
            // Never alter an existing value just by displaying it, even if it is out of range
            return new PageNumericUpDown
            {
                DecimalPlaces = decimalPlaces,
                Minimum = Math.Min(min, current),
                Maximum = Math.Max(max, current),
                Value = current,
                Width = _scale(80),
                Anchor = AnchorStyles.Left
            };
        }

        private void AddLinks(List<KeyValuePair<string, Action>> links)
        {
            if (links.Count == 0) return;

            AddSection("Subpages");
            foreach (var link in links)
            {
                var label = new LinkLabel
                {
                    Text = link.Key,
                    AutoSize = true,
                    LinkColor = SystemColors.HotTrack,
                    LinkBehavior = LinkBehavior.HoverUnderline,
                    UseMnemonic = false,
                    Margin = new Padding(_scale(6), _scale(3), 0, _scale(3))
                };
                // The click handler replaces this page, so run it once the click has been processed
                label.LinkClicked += (s, e) => BeginInvoke(link.Value);
                AddRow(label, GridRow.Single);
            }
        }

        private void AddRow(Control control, GridRow kind)
        {
            var row = _table.AddGridRow(kind);
            _table.Controls.Add(control, 0, row);
            _table.SetColumnSpan(control, 2);
        }

        private Label AddRow(Control control, string caption)
        {
            var row = _table.AddGridRow(GridRow.Value);
            var label = new Label
            {
                Text = caption,
                AutoSize = true,
                UseMnemonic = false,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(_scale(6), _scale(2), _scale(4), _scale(2))
            };
            _table.Controls.Add(label, 0, row);
            _table.Controls.Add(control, 1, row);
            return label;
        }
    }
}
