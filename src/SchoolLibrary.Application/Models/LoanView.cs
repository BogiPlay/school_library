namespace SchoolLibrary.Application.Models;

/// <summary>Ред в списъка със заемания (FR-09) – съдържа данните за читателя и книгата.</summary>
public record LoanView(
    int LoanId,
    int ReaderId,
    string ReaderCardNumber,
    string ReaderName,
    int BookCopyId,
    string InventoryNumber,
    string Title,
    string Author,
    DateOnly LoanDate,
    DateOnly DueDate,
    DateOnly? ReturnDate,
    bool IsOverdue,
    int DaysOverdue)
{
    public bool IsActive => ReturnDate is null;
}
