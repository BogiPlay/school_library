using SchoolLibrary.Application.Services;
using SchoolLibrary.Domain.Entities;
using SchoolLibrary.Domain.Enums;
using SchoolLibrary.UserInterface.Forms;

namespace SchoolLibrary.UserInterface.Views;

/// <summary>Екран „Читатели“ – модул „Читатели“ (US-03).</summary>
public class ReadersView : UserControl
{
    private readonly ReaderService _readers;
    private readonly LibraryService _library;

    private readonly TextBox _search = new()
    {
        Width = 360,
        PlaceholderText = "Търсене по име, читателска карта или клас",
        Margin = new Padding(0, 4, 12, 3),
    };

    private readonly DataGridView _grid = Ui.CreateGrid();
    private readonly Label _emptyMessage = new()
    {
        Text = "Няма намерени читатели.",
        Dock = DockStyle.Fill,
        TextAlign = ContentAlignment.MiddleCenter,
        Visible = false,
    };

    private readonly Label _summary = new() { Dock = DockStyle.Bottom, Height = 24, ForeColor = SystemColors.GrayText };
    private readonly Button _editButton = Ui.CreateButton("Редактирай");
    private readonly Button _toggleActiveButton = Ui.CreateButton("Деактивирай");
    private readonly Button _historyButton = Ui.CreateButton("История на заеманията");

    public ReadersView(ReaderService readers, LibraryService library)
    {
        _readers = readers;
        _library = library;
        Dock = DockStyle.Fill;

        _grid.Columns.AddRange(
            Ui.Column(nameof(Row.CardNumber), "Карта", 50),
            Ui.Column(nameof(Row.LastName), "Фамилия", 100),
            Ui.Column(nameof(Row.FirstName), "Име", 100),
            Ui.Column(nameof(Row.TypeText), "Тип", 50),
            Ui.Column(nameof(Row.SchoolClass), "Клас", 40),
            Ui.Column(nameof(Row.StatusText), "Статус", 50));
        _grid.SelectionChanged += (_, _) => UpdateButtons();
        _grid.CellDoubleClick += (_, e) =>
        {
            if (e.RowIndex >= 0)
            {
                EditSelected();
            }
        };

        var addButton = Ui.CreateButton("Нов читател");
        addButton.Click += (_, _) => AddReader();
        _editButton.Click += (_, _) => EditSelected();
        _toggleActiveButton.Click += (_, _) => ToggleActive();
        _historyButton.Click += (_, _) => ShowHistory();
        _search.TextChanged += (_, _) => Reload();

        var toolbar = Ui.CreateToolbar();
        toolbar.Controls.AddRange(new Control[] { _search, addButton, _editButton, _toggleActiveButton, _historyButton });

        var gridHost = new Panel { Dock = DockStyle.Fill };
        gridHost.Controls.Add(_grid);
        gridHost.Controls.Add(_emptyMessage);

        Controls.Add(gridHost);
        Controls.Add(_summary);
        Controls.Add(toolbar);
        Controls.Add(Ui.CreateHeader("Читатели", "Ученици и учители. Двоен клик върху ред отваря редакцията."));

        Reload();
    }

    private Row? Selected => _grid.CurrentRow?.DataBoundItem as Row;

    private void Reload(int? selectReaderId = null)
    {
        var readers = _readers.Search(_search.Text);
        _grid.DataSource = readers.Select(r => new Row(r)).ToList();

        var hasRows = readers.Count > 0;
        _grid.Visible = hasRows;
        _emptyMessage.Visible = !hasRows;
        _summary.Text = $"Показани: {readers.Count} · Активни: {readers.Count(r => r.IsActive)}";

        if (selectReaderId is { } id)
        {
            Ui.SelectRow<Row>(_grid, r => r.Reader.Id == id);
        }

        UpdateButtons();
    }

    private void UpdateButtons()
    {
        var selected = Selected;
        _editButton.Enabled = selected is not null;
        _toggleActiveButton.Enabled = selected is not null;
        _historyButton.Enabled = selected is not null;
        _toggleActiveButton.Text = selected is { Reader.IsActive: false } ? "Активирай" : "Деактивирай";
    }

    private void AddReader()
    {
        using var form = new ReaderEditForm(_readers, existing: null);
        if (form.ShowDialog(this) == DialogResult.OK)
        {
            _search.Clear();
            Reload();
            Ui.ShowInfo(this, form.SuccessMessage);
        }
    }

    private void EditSelected()
    {
        if (Selected is not { } row)
        {
            return;
        }

        using var form = new ReaderEditForm(_readers, row.Reader);
        if (form.ShowDialog(this) == DialogResult.OK)
        {
            Reload(row.Reader.Id);
        }
    }

    private void ToggleActive()
    {
        if (Selected is not { } row)
        {
            return;
        }

        var activate = !row.Reader.IsActive;
        var booksToReturn = _readers.CountActiveLoans(row.Reader.Id);
        var booksNote = booksToReturn == 0 ? string.Empty : $"\n\nВНИМАНИЕ: читателят още има {booksToReturn} книги за връщане.";
        if (!activate && MessageBox.Show(
                this,
                $"Да се деактивира ли {row.Reader.FullName} ({row.CardNumber})?\nНеактивен читател не може да получава нови книги.{booksNote}",
                "Потвърждение",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question) != DialogResult.Yes)
        {
            return;
        }

        var result = _readers.SetReaderActive(row.Reader.Id, activate);
        if (!result.Success)
        {
            Ui.ShowWarning(this, result.Message);
            return;
        }

        if (booksToReturn > 0)
        {
            Ui.ShowInfo(this, result.Message);
        }

        Reload(row.Reader.Id);
    }

    private void ShowHistory()
    {
        if (Selected is not { } row)
        {
            return;
        }

        using var form = new LoanHistoryForm(row.Reader, _library.GetReaderHistory(row.Reader.Id));
        form.ShowDialog(this);
    }

    /// <summary>Ред в таблицата – само за показване.</summary>
    private sealed class Row
    {
        public Row(Reader reader) => Reader = reader;

        public Reader Reader { get; }

        public string CardNumber => Reader.CardNumber;

        public string FirstName => Reader.FirstName;

        public string LastName => Reader.LastName;

        public string TypeText => Reader.Type == ReaderType.Teacher ? "Учител" : "Ученик";

        public string SchoolClass => Reader.SchoolClass ?? string.Empty;

        public string StatusText => Reader.IsActive ? "Активен" : "Неактивен";
    }
}
