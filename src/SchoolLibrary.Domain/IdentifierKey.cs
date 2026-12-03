namespace SchoolLibrary.Domain;

/// <summary>
/// Ключ за сравняване на инвентарни номера и номера на читателски карти.
/// Кирилските букви, които изглеждат като латински (А, В, Е, К, М, Н, О, Р, С, Т, У, Х),
/// се приравняват към латинските, защото на етикета „А-001“ и „A-001“ не се различават,
/// а на българска клавиатура лесно се въвежда грешната (DEF-03).
/// Записаният номер не се променя – ключът се използва само за сравнение и търсене.
/// </summary>
public static class IdentifierKey
{
    private static readonly Dictionary<char, char> LookAlikes = new()
    {
        ['А'] = 'A', ['В'] = 'B', ['Е'] = 'E', ['К'] = 'K', ['М'] = 'M', ['Н'] = 'H',
        ['О'] = 'O', ['Р'] = 'P', ['С'] = 'C', ['Т'] = 'T', ['У'] = 'Y', ['Х'] = 'X',
    };

    public static string For(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var chars = value.Trim().ToUpperInvariant().ToCharArray();
        for (var i = 0; i < chars.Length; i++)
        {
            if (LookAlikes.TryGetValue(chars[i], out var latin))
            {
                chars[i] = latin;
            }
        }

        return new string(chars);
    }

    public static bool AreSame(string? first, string? second) => For(first) == For(second);
}
