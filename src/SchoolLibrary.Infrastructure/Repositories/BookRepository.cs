using SchoolLibrary.Application.Abstractions;
using SchoolLibrary.Domain.Entities;
using SchoolLibrary.Infrastructure.Storage;

namespace SchoolLibrary.Infrastructure.Repositories;

/// <summary>Хранилище за <see cref="Book"/>, работещо върху <see cref="JsonDataStore"/>.</summary>
public class BookRepository : IBookRepository
{
    private readonly JsonDataStore _store;

    public BookRepository(JsonDataStore store)
    {
        _store = store;
    }

    // TODO PB-02: реализация върху _store.Data

    public Book? GetById(int id) => throw new NotImplementedException();

    public IReadOnlyList<Book> GetAll() => throw new NotImplementedException();

    public Book Add(Book entity) => throw new NotImplementedException();

    public void Update(Book entity) => throw new NotImplementedException();

    public IReadOnlyList<Book> Search(string text) => throw new NotImplementedException();
}
