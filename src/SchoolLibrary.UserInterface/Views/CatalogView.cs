using SchoolLibrary.Application.Models;
using SchoolLibrary.Application.Services;
using SchoolLibrary.Domain.Enums;
using SchoolLibrary.UserInterface.Forms;

namespace SchoolLibrary.UserInterface.Views;

/// <summary>
/// Екран „Каталог“ – модул „Книги“ (US-01, US-02). Два изгледа:
/// <list type="bullet">
/// <item>„По заглавия“ – наличност на всяко заглавие (колко екземпляра са свободни);</item>
/// <item>„По екземпляри“ – всеки физически екземпляр с инвентарен номер и статус.</item>
/// </list>
/// </summary>
public class CatalogView : UserControl
{
    private const string DateFormat = "dd.MM.yyyy";

    private readonly CatalogService _catalog;

    private readonly TextBox _search = new()
    {
        Width = 340,
        PlaceholderText = "Заглавие, автор или инвентарен номер",
        Margin = new Padding(0, 4, 12, 3),
    };

    private readonly RadioButton _byTitleMode = new() { Text = "По заглавия", AutoSize = true, Margin = new Padding(0, 6, 6, 3) };
    private readonly RadioButton _byCopyMode = new() { Text = "По екземпляри", AutoSize = true, Margin = new Padding(0, 6, 12, 3), Checked = true };

    private readonly DataGridView _copyGrid = Ui.CreateGrid();
    private readonly DataGridView _titleGrid = Ui.CreateGrid();
    private readonly Label _emptyMessage = new()
    {
        Text = "Няма намерени книги.",
        Dock = DockStyle.Fill,
        TextAlign = ContentAlignment.MiddleCenter,
        Visible = false,
    };

    private readonly Label _summary = new() { Dock = DockStyle.Bottom, Height = 24, ForeColor = SystemColors.GrayText };
    private readonly Button _addCopyButton = Ui.CreateButton("Добави екземпляр");
    private readonly Button _editButton = Ui.CreateButton("Редактирай");
    private readonly Button _toggleActiveButton = Ui.CreateButton("Деактивирай");

    public CatalogView(CatalogService catalog)
    {
        _catalog = catalog;
        Dock = DockStyle.Fill;

        _copyGrid.Columns.AddRange(
            Ui.Column(nameof(CopyRow.InventoryNumber), "Инв. №", 60),
            Ui.Column(nameof(CopyRow.Title), "Заглавие", 160),
            Ui.Column(nameof(CopyRow.Author), "Автор", 110),
            Ui.Column(nameof(CopyRow.Publisher), "Издателство", 80),
            Ui.Column(nameof(CopyRow.Year), "Година", 40),
            Ui.Column(nameof(CopyRow.StatusText), "Статус", 90));
        _copyGrid.SelectionChanged += (_, _) => UpdateButtons();
        _copyGrid.CellDoubleClick += (_, e) =>
        {
            if (e.RowIndex >= 0)
            {
                EditSelected();
            }
        };
        _copyGrid.CellFormatting += (_, e) => ColorRow(_copyGrid, e, row => row is CopyRow { Item.IsOverdue: true }, row => row is CopyRow { Item.Status: CopyStatus.Inactive });

        _titleGrid.Columns.AddRange(
            Ui.Column(nameof(TitleRow.Title), "Заглавие", 170),
            Ui.Column(nameof(TitleRow.Author), "Автор", 110),
            Ui.Column(nameof(TitleRow.Year), "Година", 40),
            Ui.Column(nameof(TitleRow.Availability), "Наличност", 90),
            Ui.Column(nameof(TitleRow.Details), "Подробно", 120));
        _titleGrid.SelectionChanged += (_, _) => UpdateButtons();
        _titleGrid.CellDoubleClick += (_, e) =>
        {
            if (e.RowIndex >= 0)
            {
                ShowCopiesOfSelectedTitle();
            }
        };
        _titleGrid.CellFormatting += (_, e) => ColorRow(_titleGrid, e, _ => false, row => row is TitleRow { Item.IsAvailable: false });

        var addButton = Ui.CreateButton("Нова книга");
        addButton.Click += (_, _) => AddBook();
        _addCopyButton.Click += (_, _) => AddCopy();
        _editButton.Click += (_, _) => EditSelected();
        _toggleActiveButton.Click += (_, _) => ToggleActive();
        _search.TextChanged += (_, _) => Reload();
        _byTitleMode.CheckedChanged += (_, _) => Reload();

        var toolbar = Ui.CreateToolbar();
        toolbar.Controls.AddRange(new Control[] { _search, _byTitleMode, _byCopyMode, addButton, _addCopyButton, _editButton, _toggleActiveButton });

        var gridHost = new Panel { Dock = DockStyle.Fill };
        gridHost.Controls.Add(_copyGrid);
        gridHost.Controls.Add(_titleGrid);
        gridHost.Controls.Add(_emptyMessage);

        Controls.Add(gridHost);
        Controls.Add(_summary);
        Controls.Add(toolbar);
        Controls.Add(Ui.CreateHeader("Каталог", "Търсене по заглавие, автор или инвентарен номер – може и с няколко думи („вазов игото“)."));

        Reload();
    }

