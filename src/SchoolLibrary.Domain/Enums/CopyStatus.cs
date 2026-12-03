namespace SchoolLibrary.Domain.Enums;

/// <summary>
/// Наличност на физически екземпляр (FR-05).
/// Не се съхранява – изчислява се от наличието на активно заемане (BR-03).
/// </summary>
public enum CopyStatus
{
    Available = 1,
    OnLoan = 2,
    Inactive = 3
}
