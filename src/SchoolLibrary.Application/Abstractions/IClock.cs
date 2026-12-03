namespace SchoolLibrary.Application.Abstractions;

/// <summary>
/// Източник на текущата дата. Отделен е, за да могат тестовете да подават
/// фиксирана дата при проверка на сроковете и просрочията (BR-04, BR-08).
/// </summary>
public interface IClock
{
    DateOnly Today { get; }
}
