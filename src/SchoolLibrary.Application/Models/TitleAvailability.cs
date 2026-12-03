namespace SchoolLibrary.Application.Models;

/// <summary>
/// Наличност на едно заглавие: колко екземпляра има и колко от тях могат да се заемат сега.
/// Отговаря на въпроса на читателя „Имате ли …?“ (US-02).
/// </summary>
public record TitleAvailability(
    int BookId,
    string Title,
    string Author,
    string? Publisher,
    int? Year,
    int TotalCopies,
    int AvailableCopies,
    int CopiesOnLoan,
    int InactiveCopies,
    DateOnly? NearestDueDate)
{
    public bool IsAvailable => AvailableCopies > 0;
}
