using SchoolLibrary.Domain.Entities;

namespace SchoolLibrary.Infrastructure.Storage;

/// <summary>Всички данни на библиотеката – това се сериализира във файла с данни.</summary>
public class LibraryData
{
    public List<Book> Books { get; set; } = new();

    public List<BookCopy> BookCopies { get; set; } = new();

    public List<Reader> Readers { get; set; } = new();

    public List<Loan> Loans { get; set; } = new();

    public List<SystemUser> Users { get; set; } = new();
}
