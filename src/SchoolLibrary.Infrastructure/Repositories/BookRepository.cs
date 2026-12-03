using SchoolLibrary.Application.Abstractions;
using SchoolLibrary.Domain.Entities;
using SchoolLibrary.Infrastructure.Storage;

namespace SchoolLibrary.Infrastructure.Repositories;

public class BookRepository : JsonRepository<Book>, IBookRepository
{
    public BookRepository(JsonDataStore store) : base(store)
    {
    }

    protected override List<Book> Items => Store.Data.Books;

    protected override Book Copy(Book entity) => entity.Clone();

    public IReadOnlyList<Book> Search(string text) =>
        Where(b => ContainsText(b.Title, text) || ContainsText(b.Author, text));
}
