using SchoolLibrary.Application.Models;
using SchoolLibrary.Application.Services;
using SchoolLibrary.Domain.Enums;
using SchoolLibrary.UserInterface.Forms;

namespace SchoolLibrary.UserInterface.Views;

/// <summary>Екран „Каталог“ – модул „Книги“ (US-01, US-02).</summary>
public class CatalogView : UserControl
{
    private readonly CatalogService _catalog;

    private readonly TextBox _search = new()
    {
        Width = 360,
        PlaceholderText = "Търсене по заглавие, автор или инвентарен номер",
        Margin = new Padding(0, 4, 12, 3),
    };

    private readonly DataGridView _grid = Ui.CreateGrid();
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

        _grid.Columns.AddRange(
            Ui.Column(nameof(Row.InventoryNumber), "Инв. №", 60),
            Ui.Column(nameof(Row.Title), "Заглавие", 160),
            Ui.Column(nameof(Row.Author), "Автор", 110),
            Ui.Column(nameof(Row.Publisher), "Издателство", 90),
            Ui.Column(nameof(Row.Year), "Година", 45),
            Ui.Column(nameof(Row.StatusText), "Статус", 60));
        _grid.SelectionChanged += (_, _) => UpdateButtons();
        _grid.CellDoubleClick += (_, e) =>
        {
            if (e.RowIndex >= 0)
            {
                EditSelected();
            }
        };

        var addButton = Ui.CreateButton("Нова книга");
        addButton.Click += (_, _) => AddBook();
        _addCopyButton.Click += (_, _) => AddCopy();
        _editButton.Click += (_, _) => EditSelected();
        _toggleActiveButton.Click += (_, _) => ToggleActive();
        _search.TextChanged += (_, _) => Reload();

        var toolbar = Ui.CreateToolbar();
        toolbar.Controls.AddRange(new Control[] { _search, addButton, _addCopyButton, _editButton, _toggleActiveButton });

        var gridHost = new Panel { Dock = DockStyle.Fill };
        gridHost.Controls.Add(_grid);
        gridHost.Controls.Add(_emptyMessage);

        Controls.Add(gridHost);
        Controls.Add(_summary);
        Controls.Add(toolbar);
        Controls.Add(Ui.CreateHeader("Каталог", "Книги и физически екземпляри. Двоен клик върху ред отваря редакцията."));

        Reload();
    }

    private Row? Selected => _grid.CurrentRow?.DataBoundItem as Row;

    private void Reload(int? selectCopyId = null)
    {
        var items = _catalog.Search(_search.Text);
        _grid.DataSource = items.Select(i => new Row(i)).ToList();

        var hasRows = items.Count > 0;
        _grid.Visible = hasRows;
        _emptyMessage.Visible = !hasRows;

        var all = string.IsNullOrWhiteSpace(_search.Text) ? items : _catalog.Search(null);
        _summary.Text = $"Показани: {items.Count} · Общо екземпляри: {all.Count} · " +
                        $"Налични: {all.Count(i => i.Status == CopyStatus.Available)} · " +
                        $"Заети: {all.Count(i => i.Status == CopyStatus.OnLoan)}";

        if (selectCopyId is { } id)
        {
            Ui.SelectRow<Row>(_grid, r => r.Item.BookCopyId == id);
        }

        UpdateButtons();
    }

    private void UpdateButtons()
    {
        var selected = Selected;
        _addCopyButton.Enabled = selected is not null;
        _editButton.Enabled = selected is not null;
        _toggleActiveButton.Enabled = selected is not null;
        _toggleActiveButton.Text = selected?.Item.Status == CopyStatus.Inactive ? "Активирай" : "Деактивирай";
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
        if (Selected is not { } row)
        {
            return;
        }

        using var form = new AddCopyForm(_catalog, row.Item);
        if (form.ShowDialog(this) == DialogResult.OK)
        {
            Reload(row.Item.BookCopyId);
            Ui.ShowInfo(this, form.SuccessMessage);
        }
    }

    private void EditSelected()
    {
        if (Selected is not { } row)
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
        if (Selected is not { } row)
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

    /// <summary>Ред в таблицата – само за показване.</summary>
    private sealed class Row
    {
        public Row(CatalogItem item) => Item = item;

        public CatalogItem Item { get; }

        public string InventoryNumber => Item.InventoryNumber;

        public string Title => Item.Title;

        public string Author => Item.Author;

        public string Publisher => Item.Publisher ?? string.Empty;

        public string Year => Item.Year?.ToString() ?? string.Empty;

        public string StatusText => Item.Status switch
        {
            CopyStatus.Available => "Наличен",
            CopyStatus.OnLoan => "Зает",
            CopyStatus.Inactive => "Неактивен",
            _ => string.Empty,
        };
    }
}
