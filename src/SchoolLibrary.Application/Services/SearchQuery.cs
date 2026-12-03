namespace SchoolLibrary.Application.Services;

/// <summary>
/// Текст за търсене, разделен на думи. Записът отговаря, ако ВСЯКА дума се среща
/// в някое от полетата – напр. „вазов игото“ намира „Под игото“ от Иван Вазов.
/// Не зависи от главни/малки букви и от излишни интервали.
/// </summary>
internal sealed class SearchQuery
{
    private readonly string[] _words;

    public SearchQuery(string? text)
    {
        _words = (text ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }

    public bool IsEmpty => _words.Length == 0;

    public bool Matches(params string?[] fields) =>
        _words.All(word => fields.Any(field => field is not null && field.Contains(word, StringComparison.OrdinalIgnoreCase)));
}
