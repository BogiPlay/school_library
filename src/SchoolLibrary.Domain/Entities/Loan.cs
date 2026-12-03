namespace SchoolLibrary.Domain.Entities;

/// <summary>
/// Заемане – свързва един <see cref="Reader"/> с един <see cref="BookCopy"/>
/// за определен период. Записите не се изтриват, за да се пази историята (BR-09).
/// </summary>
public class Loan : IEntity
{
    public int Id { get; set; }

    public int ReaderId { get; set; }

    public int BookCopyId { get; set; }

    /// <summary>Дата на заемане (BR-04).</summary>
    public DateOnly LoanDate { get; set; }

    /// <summary>Краен срок за връщане (BR-05).</summary>
    public DateOnly DueDate { get; set; }

    /// <summary>Действителна дата на връщане; null докато заемането е активно (FR-07).</summary>
    public DateOnly? ReturnDate { get; set; }

    public bool IsActive => ReturnDate is null;

    /// <summary>
    /// Просрочено е активно заемане, ако днешната дата е СЛЕД крайния срок.
    /// На самия краен срок заемането още не е просрочено (BR-08).
    /// </summary>
    public bool IsOverdue(DateOnly today) => IsActive && today > DueDate;

    /// <summary>Независимо копие – хранилището никога не връща оригиналния обект.</summary>
    public Loan Clone() => (Loan)MemberwiseClone();
}
