namespace SchoolLibrary.Application.Models;

/// <summary>Ред в списъка с активни/просрочени заемания (FR-09).</summary>
public record LoanView(
    int LoanId,
    string ReaderName,
    string InventoryNumber,
    string Title,
    DateOnly LoanDate,
    DateOnly DueDate,
    bool IsOverdue);
