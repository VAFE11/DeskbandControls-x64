using Deskband.Core.WinApi;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;

namespace Deskband.Settings
{
    internal static class PageScroll
    {
        // The wheel scrolls the page, it must not change the value that happens to be under the cursor
        public static void ScrollPage(Control control, int delta)
        {
            for (var parent = control.Parent; parent != null; parent = parent.Parent)
            {
                if (parent is SettingsPage page)
                {
                    page.ScrollByWheel(delta);
                    return;
                }
            }
        }
    }

    internal class PageComboBox : ComboBox
    {
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WinApiTypes.WM_MOUSEWHEEL && !DroppedDown)
            {
                PageScroll.ScrollPage(this, (short)(m.WParam.ToInt64() >> 16));
                return;
            }
            base.WndProc(ref m);
        }
    }

    internal class PageNumericUpDown : NumericUpDown
    {
        protected override void OnMouseWheel(MouseEventArgs e)
        {
            if (e is HandledMouseEventArgs handled) handled.Handled = true;
            PageScroll.ScrollPage(this, e.Delta);
        }
    }

    internal enum GridRow { Section, Value, Single }

    /// <summary>Table with a border around each row, shaded section rows and a line between captions and values.</summary>
    internal class GridPanel : TableLayoutPanel
    {
        private readonly List<GridRow> _rows = new List<GridRow>();

        public GridPanel()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
        }

        public int AddGridRow(GridRow kind)
        {
            _rows.Add(kind);
            RowStyles.Add(new RowStyle(SizeType.AutoSize));
            return RowCount++;
        }

        protected override void OnCellPaint(TableLayoutCellPaintEventArgs e)
        {
            base.OnCellPaint(e);
            if (e.Row >= _rows.Count) return;

            var kind = _rows[e.Row];
            var r = e.CellBounds;
            if (kind == GridRow.Section) e.Graphics.FillRectangle(SystemBrushes.Control, r);

            var pen = SystemPens.ActiveBorder;
            if (e.Row == 0) e.Graphics.DrawLine(pen, r.Left, r.Top, r.Right - 1, r.Top);
            e.Graphics.DrawLine(pen, r.Left, r.Bottom - 1, r.Right - 1, r.Bottom - 1);
            if (e.Column == 0 || kind == GridRow.Value) e.Graphics.DrawLine(pen, r.Left, r.Top, r.Left, r.Bottom - 1);
            if (e.Column == ColumnCount - 1) e.Graphics.DrawLine(pen, r.Right - 1, r.Top, r.Right - 1, r.Bottom - 1);
        }
    }

    /// <summary>Color swatch that opens the color dialog + #AARRGGBB text.</summary>
    internal class ColorEditor : FlowLayoutPanel
    {
        private readonly Action<Color> _setValue;
        private readonly Button _swatch;
        private readonly TextBox _text;
        private Color _color;

        public ColorEditor(Func<int, int> scale, Color color, Action<Color> setValue)
        {
            _color = color;
            _setValue = setValue;

            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            WrapContents = false;

            _text = new TextBox { Text = ToHex(color), Width = scale(90), Margin = new Padding(scale(6), 0, 0, 0), CharacterCasing = CharacterCasing.Upper };
            _swatch = new Button { Size = new Size(scale(44), _text.PreferredHeight), Margin = Padding.Empty, FlatStyle = FlatStyle.Flat, AccessibleName = "Choose color" };
            _swatch.FlatAppearance.BorderColor = SystemColors.ControlDark;
            _swatch.Paint += PaintSwatch;
            _swatch.Click += ChooseColor;
            _text.TextChanged += (s, e) => { if (TryParse(_text.Text, out var c)) Apply(c); };
            _text.Leave += (s, e) => _text.Text = ToHex(_color);

            Controls.Add(_swatch);
            Controls.Add(_text);
            Controls.Add(new Label { Text = "#AARRGGBB (AA = opacity)", AutoSize = true, ForeColor = SystemColors.GrayText, Margin = new Padding(scale(8), scale(4), 0, 0) });
        }

        private void Apply(Color color)
        {
            if (color.ToArgb() == _color.ToArgb()) return;
            _color = color;
            _swatch.Invalidate();
            _setValue(color);
        }

        private void ChooseColor(object sender, EventArgs e)
        {
            using (var dialog = new ColorDialog { Color = Color.FromArgb(255, _color), FullOpen = true })
            {
                if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;
                // The dialog has no opacity: keep the current one, unless the color was invisible
                Apply(Color.FromArgb(_color.A == 0 ? 255 : _color.A, dialog.Color));
                _text.Text = ToHex(_color);
            }
        }

        private void PaintSwatch(object sender, PaintEventArgs e)
        {
            var rect = _swatch.ClientRectangle;
            rect.Inflate(-1, -1);
            using (var pattern = new HatchBrush(HatchStyle.LargeCheckerBoard, Color.LightGray, Color.White)) e.Graphics.FillRectangle(pattern, rect);
            using (var brush = new SolidBrush(_color)) e.Graphics.FillRectangle(brush, rect);
            if (_swatch.Focused)
            {
                rect.Inflate(-2, -2);
                ControlPaint.DrawFocusRectangle(e.Graphics, rect);
            }
        }

        private static string ToHex(Color c) => "#" + c.ToArgb().ToString("X8");

        private static bool TryParse(string text, out Color color)
        {
            color = Color.Empty;
            var hex = text.Trim().TrimStart('#');
            if (hex.Length != 6 && hex.Length != 8) return false;
            if (!uint.TryParse(hex, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var argb)) return false;
            if (hex.Length == 6) argb |= 0xFF000000;
            color = Color.FromArgb(unchecked((int)argb));
            return true;
        }
    }

    /// <summary>Path text + browse button.</summary>
    internal class PathEditor : TableLayoutPanel
    {
        public PathEditor(Func<int, int> scale, string path, bool isFolder, Action<object> setValue, Func<string> getValue)
        {
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            ColumnCount = 2;
            ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            var text = new TextBox { Text = path, Anchor = AnchorStyles.Left | AnchorStyles.Right, Margin = Padding.Empty };
            var browse = new Button { Text = "Browse...", FlatStyle = FlatStyle.System, Size = new Size(scale(80), scale(25)), Margin = new Padding(scale(6), 0, 0, 0) };

            text.TextChanged += (s, e) => setValue(text.Text);
            text.Leave += (s, e) => text.Text = getValue(); // the model may have replaced a part of the path with %APPDATA%
            browse.Click += (s, e) =>
            {
                var selected = isFolder ? BrowseFolder(text.Text) : BrowseFile(text.Text);
                if (selected == null) return;
                text.Text = selected;
                text.Text = getValue();
            };

            Controls.Add(text, 0, 0);
            Controls.Add(browse, 1, 0);
        }

        private string BrowseFile(string current)
        {
            using (var dialog = new OpenFileDialog { Filter = "Images|*.png;*.ico;*.jpg;*.jpeg;*.bmp;*.gif|All files|*.*" })
            {
                try { dialog.InitialDirectory = System.IO.Path.GetDirectoryName(Environment.ExpandEnvironmentVariables(current)); }
                catch (ArgumentException) { } // current text is not a valid path
                return dialog.ShowDialog(FindForm()) == DialogResult.OK ? dialog.FileName : null;
            }
        }

        private string BrowseFolder(string current)
        {
            using (var dialog = new FolderBrowserDialog { SelectedPath = Environment.ExpandEnvironmentVariables(current), ShowNewFolderButton = false })
            {
                return dialog.ShowDialog(FindForm()) == DialogResult.OK ? dialog.SelectedPath : null;
            }
        }
    }
}
