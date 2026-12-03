namespace SchoolLibrary.Domain;

/// <summary>
/// Настройки на бизнес правилата. Стойностите са начални предложения
/// (docs/02_requirements.md, т. 5) и трябва да се потвърдят от библиотекаря.
/// </summary>
public class LibraryRules
{
    /// <summary>Срок за заемане в календарни дни (BR-05).</summary>
    public int LoanPeriodDays { get; init; } = 14;

    /// <summary>Максимален брой активни заемания на читател (BR-06).</summary>
    public int MaxActiveLoansPerReader { get; init; } = 3;
}
