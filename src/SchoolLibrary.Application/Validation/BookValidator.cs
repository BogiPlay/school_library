using System.Text.RegularExpressions;
using SchoolLibrary.Domain.Entities;

namespace SchoolLibrary.Application.Validation;

/// <summary>Проверки и нормализиране на данните за книги и екземпляри (FR-01, FR-02, FR-11).</summary>
public static class BookValidator
{
    public const int TitleMaxLength = 200;
    public const int AuthorMaxLength = 150;
    public const int PublisherMaxLength = 150;
    public const int InventoryNumberMaxLength = 20;
    public const int FirstPrintingYear = 1450;

    /// <summary>Букви (латиница/кирилица), цифри, тире и наклонена черта, без интервали. Напр. „INV-0001“, „2024/15“.</summary>
    private static readonly Regex InventoryNumberPattern = new(@"^[\p{L}0-9\-/]+$", RegexOptions.Compiled);

    /// <summary>Връща копие с премахнати излишни интервали; празно издателство става null.</summary>
    public static Book Normalize(Book book)
    {
        var copy = book.Clone();
        copy.Title = Text.Clean(book.Title);
        copy.Author = Text.Clean(book.Author);
        copy.Publisher = Text.CleanOptional(book.Publisher);
        return copy;
    }

    public static string NormalizeInventoryNumber(string? inventoryNumber) =>
        (inventoryNumber ?? string.Empty).Trim().ToUpperInvariant();

    /// <summary>Валидира вече нормализирана книга. Празен списък = валидна.</summary>
    public static List<string> Validate(Book book, int currentYear)
    {
        var errors = new List<string>();

        if (book.Title.Length == 0)
        {
            errors.Add("Заглавието е задължително.");
        }
        else if (book.Title.Length > TitleMaxLength)
        {
            errors.Add($"Заглавието може да е най-много {TitleMaxLength} символа.");
        }

        if (book.Author.Length == 0)
        {
            errors.Add("Авторът е задължителен.");
        }
        else if (book.Author.Length > AuthorMaxLength)
        {
            errors.Add($"Авторът може да е най-много {AuthorMaxLength} символа.");
        }

        if (book.Publisher is { Length: > PublisherMaxLength })
        {
            errors.Add($"Издателството може да е най-много {PublisherMaxLength} символа.");
        }

        if (book.Year is { } year && (year < FirstPrintingYear || year > currentYear + 1))
        {
            errors.Add($"Годината на издаване трябва да е между {FirstPrintingYear} и {currentYear + 1}.");
        }

        return errors;
    }

    /// <summary>Валидира вече нормализиран инвентарен номер (без проверката за уникалност).</summary>
    public static List<string> ValidateInventoryNumber(string inventoryNumber)
    {
        var errors = new List<string>();

        if (inventoryNumber.Length == 0)
        {
            errors.Add("Инвентарният номер е задължителен.");
        }
        else if (inventoryNumber.Length > InventoryNumberMaxLength)
        {
            errors.Add($"Инвентарният номер може да е най-много {InventoryNumberMaxLength} символа.");
        }
        else if (!InventoryNumberPattern.IsMatch(inventoryNumber))
        {
            errors.Add("Инвентарният номер може да съдържа само букви, цифри, тире (-) и наклонена черта (/), без интервали.");
        }

        return errors;
    }
}
