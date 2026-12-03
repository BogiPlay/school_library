namespace SchoolLibrary.UserInterface.Views;

/// <summary>Общи елементи за екраните, за да изглеждат еднакво.</summary>
internal static class Ui
{
    public static Panel CreateHeader(string title, string description)
    {
        var panel = new Panel { Dock = DockStyle.Top, Height = 64 };
        panel.Controls.Add(new Label
        {
            Text = description,
            AutoSize = true,
            ForeColor = SystemColors.GrayText,
            Location = new Point(0, 36),
        });
        panel.Controls.Add(new Label
        {
            Text = title,
            AutoSize = true,
            Font = new Font(SystemFonts.DefaultFont.FontFamily, 16, FontStyle.Bold),
            Location = new Point(0, 0),
        });
        return panel;
    }

    public static FlowLayoutPanel CreateToolbar() => new()
    {
        Dock = DockStyle.Top,
        AutoSize = true,
        WrapContents = true,
        Padding = new Padding(0, 0, 0, 8),
    };

    public static Button CreateButton(string text) => new()
    {
        Text = text,
        AutoSize = true,
        Height = 30,
        Padding = new Padding(6, 0, 6, 0),
    };

    public static DataGridView CreateGrid() => new()
    {
        Dock = DockStyle.Fill,
        ReadOnly = true,
        AllowUserToAddRows = false,
        AllowUserToDeleteRows = false,
        AllowUserToResizeRows = false,
        AutoGenerateColumns = false,
        MultiSelect = false,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        RowHeadersVisible = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        BackgroundColor = SystemColors.Window,
    };

    public static DataGridViewTextBoxColumn Column(string propertyName, string header, float fillWeight = 100) => new()
    {
        DataPropertyName = propertyName,
        HeaderText = header,
        FillWeight = fillWeight,
        SortMode = DataGridViewColumnSortMode.NotSortable,
    };

    /// <summary>Избира реда, чийто ключ съвпада, напр. след обновяване на списъка.</summary>
    public static void SelectRow<T>(DataGridView grid, Func<T, bool> match) where T : class
    {
        foreach (DataGridViewRow row in grid.Rows)
        {
            if (row.DataBoundItem is T item && match(item))
            {
                row.Selected = true;
                grid.CurrentCell = row.Cells[0];
                return;
            }
        }
    }

    public static void ShowInfo(IWin32Window owner, string message)
    {
        if (!string.IsNullOrWhiteSpace(message))
        {
            MessageBox.Show(owner, message, "Училищна библиотека", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    public static void ShowWarning(IWin32Window owner, string message) =>
        MessageBox.Show(owner, message, "Операцията не е изпълнена", MessageBoxButtons.OK, MessageBoxIcon.Warning);
}
