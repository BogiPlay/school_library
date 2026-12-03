namespace SchoolLibrary.Application.Models;

/// <summary>Обобщена справка за фонда (FR-10). Един екземпляр се брои само в една група.</summary>
public record LibraryReport(
    int AvailableCopies,
    int CopiesOnLoan,
    int OverdueLoans);
