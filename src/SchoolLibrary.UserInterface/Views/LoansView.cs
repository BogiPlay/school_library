using SchoolLibrary.Application.Models;
using SchoolLibrary.Application.Services;
using SchoolLibrary.Domain.Entities;
using SchoolLibrary.Domain.Enums;

namespace SchoolLibrary.UserInterface.Views;

/// <summary>
/// Екран „Заемания“ (UC-01, UC-02). Заемането и връщането са в отделни табове
/// с различни заглавия и бутони, за да не се объркват (решение от Спринт 3).
/// </summary>
public class LoansView : UserControl
{
    private const string DateFormat = "dd.MM.yyyy";

    private readonly LibraryService _library;
    private readonly CatalogService _catalog;
    private readonly ReaderService _readers;

    // --- Ново заемане ---
    private readonly TextBox _readerSearch = new() { Dock = DockStyle.Top, PlaceholderText = "Име, читателска карта или клас" };
    private readonly DataGridView _readerGrid = Ui.CreateGrid();
    private readonly TextBox _copySearch = new() { Dock = DockStyle.Top, PlaceholderText = "Заглавие, автор или инвентарен номер" };
    private readonly DataGridView _copyGrid = Ui.CreateGrid();
    private readonly Label _preview = new() { Dock = DockStyle.Fill, Padding = new Padding(8), Font = new Font(SystemFonts.DefaultFont.FontFamily, 10) };
    private readonly Button _lendButton = Ui.CreateButton("Потвърди заемане");

    // --- Приемане на връщане ---
    private readonly TextBox _loanSearch = new()
    {
        Width = 360,
        PlaceholderText = "Инвентарен номер, читател или заглавие",
        Margin = new Padding(0, 4, 12, 3),
    };

    private readonly DataGridView _loanGrid = Ui.CreateGrid();
    private readonly Label _noLoans = new()
    {
        Text = "Няма активни заемания.",
        Dock = DockStyle.Fill,
        TextAlign = ContentAlignment.MiddleCenter,
        Visible = false,
    };

    private readonly Label _loanSummary = new() { Dock = DockStyle.Bottom, Height = 24, ForeColor = SystemColors.GrayText };
    private readonly Button _returnButton = Ui.CreateButton("Потвърди връщане");

    public LoansView(LibraryService library, CatalogService catalog, ReaderService readers)
    {
        _library = library;
        _catalog = catalog;
        _readers = readers;
        Dock = DockStyle.Fill;

        var tabs = new TabControl { Dock = DockStyle.Fill, Padding = new Point(16, 6) };
        tabs.TabPages.Add(CreateLendTab());
        tabs.TabPages.Add(CreateReturnTab());
        tabs.SelectedIndexChanged += (_, _) => ReloadAll();

        Controls.Add(tabs);
        Controls.Add(Ui.CreateHeader("Заемания", "Ново заемане на наличен екземпляр и приемане на върната книга."));

        ReloadAll();
    }

    // ======================== Ново заемане ========================

