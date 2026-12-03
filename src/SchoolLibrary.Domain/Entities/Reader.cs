using SchoolLibrary.Domain.Enums;

namespace SchoolLibrary.Domain.Entities;

/// <summary>Читател – ученик или учител (FR-03).</summary>
public class Reader : IEntity
{
    public int Id { get; set; }

    /// <summary>
    /// Уникален идентификатор на читателя (номер на читателска карта), напр. „R-0001“.
    /// Генерира се автоматично, ако не е въведен.
    /// </summary>
    public string CardNumber { get; set; } = string.Empty;

    public string FirstName { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;

    public ReaderType Type { get; set; }

    /// <summary>Клас (напр. „10Б“). Задължителен само за ученици.</summary>
    public string? SchoolClass { get; set; }

    /// <summary>Неактивен читател не може да получава нови книги (BR-10).</summary>
    public bool IsActive { get; set; } = true;

    public string FullName => $"{FirstName} {LastName}";

    /// <summary>Независимо копие – хранилището никога не връща оригиналния обект.</summary>
    public Reader Clone() => (Reader)MemberwiseClone();
}
