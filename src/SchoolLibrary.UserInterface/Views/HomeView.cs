using SchoolLibrary.Application.Models;
using SchoolLibrary.Application.Services;

namespace SchoolLibrary.UserInterface.Views;

/// <summary>
/// Екран „Начало“: състоянието на библиотеката към днешната дата и просрочените заемания
/// (FR-08, FR-10). Изчислява се отново при всяко отваряне.
/// </summary>
public class HomeView : UserControl
{
    private const string DateFormat = "dd.MM.yyyy";

    public HomeView(LibraryService library)
    {
        Dock = DockStyle.Fill;

        var report = library.GetReport();
        var overdue = library.GetOverdueLoans();

        var tiles = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(0, 0, 0, 12) };
        tiles.Controls.Add(CreateTile("Налични", report.AvailableCopies, $"от {report.TotalCopies} екземпляра", SystemColors.ControlText));
        tiles.Controls.Add(CreateTile("Заети", report.CopiesOnLoan, $"{report.ActiveLoans} активни заемания", SystemColors.ControlText));
        tiles.Controls.Add(CreateTile("Просрочени", report.OverdueLoans, $"при {report.ReadersWithOverdueLoans} читатели", report.OverdueLoans > 0 ? Color.DarkRed : SystemColors.ControlText));
        tiles.Controls.Add(CreateTile("Неактивни", report.InactiveCopies, "бракувани или изгубени", SystemColors.GrayText));
        tiles.Controls.Add(CreateTile("Читатели", report.ActiveReaders, $"активни · {report.TotalTitles} заглавия", SystemColors.ControlText));

        var overdueTitle = new Label
        {
            Text = overdue.Count == 0 ? "Няма просрочени заемания." : $"Просрочени заемания ({overdue.Count})",
            Dock = DockStyle.Top,
            Height = 28,
            Font = new Font(SystemFonts.DefaultFont.FontFamily, 11, FontStyle.Bold),
        };

        var grid = Ui.CreateGrid();
        grid.Columns.AddRange(
            Ui.Column(nameof(OverdueRow.Reader), "Читател", 120),
            Ui.Column(nameof(OverdueRow.Title), "Книга", 130),
            Ui.Column(nameof(OverdueRow.InventoryNumber), "Инв. №", 50),
            Ui.Column(nameof(OverdueRow.DueDate), "Срок", 50),
            Ui.Column(nameof(OverdueRow.Days), "Просрочие", 50));
        grid.DefaultCellStyle.ForeColor = Color.DarkRed;
        grid.DataSource = overdue.Select(l => new OverdueRow(l)).ToList();
        grid.Visible = overdue.Count > 0;

        Controls.Add(grid);
        Controls.Add(overdueTitle);
        Controls.Add(tiles);
        Controls.Add(Ui.CreateHeader("Начало", $"Състояние на библиотеката към {report.Date.ToString(DateFormat)}."));
    }

    private static Control CreateTile(string title, int value, string note, Color valueColor)
    {
        var tile = new Panel { Width = 170, Height = 96, BorderStyle = BorderStyle.FixedSingle, Margin = new Padding(0, 0, 12, 0) };
        tile.Controls.Add(new Label { Text = note, AutoSize = true, Location = new Point(10, 68), ForeColor = SystemColors.GrayText });
        tile.Controls.Add(new Label
        {
            Text = value.ToString(),
            AutoSize = true,
            Location = new Point(8, 28),
            ForeColor = valueColor,
            Font = new Font(SystemFonts.DefaultFont.FontFamily, 20, FontStyle.Bold),
        });
        tile.Controls.Add(new Label { Text = title, AutoSize = true, Location = new Point(10, 8) });
        return tile;
    }

    private sealed class OverdueRow
    {
        private readonly LoanView _loan;

        public OverdueRow(LoanView loan) => _loan = loan;

        public string Reader => $"{_loan.ReaderName} ({_loan.ReaderCardNumber})";

        public string Title => _loan.Title;

        public string InventoryNumber => _loan.InventoryNumber;

        public string DueDate => _loan.DueDate.ToString(DateFormat);

        public string Days => $"{_loan.DaysOverdue} дни";
    }
}
