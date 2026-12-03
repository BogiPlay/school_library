using SchoolLibrary.Application.Abstractions;
using SchoolLibrary.Domain.Entities;
using SchoolLibrary.Infrastructure.Storage;

namespace SchoolLibrary.Infrastructure.Repositories;

/// <summary>Хранилище за <see cref="BookCopy"/>, работещо върху <see cref="JsonDataStore"/>.</summary>
public class BookCopyRepository : IBookCopyRepository
{
    private readonly JsonDataStore _store;

    public BookCopyRepository(JsonDataStore store)
    {
        _store = store;
    }

    // TODO PB-02: реализация върху _store.Data

    public BookCopy? GetById(int id) => throw new NotImplementedException();

    public IReadOnlyList<BookCopy> GetAll() => throw new NotImplementedException();

    public BookCopy Add(BookCopy entity) => throw new NotImplementedException();

    public void Update(BookCopy entity) => throw new NotImplementedException();

    public BookCopy? GetByInventoryNumber(string inventoryNumber) => throw new NotImplementedException();

    public IReadOnlyList<BookCopy> GetByBookId(int bookId) => throw new NotImplementedException();
}
