using SchoolLibrary.Application.Abstractions;
using SchoolLibrary.Domain.Entities;
using SchoolLibrary.Infrastructure.Storage;

namespace SchoolLibrary.Infrastructure.Repositories;

/// <summary>Хранилище за <see cref="Reader"/>, работещо върху <see cref="JsonDataStore"/>.</summary>
public class ReaderRepository : IReaderRepository
{
    private readonly JsonDataStore _store;

    public ReaderRepository(JsonDataStore store)
    {
        _store = store;
    }

    // TODO PB-02: реализация върху _store.Data

    public Reader? GetById(int id) => throw new NotImplementedException();

    public IReadOnlyList<Reader> GetAll() => throw new NotImplementedException();

    public Reader Add(Reader entity) => throw new NotImplementedException();

    public void Update(Reader entity) => throw new NotImplementedException();

    public IReadOnlyList<Reader> Search(string text) => throw new NotImplementedException();
}
