namespace SchoolLibrary.Application.Models;

/// <summary>
/// Какво ще бъде записано при потвърждаване на заемането – показва се на
/// библиотекаря преди окончателното потвърждение (UC-01, стъпка 8).
/// </summary>
public record LoanPreview(
    string ReaderName,
    string ReaderCardNumber,
    string InventoryNumber,
    string Title,
    DateOnly LoanDate,
    DateOnly DueDate);