    private TabPage CreateLendTab()
    {
        _readerGrid.Columns.AddRange(
            Ui.Column(nameof(ReaderRow.CardNumber), "Карта", 45),
            Ui.Column(nameof(ReaderRow.Name), "Читател", 120),
            Ui.Column(nameof(ReaderRow.Info), "Клас", 45));

        _copyGrid.Columns.AddRange(
            Ui.Column(nameof(CopyRow.InventoryNumber), "Инв. №", 55),
            Ui.Column(nameof(CopyRow.Title), "Заглавие", 130),
            Ui.Column(nameof(CopyRow.Author), "Автор", 90));

        _readerSearch.TextChanged += (_, _) => ReloadReaders();
        _copySearch.TextChanged += (_, _) => ReloadCopies();
        _readerGrid.SelectionChanged += (_, _) => UpdatePreview();
        _copyGrid.SelectionChanged += (_, _) => UpdatePreview();
        _lendButton.Click += (_, _) => Lend();

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, Padding = new Padding(4) };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 130));

        layout.Controls.Add(CreatePicker("1. Изберете читател (само активни)", _readerSearch, _readerGrid), 0, 0);
        layout.Controls.Add(CreatePicker("2. Изберете наличен екземпляр", _copySearch, _copyGrid), 1, 0);

        var confirmPanel = new Panel { Dock = DockStyle.Fill, BorderStyle = BorderStyle.FixedSingle };
        var buttonHost = new FlowLayoutPanel { Dock = DockStyle.Right, AutoSize = true, FlowDirection = FlowDirection.TopDown, Padding = new Padding(8) };
        buttonHost.Controls.Add(_lendButton);
        confirmPanel.Controls.Add(_preview);
        confirmPanel.Controls.Add(buttonHost);
        layout.Controls.Add(confirmPanel, 0, 1);
        layout.SetColumnSpan(confirmPanel, 2);

        var page = new TabPage("Ново заемане");
        page.Controls.Add(layout);
        return page;
    }

    private static Control CreatePicker(string title, TextBox search, DataGridView grid)
    {
        var panel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(4) };
        panel.Controls.Add(grid);
        panel.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 6 });
        panel.Controls.Add(search);
        panel.Controls.Add(new Label { Text = title, Dock = DockStyle.Top, Height = 24, Font = new Font(SystemFonts.DefaultFont, FontStyle.Bold) });
        return panel;
    }

    private void ReloadReaders(int? selectReaderId = null)
    {
        var readers = _readers.Search(_readerSearch.Text).Where(r => r.IsActive).Select(r => new ReaderRow(r)).ToList();
        _readerGrid.DataSource = readers;
        if (selectReaderId is { } id)
        {
            Ui.SelectRow<ReaderRow>(_readerGrid, r => r.Reader.Id == id);
        }

        UpdatePreview();
    }

    private void ReloadCopies()
    {
        // Показват се само наличните екземпляри (UC-01, A1). Услугата проверява отново при запис.
        _copyGrid.DataSource = _catalog.Search(_copySearch.Text)
            .Where(c => c.Status == CopyStatus.Available)
            .Select(c => new CopyRow(c))
            .ToList();
        UpdatePreview();
    }

    private ReaderRow? SelectedReader => _readerGrid.CurrentRow?.DataBoundItem as ReaderRow;

    private CopyRow? SelectedCopy => _copyGrid.CurrentRow?.DataBoundItem as CopyRow;

    /// <summary>Показва какво ще бъде записано или защо заемането не е позволено (UC-01, стъпки 7–8).</summary>
    private void UpdatePreview()
    {
        _lendButton.Enabled = false;

        if (SelectedReader is not { } reader || SelectedCopy is not { } copy)
        {
            _preview.ForeColor = SystemColors.GrayText;
            _preview.Text = "Изберете читател и екземпляр. Тук ще видите крайния срок преди потвърждението.";
            return;
        }

        var result = _library.PreviewLoan(reader.Reader.Id, copy.Item.BookCopyId);
        if (!result.Success)
        {
            _preview.ForeColor = Color.DarkRed;
            _preview.Text = "Заемането не е възможно:\n" + result.Message;
            return;
        }

        var p = result.Value!;
        _preview.ForeColor = SystemColors.ControlText;
        _preview.Text =
            $"Читател:  {p.ReaderName} ({p.ReaderCardNumber})\n" +
            $"Книга:    „{p.Title}“, инв. № {p.InventoryNumber}\n" +
            $"Дата:     {p.LoanDate.ToString(DateFormat)}\n" +
            $"Срок:     {p.DueDate.ToString(DateFormat)} ({_library.Rules.LoanPeriodDays} дни)";
        _lendButton.Enabled = true;
    }

    private void Lend()
    {
        if (SelectedReader is not { } reader || SelectedCopy is not { } copy)
        {
            return;
        }

        var result = _library.LendCopy(reader.Reader.Id, copy.Item.BookCopyId);
        if (!result.Success)
        {
            Ui.ShowWarning(this, result.Message);
            UpdatePreview();
            return;
        }

        Ui.ShowInfo(this, result.Message);
        _copySearch.Clear();
        ReloadCopies();
        ReloadReaders(reader.Reader.Id);
    }

    // ======================== Приемане на връщане ========================

    private TabPage CreateReturnTab()
    {
        _loanGrid.Columns.AddRange(
            Ui.Column(nameof(LoanRow.InventoryNumber), "Инв. №", 55),
            Ui.Column(nameof(LoanRow.Title), "Заглавие", 130),
            Ui.Column(nameof(LoanRow.Reader), "Читател", 110),
            Ui.Column(nameof(LoanRow.LoanDate), "Заета на", 55),
            Ui.Column(nameof(LoanRow.DueDate), "Срок", 55),
            Ui.Column(nameof(LoanRow.State), "Състояние", 75));
        _loanGrid.CellFormatting += (_, e) =>
        {
            if (e.RowIndex >= 0 && _loanGrid.Rows[e.RowIndex].DataBoundItem is LoanRow { Loan.IsOverdue: true } && e.CellStyle is not null)
            {
                e.CellStyle.ForeColor = Color.DarkRed;
            }
        };
        _loanGrid.SelectionChanged += (_, _) => _returnButton.Enabled = SelectedLoan is not null;
        _loanGrid.CellDoubleClick += (_, e) =>
        {
            if (e.RowIndex >= 0)
            {
                Return();
            }
        };
        _loanSearch.TextChanged += (_, _) => ReloadLoans();
        _returnButton.Click += (_, _) => Return();

        var toolbar = Ui.CreateToolbar();
        toolbar.Controls.AddRange(new Control[] { _loanSearch, _returnButton });

        var gridHost = new Panel { Dock = DockStyle.Fill };
        gridHost.Controls.Add(_loanGrid);
        gridHost.Controls.Add(_noLoans);

        var page = new TabPage("Приемане на връщане") { Padding = new Padding(8) };
        page.Controls.Add(gridHost);
        page.Controls.Add(_loanSummary);
        page.Controls.Add(toolbar);
        return page;
    }

    private LoanRow? SelectedLoan => _loanGrid.CurrentRow?.DataBoundItem as LoanRow;

    private void ReloadLoans()
    {
        var loans = _library.GetActiveLoans(_loanSearch.Text);
        _loanGrid.DataSource = loans.Select(l => new LoanRow(l)).ToList();

        var hasRows = loans.Count > 0;
        _loanGrid.Visible = hasRows;
        _noLoans.Text = string.IsNullOrWhiteSpace(_loanSearch.Text)
            ? "Няма активни заемания."
            : "Няма активно заемане, което да отговаря на търсенето.";
        _noLoans.Visible = !hasRows;

        var all = _library.GetActiveLoans();
        _loanSummary.Text = $"Активни заемания: {all.Count} · Просрочени: {all.Count(l => l.IsOverdue)}";
        _returnButton.Enabled = SelectedLoan is not null;
    }

    /// <summary>UC-02: показва читателя и екземпляра за проверка, после приключва заемането.</summary>
    private void Return()
    {
        if (SelectedLoan is not { } row)
        {
            return;
        }

        var loan = row.Loan;
        var lateNote = loan.IsOverdue ? $"\n\nВНИМАНИЕ: просрочена с {loan.DaysOverdue} дни." : string.Empty;
        var confirm = MessageBox.Show(
            this,
            $"Потвърдете, че книгата в ръцете ви е:\n\n" +
            $"„{loan.Title}“, инв. № {loan.InventoryNumber}\n" +
            $"Заета от: {loan.ReaderName} ({loan.ReaderCardNumber})\n" +
            $"Срок: {loan.DueDate.ToString(DateFormat)}{lateNote}",
            "Приемане на връщане",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);
        if (confirm != DialogResult.Yes)
        {
            return;
        }

        var result = _library.ReturnCopy(loan.LoanId);
        if (!result.Success)
        {
            Ui.ShowWarning(this, result.Message);
        }
        else
        {
            Ui.ShowInfo(this, result.Message);
            _loanSearch.Clear();
        }

        ReloadLoans();
    }

    private void ReloadAll()
    {
        ReloadReaders(SelectedReader?.Reader.Id);
        ReloadCopies();
        ReloadLoans();
    }

    // ======================== Редове за таблиците ========================

    private sealed class ReaderRow
    {
        public ReaderRow(Reader reader) => Reader = reader;

        public Reader Reader { get; }

        public string CardNumber => Reader.CardNumber;

        public string Name => Reader.FullName;

        public string Info => Reader.Type == ReaderType.Teacher ? "учител" : Reader.SchoolClass ?? string.Empty;
    }

    private sealed class CopyRow
    {
        public CopyRow(CatalogItem item) => Item = item;

        public CatalogItem Item { get; }

        public string InventoryNumber => Item.InventoryNumber;

        public string Title => Item.Title;

        public string Author => Item.Author;
    }

    private sealed class LoanRow
    {
        public LoanRow(LoanView loan) => Loan = loan;

        public LoanView Loan { get; }

        public string InventoryNumber => Loan.InventoryNumber;

        public string Title => Loan.Title;

        public string Reader => $"{Loan.ReaderName} ({Loan.ReaderCardNumber})";

        public string LoanDate => Loan.LoanDate.ToString(DateFormat);

        public string DueDate => Loan.DueDate.ToString(DateFormat);

        public string State => Loan.IsOverdue ? $"Просрочена с {Loan.DaysOverdue} дни" : "В срок";
    }
}
