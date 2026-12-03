namespace SchoolLibrary.Domain.Entities;

/// <summary>
/// Заглавие (библиографски запис). Едно заглавие може да има много физически
/// екземпляра (<see cref="BookCopy"/>), всеки със собствен инвентарен номер.
/// </summary>
public class Book : IEntity
{
    public int Id { get; set; }

    /// <summary>Задължително (FR-01).</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>Задължително (FR-01).</summary>
    public string Author { get; set; } = string.Empty;

    public string? Publisher { get; set; }

    public int? Year { get; set; }

    /// <summary>Независимо копие – хранилището никога не връща оригиналния обект.</summary>
    public Book Clone() => (Book)MemberwiseClone();
}
