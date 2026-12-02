using System.Drawing.Drawing2D;
using System.Globalization;

namespace WinFormsApp2;

internal static class Ui
{
    public static readonly Color Background = Color.FromArgb(15, 17, 26);
    public static readonly Color Sidebar = Color.FromArgb(20, 23, 35);
    public static readonly Color Surface = Color.FromArgb(26, 30, 45);
    public static readonly Color Input = Color.FromArgb(32, 37, 55);
    public static readonly Color Line = Color.FromArgb(50, 56, 80);
    public static readonly Color Ink = Color.FromArgb(244, 245, 253);
    public static readonly Color Muted = Color.FromArgb(163, 172, 198);
    public static readonly Color Accent = Color.FromArgb(139, 115, 247);
    public static readonly Color Active = Color.FromArgb(57, 47, 97);
    public static readonly Color Mint = Color.FromArgb(113, 226, 190);
    public static readonly Color Amber = Color.FromArgb(250, 196, 127);
    public static readonly Color Error = Color.FromArgb(255, 158, 170);
    public static readonly CultureInfo Russian = CultureInfo.GetCultureInfo("ru-RU");

    public static Label Label(string text, float size = 10, Color? color = null, bool bold = false) => new()
    {
        Text = text,
        ForeColor = color ?? Ink,
        BackColor = Color.Transparent,
        Font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular),
        AutoSize = false,
        TextAlign = ContentAlignment.MiddleLeft,
        AutoEllipsis = true,
        Margin = Padding.Empty
    };

    public static Label At(Control parent, string text, Rectangle bounds, float size = 10, Color? color = null,
        bool bold = false)
    {
        Label label = Label(text, size, color, bold);
        label.Bounds = bounds;
        parent.Controls.Add(label);
        return label;
    }

    public static Button Button(string text, bool primary = false)
    {
        var button = new Button
        {
            Text = text,
            BackColor = primary ? Accent : Input,
            ForeColor = primary ? Background : Ink,
            Font = new Font("Segoe UI", 10, FontStyle.Bold),
            FlatStyle = FlatStyle.Flat,
            UseVisualStyleBackColor = false,
            Height = 38,
            Cursor = Cursors.Hand
        };
        button.FlatAppearance.BorderSize = primary ? 0 : 1;
        button.FlatAppearance.BorderColor = Line;
        button.FlatAppearance.MouseOverBackColor = primary ? Color.FromArgb(167, 148, 255) : Active;
        return button;
    }

    public static TextBox TextBox(string placeholder, int maxLength)
    {
        return new TextBox
        {
            PlaceholderText = placeholder,
            MaxLength = maxLength,
            BackColor = Input,
            ForeColor = Ink,
            BorderStyle = BorderStyle.FixedSingle,
            Font = new Font("Segoe UI", 10.5f)
        };
    }

    public static ComboBox Combo(IEnumerable<string> choices, int width)
    {
        var combo = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            FlatStyle = FlatStyle.Flat,
            BackColor = Input,
            ForeColor = Ink,
            Width = width,
            Font = new Font("Segoe UI", 10)
        };
        combo.Items.AddRange(choices.Cast<object>().ToArray());
        combo.SelectedIndex = 0;
        return combo;
    }

    public static CheckBox Check(string text) => new()
    {
        Text = text, AutoSize = true, ForeColor = Muted, BackColor = Color.Transparent,
        Font = new Font("Segoe UI", 9.5f), Cursor = Cursors.Hand
    };

    public static DataGridView Grid(params (string Text, float Weight)[] columns)
    {
        var grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            BackgroundColor = Surface,
            ForeColor = Ink,
            BorderStyle = BorderStyle.None,
            GridColor = Line,
            CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
            ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None,
            EnableHeadersVisualStyles = false,
            AllowUserToResizeRows = false,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToOrderColumns = false,
            ReadOnly = true,
            RowHeadersVisible = false,
            MultiSelect = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            ColumnHeadersHeight = 34,
            RowTemplate = { Height = 32 },
            Margin = Padding.Empty
        };
        grid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Input, ForeColor = Muted, SelectionBackColor = Input, SelectionForeColor = Muted,
            Font = new Font("Segoe UI", 9, FontStyle.Bold), Padding = new Padding(9, 0, 3, 0)
        };
        grid.DefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Surface, ForeColor = Ink, SelectionBackColor = Active, SelectionForeColor = Ink,
            Font = new Font("Segoe UI", 9.5f), Padding = new Padding(9, 0, 3, 0)
        };
        grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(29, 34, 50);
        foreach ((string title, float weight) in columns)
            grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                HeaderText = title, FillWeight = weight, MinimumWidth = 60,
                SortMode = DataGridViewColumnSortMode.NotSortable
            });
        return grid;
    }

    public static void GridRow(DataGridView grid, object item, Color status, params object[] cells)
    {
        DataGridViewRow row = grid.Rows[grid.Rows.Add(cells)];
        row.Tag = item;
        row.Cells[^1].Style.ForeColor = status;
        row.Cells[^1].Style.SelectionForeColor = status;
    }

    public static void SelectFirst(DataGridView grid, Predicate<object>? match = null)
    {
        if (grid.Rows.Count == 0)
            return;
        DataGridViewRow row = match is null ? grid.Rows[0]
            : grid.Rows.Cast<DataGridViewRow>().FirstOrDefault(row => row.Tag is object item && match(item)) ?? grid.Rows[0];
        grid.CurrentCell = row.Cells[0];
    }

    public static string Money(decimal value) => value.ToString(value % 1 == 0 ? "N0" : "N2", Russian) + " ₽";

    public static string TimeRange(DateTime startUtc, DateTime endUtc)
    {
        DateTime start = startUtc.ToLocalTime();
        DateTime end = endUtc.ToLocalTime();
        return start.ToString("dd MMM, HH:mm", Russian) + " — " +
            end.ToString(start.Date == end.Date ? "HH:mm" : "dd MMM, HH:mm", Russian);
    }

    public static void PaintArtwork(Control host, PaintEventArgs e)
    {
        Rectangle bounds = host.ClientRectangle;
        if (bounds.Width == 0 || bounds.Height == 0)
            return;

        Graphics graphics = e.Graphics;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var background = new LinearGradientBrush(bounds, Color.FromArgb(31, 29, 58),
            Color.FromArgb(64, 46, 112), 30);
        graphics.FillRectangle(background, bounds);

        int size = Math.Min(bounds.Width, bounds.Height * 2);
        int centerX = bounds.Right - size / 3;
        int centerY = bounds.Height / 2;
        using var gridLine = new Pen(Color.FromArgb(22, 207, 193, 255));
        for (int x = bounds.Right - size; x < bounds.Right; x += 24)
            graphics.DrawLine(gridLine, x, 0, x, bounds.Height);
        for (int y = 0; y < bounds.Height; y += 24)
            graphics.DrawLine(gridLine, bounds.Right - size, y, bounds.Right, y);

        for (int index = 0; index < 6; index++)
        {
            int radius = size / 7 + index * size / 13;
            using var orbit = new Pen(Color.FromArgb(66 - index * 7, 186, 161, 255), index == 0 ? 2 : 1);
            graphics.DrawEllipse(orbit, centerX - radius, centerY - radius, radius * 2, radius * 2);
        }

        using var node = new SolidBrush(Mint);
        graphics.FillEllipse(node, centerX - size / 7 - 3, centerY - 3, 6, 6);
    }
}
