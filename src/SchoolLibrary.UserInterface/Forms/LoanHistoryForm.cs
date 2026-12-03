using SchoolLibrary.Application.Models;
using SchoolLibrary.Domain.Entities;
using SchoolLibrary.UserInterface.Views;

namespace SchoolLibrary.UserInterface.Forms;

/// <summary>История на заеманията на читател – активни и върнати (FR-07, BR-09).</summary>
public class LoanHistoryForm : Form
{
    private const string DateFormat = "dd.MM.yyyy";

    public LoanHistoryForm(Reader reader, IReadOnlyList<LoanView> history)
    {
        Text = $"История на заеманията – {reader.FullName} ({reader.CardNumber})";
        Size = new Size(760, 420);
        StartPosition = FormStartPosition.CenterParent;
        MinimizeBox = false;
        ShowInTaskbar = false;

        var grid = Ui.CreateGrid();
        grid.Columns.AddRange(
            Ui.Column(nameof(Row.InventoryNumber), "Инв. №", 55),
            Ui.Column(nameof(Row.Title), "Заглавие", 150),
            Ui.Column(nameof(Row.LoanDate), "Заета на", 60),
            Ui.Column(nameof(Row.DueDate), "Срок", 60),
            Ui.Column(nameof(Row.ReturnDate), "Върната на", 60),
            Ui.Column(nameof(Row.State), "Състояние", 80));
        grid.DataSource = history.Select(h => new Row(h)).ToList();

        var summary = new Label
        {
            Dock = DockStyle.Bottom,
            Height = 24,
            ForeColor = SystemColors.GrayText,
            Text = history.Count == 0
                ? "Читателят все още няма заемания."
                : $"Общо: {history.Count} · Активни: {history.Count(h => h.IsActive)} · Просрочени: {history.Count(h => h.IsOverdue)}",
        };

        Controls.Add(grid);
        Controls.Add(summary);
    }

    private sealed class Row
    {
        private readonly LoanView _loan;

        public Row(LoanView loan) => _loan = loan;

        public string InventoryNumber => _loan.InventoryNumber;

        public string Title => _loan.Title;

        public string LoanDate => _loan.LoanDate.ToString(DateFormat);

        public string DueDate => _loan.DueDate.ToString(DateFormat);

        public string ReturnDate => _loan.ReturnDate?.ToString(DateFormat) ?? string.Empty;

        public string State => _loan.IsActive
            ? (_loan.IsOverdue ? $"Просрочена с {_loan.DaysOverdue} дни" : "При читателя")
            : "Върната";
    }
}
