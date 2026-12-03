using SchoolLibrary.Domain;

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

    /// <summary>
    /// Като <see cref="Matches(string?[])"/>, но идентификаторът (инвентарен номер, карта) се сравнява
    /// по <see cref="IdentifierKey"/> – „ка-007“ на кирилица намира „KA-007“ на латиница (DEF-03).
    /// </summary>
    public bool Matches(string?[] textFields, string? identifier)
    {
        var identifierKey = IdentifierKey.For(identifier);
        return _words.All(word =>
            textFields.Any(field => field is not null && field.Contains(word, StringComparison.OrdinalIgnoreCase))
            || (identifierKey.Length > 0 && identifierKey.Contains(IdentifierKey.For(word), StringComparison.Ordinal)));
    }
}
