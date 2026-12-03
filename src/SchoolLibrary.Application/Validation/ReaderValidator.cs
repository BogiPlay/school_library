using System.Text.RegularExpressions;
using SchoolLibrary.Domain.Entities;
using SchoolLibrary.Domain.Enums;

namespace SchoolLibrary.Application.Validation;

/// <summary>Проверки и нормализиране на данните за читатели (FR-03, FR-11).</summary>
public static class ReaderValidator
{
    public const int NameMaxLength = 50;
    public const int CardNumberMaxLength = 20;
    public const string CardNumberPrefix = "R-";

    /// <summary>Само букви; позволени са интервал, тире и апостроф между тях („Анна-Мария“).</summary>
    private static readonly Regex NamePattern = new(@"^\p{L}+([ '\-]\p{L}+)*$", RegexOptions.Compiled);

    /// <summary>Клас от 1 до 12 и по желание една буква за паралелка: „5“, „10Б“, „12A“.</summary>
    private static readonly Regex SchoolClassPattern = new(@"^(1[0-2]|[1-9])\p{L}?$", RegexOptions.Compiled);

    private static readonly Regex CardNumberPattern = new(@"^[\p{L}0-9\-]+$", RegexOptions.Compiled);

    /// <summary>
    /// Връща копие с изчистени интервали. Класът се записва без интервали и с главна буква
    /// („10 б“ → „10Б“); за учител класът се премахва.
    /// </summary>
    public static Reader Normalize(Reader reader)
    {
        var copy = reader.Clone();
        copy.FirstName = Text.Clean(reader.FirstName);
        copy.LastName = Text.Clean(reader.LastName);
        copy.CardNumber = (reader.CardNumber ?? string.Empty).Trim().ToUpperInvariant();
        copy.SchoolClass = reader.Type == ReaderType.Student
            ? Text.CleanOptional(reader.SchoolClass)?.Replace(" ", string.Empty).ToUpperInvariant()
            : null;
        return copy;
    }

    /// <summary>Валидира нормализиран читател (без проверката за уникален номер на карта).</summary>
    public static List<string> Validate(Reader reader)
    {
        var errors = new List<string>();

        ValidateName(reader.FirstName, "Името", errors);
        ValidateName(reader.LastName, "Фамилията", errors);

        if (!Enum.IsDefined(reader.Type))
        {
            errors.Add("Изберете тип на читателя – ученик или учител.");
        }
        else if (reader.Type == ReaderType.Student)
        {
            if (string.IsNullOrEmpty(reader.SchoolClass))
            {
                errors.Add("За ученик класът е задължителен.");
            }
            else if (!SchoolClassPattern.IsMatch(reader.SchoolClass))
            {
                errors.Add("Класът трябва да е число от 1 до 12, по желание с буква на паралелката (напр. 10Б).");
            }
        }

        if (reader.CardNumber.Length > CardNumberMaxLength)
        {
            errors.Add($"Номерът на читателската карта може да е най-много {CardNumberMaxLength} символа.");
        }
        else if (reader.CardNumber.Length > 0 && !CardNumberPattern.IsMatch(reader.CardNumber))
        {
            errors.Add("Номерът на читателската карта може да съдържа само букви, цифри и тире.");
        }

        return errors;
    }

    /// <summary>Следващ свободен номер във вида R-0001, R-0002…</summary>
    public static string NextCardNumber(IEnumerable<string> existingCardNumbers)
    {
        var max = 0;
        foreach (var card in existingCardNumbers)
        {
            if (card.StartsWith(CardNumberPrefix, StringComparison.OrdinalIgnoreCase)
                && int.TryParse(card.AsSpan(CardNumberPrefix.Length), out var number)
                && number > max)
            {
                max = number;
            }
        }

        return $"{CardNumberPrefix}{max + 1:D4}";
    }

    private static void ValidateName(string value, string fieldName, List<string> errors)
    {
        if (value.Length == 0)
        {
            errors.Add($"{fieldName} е задължително поле.");
        }
        else if (value.Length > NameMaxLength)
        {
            errors.Add($"{fieldName} може да е най-много {NameMaxLength} символа.");
        }
        else if (!NamePattern.IsMatch(value))
        {
            errors.Add($"{fieldName} може да съдържа само букви, интервал, тире и апостроф.");
        }
    }
}