    private bool TitleMode => _byTitleMode.Checked;

    private CopyRow? SelectedCopy => _copyGrid.CurrentRow?.DataBoundItem as CopyRow;

    private TitleRow? SelectedTitle => _titleGrid.CurrentRow?.DataBoundItem as TitleRow;

    private void Reload(int? selectCopyId = null)
    {
        int count;
        if (TitleMode)
        {
            var titles = _catalog.SearchTitles(_search.Text);
            _titleGrid.DataSource = titles.Select(t => new TitleRow(t)).ToList();
            count = titles.Count;
            _summary.Text = $"Заглавия: {titles.Count} · от тях с поне един наличен екземпляр: {titles.Count(t => t.IsAvailable)}";
        }
        else
        {
            var items = _catalog.Search(_search.Text);
            _copyGrid.DataSource = items.Select(i => new CopyRow(i)).ToList();
            count = items.Count;
            _summary.Text = $"Екземпляри: {items.Count} · Налични: {items.Count(i => i.Status == CopyStatus.Available)} · " +
                            $"Заети: {items.Count(i => i.Status == CopyStatus.OnLoan)} · Просрочени: {items.Count(i => i.IsOverdue)}";

            if (selectCopyId is { } id)
            {
                Ui.SelectRow<CopyRow>(_copyGrid, r => r.Item.BookCopyId == id);
            }
        }

        _titleGrid.Visible = TitleMode && count > 0;
        _copyGrid.Visible = !TitleMode && count > 0;
        _emptyMessage.Visible = count == 0;
        UpdateButtons();
    }

    private void UpdateButtons()
    {
        var copy = TitleMode ? null : SelectedCopy;
        var hasBook = TitleMode ? SelectedTitle is not null : copy is not null;

        _addCopyButton.Enabled = hasBook;
        _editButton.Enabled = copy is not null;
        _toggleActiveButton.Enabled = copy is not null;
        _toggleActiveButton.Text = copy?.Item.Status == CopyStatus.Inactive ? "Активирай" : "Деактивирай";
    }

    /// <summary>От изгледа „По заглавия“ – показва екземплярите на избраното заглавие.</summary>
    private void ShowCopiesOfSelectedTitle()
    {
        if (SelectedTitle is not { } title)
        {
            return;
        }

        _byCopyMode.Checked = true;
        _search.Text = title.Item.Title;
    }

    private void AddBook()
    {
        using var form = new BookEditForm(_catalog, existing: null);
        if (form.ShowDialog(this) == DialogResult.OK)
        {
            _search.Clear();
            Reload();
            Ui.ShowInfo(this, form.SuccessMessage);
        }
    }

