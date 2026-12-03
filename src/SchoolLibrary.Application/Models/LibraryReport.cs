namespace SchoolLibrary.Application.Models;

/// <summary>
/// Обобщена справка за фонда (FR-10). Всеки екземпляр се брои точно в една от групите
/// „наличен“, „зает“ и „неактивен“, затова сборът им е равен на <see cref="TotalCopies"/>.
/// </summary>
public record LibraryReport(
    DateOnly Date,
    int TotalTitles,
    int TotalCopies,
    int AvailableCopies,
    int CopiesOnLoan,
    int InactiveCopies,
    int ActiveLoans,
    int OverdueLoans,
    int ActiveReaders,
    int ReadersWithOverdueLoans);
