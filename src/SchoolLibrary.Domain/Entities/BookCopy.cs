namespace SchoolLibrary.Domain.Entities;

/// <summary>
/// Физически екземпляр на книга. Именно екземплярът се заема, а не заглавието.
/// </summary>
public class BookCopy : IEntity
{
    public int Id { get; set; }

    /// <summary>Връзка към заглавието (много екземпляра → едно заглавие).</summary>
    public int BookId { get; set; }

    /// <summary>Уникален инвентарен номер (FR-02).</summary>
    public string InventoryNumber { get; set; } = string.Empty;

    /// <summary>
    /// Неактивен екземпляр (бракуван, изгубен) не може да се заема (BR-02).
    /// Екземпляри не се изтриват физически, ако имат история (BR-11).
    /// </summary>
    public bool IsActive { get; set; } = true;

    /// <summary>Независимо копие – хранилището никога не връща оригиналния обект.</summary>
    public BookCopy Clone() => (BookCopy)MemberwiseClone();
}