    private void AddCopy()
    {
        int bookId;
        string title;
        string author;
        if (TitleMode && SelectedTitle is { } selectedTitle)
        {
            (bookId, title, author) = (selectedTitle.Item.BookId, selectedTitle.Item.Title, selectedTitle.Item.Author);
        }
        else if (!TitleMode && SelectedCopy is { } selectedCopy)
        {
            (bookId, title, author) = (selectedCopy.Item.BookId, selectedCopy.Item.Title, selectedCopy.Item.Author);
        }
        else
        {
            return;
        }

        using var form = new AddCopyForm(_catalog, bookId, title, author);
        if (form.ShowDialog(this) == DialogResult.OK)
        {
            Reload(SelectedCopy?.Item.BookCopyId);
            Ui.ShowInfo(this, form.SuccessMessage);
        }
    }

    private void EditSelected()
    {
        if (TitleMode || SelectedCopy is not { } row)
        {
            return;
        }

        using var form = new BookEditForm(_catalog, row.Item);
        if (form.ShowDialog(this) == DialogResult.OK)
        {
            Reload(row.Item.BookCopyId);
        }
    }

    private void ToggleActive()
    {
        if (TitleMode || SelectedCopy is not { } row)
        {
            return;
        }

        var activate = row.Item.Status == CopyStatus.Inactive;
        if (!activate && MessageBox.Show(
                this,
                $"Да се деактивира ли екземпляр {row.InventoryNumber} („{row.Title}“)?\nНеактивен екземпляр не може да се заема, но историята му се пази.",
                "Потвърждение",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question) != DialogResult.Yes)
        {
            return;
        }

        var result = _catalog.SetCopyActive(row.Item.BookCopyId, activate);
        if (!result.Success)
        {
            Ui.ShowWarning(this, result.Message);
            return;
        }

        Reload(row.Item.BookCopyId);
    }

    private static void ColorRow(DataGridView grid, DataGridViewCellFormattingEventArgs e, Func<object?, bool> isWarning, Func<object?, bool> isMuted)
    {
        if (e.RowIndex < 0 || e.CellStyle is null)
        {
            return;
        }

        var row = grid.Rows[e.RowIndex].DataBoundItem;
        if (isWarning(row))
        {
            e.CellStyle.ForeColor = Color.DarkRed;
        }
        else if (isMuted(row))
        {
            e.CellStyle.ForeColor = SystemColors.GrayText;
        }
    }

    /// <summary>Ред в изгледа „По екземпляри“.</summary>
    private sealed class CopyRow
    {
        public CopyRow(CatalogItem item) => Item = item;

        public CatalogItem Item { get; }

        public string InventoryNumber => Item.InventoryNumber;

        public string Title => Item.Title;

        public string Author => Item.Author;

        public string Publisher => Item.Publisher ?? string.Empty;

        public string Year => Item.Year?.ToString() ?? string.Empty;

        public string StatusText => Item.Status switch
        {
            CopyStatus.Available => "Наличен",
            CopyStatus.OnLoan when Item.IsOverdue => $"Просрочен (срок {Item.DueDate?.ToString(DateFormat)})",
            CopyStatus.OnLoan => $"Зает до {Item.DueDate?.ToString(DateFormat)}",
            CopyStatus.Inactive => "Неактивен",
            _ => string.Empty,
        };
    }

    /// <summary>Ред в изгледа „По заглавия“.</summary>
    private sealed class TitleRow
    {
        public TitleRow(TitleAvailability item) => Item = item;

        public TitleAvailability Item { get; }

        public string Title => Item.Title;

        public string Author => Item.Author;

        public string Year => Item.Year?.ToString() ?? string.Empty;

        public string Availability => Item.IsAvailable
            ? $"Налична ({Item.AvailableCopies} от {Item.TotalCopies})"
            : "Няма налични";

        public string Details
        {
            get
            {
                var parts = new List<string>();
                if (Item.CopiesOnLoan > 0)
                {
                    parts.Add($"заети: {Item.CopiesOnLoan}");
                }

                if (Item.InactiveCopies > 0)
                {
                    parts.Add($"неактивни: {Item.InactiveCopies}");
                }

                if (!Item.IsAvailable && Item.NearestDueDate is { } due)
                {
                    parts.Add($"очаква се до {due.ToString(DateFormat)}");
                }

                return string.Join(", ", parts);
            }
        }
    }
}
