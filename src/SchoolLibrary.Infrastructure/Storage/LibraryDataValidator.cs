using SchoolLibrary.Domain;
using SchoolLibrary.Domain.Entities;

namespace SchoolLibrary.Infrastructure.Storage;

/// <summary>
/// Проверява целостта на заредените данни – напр. ако файлът е редактиран ръчно
/// или е записан непълно. Открива повторени идентификатори, дублирани инвентарни
/// номера и карти, връзки към несъществуващи записи и екземпляр с две активни заемания.
/// </summary>
public static class LibraryDataValidator
{
    /// <summary>Попълва липсващите (null) списъци с празни, напр. при файл от по-стара версия.</summary>
    public static void FillMissingLists(LibraryData data)
    {
        data.Books ??= new List<Book>();
        data.BookCopies ??= new List<BookCopy>();
        data.Readers ??= new List<Reader>();
        data.Loans ??= new List<Loan>();
        data.Users ??= new List<SystemUser>();
    }

    /// <summary>Връща списък с открити проблеми; празен списък = данните са цели.</summary>
    public static List<string> FindProblems(LibraryData data)
    {
        var problems = new List<string>();

        CheckUniqueIds(data.Books, "книги", problems);
        CheckUniqueIds(data.BookCopies, "екземпляри", problems);
        CheckUniqueIds(data.Readers, "читатели", problems);
        CheckUniqueIds(data.Loans, "заемания", problems);
        CheckUniqueIds(data.Users, "потребители", problems);

        CheckUnique(data.BookCopies.Select(c => c.InventoryNumber), "Инвентарен номер", problems);
        CheckUnique(data.Readers.Select(r => r.CardNumber), "Читателска карта", problems);

        var bookIds = data.Books.Select(b => b.Id).ToHashSet();
        var copyIds = data.BookCopies.Select(c => c.Id).ToHashSet();
        var readerIds = data.Readers.Select(r => r.Id).ToHashSet();

        foreach (var copy in data.BookCopies.Where(c => !bookIds.Contains(c.BookId)))
        {
            problems.Add($"Екземпляр {copy.InventoryNumber} е към несъществуваща книга (Id {copy.BookId}).");
        }

        foreach (var loan in data.Loans)
        {
            if (!readerIds.Contains(loan.ReaderId))
            {
                problems.Add($"Заемане {loan.Id} е към несъществуващ читател (Id {loan.ReaderId}).");
            }

            if (!copyIds.Contains(loan.BookCopyId))
            {
                problems.Add($"Заемане {loan.Id} е към несъществуващ екземпляр (Id {loan.BookCopyId}).");
            }

            if (loan.DueDate < loan.LoanDate || loan.ReturnDate < loan.LoanDate)
            {
                problems.Add($"Заемане {loan.Id} има невъзможни дати.");
            }
        }

        foreach (var group in data.Loans.Where(l => l.IsActive).GroupBy(l => l.BookCopyId).Where(g => g.Count() > 1))
        {
            problems.Add($"Екземпляр с Id {group.Key} има {group.Count()} активни заемания едновременно.");
        }

        return problems;
    }

    private static void CheckUniqueIds<T>(IEnumerable<T> items, string name, List<string> problems) where T : IEntity
    {
        foreach (var group in items.GroupBy(i => i.Id).Where(g => g.Count() > 1))
        {
            problems.Add($"Повторен идентификатор {group.Key} в списъка с {name}.");
        }
    }

    private static void CheckUnique(IEnumerable<string> values, string name, List<string> problems)
    {
        foreach (var group in values
                     .Where(v => !string.IsNullOrWhiteSpace(v))
                     .GroupBy(IdentifierKey.For)
                     .Where(g => g.Count() > 1))
        {
            problems.Add($"{name} {group.First().Trim()} се среща {group.Count()} пъти.");
        }
    }
}
