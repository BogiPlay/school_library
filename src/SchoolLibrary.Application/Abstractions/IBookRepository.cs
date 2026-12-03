using SchoolLibrary.Domain.Entities;

namespace SchoolLibrary.Application.Abstractions;

public interface IBookRepository : IRepository<Book>
{
    /// <summary>Търсене по заглавие или автор (FR-04).</summary>
    IReadOnlyList<Book> Search(string text);
}
