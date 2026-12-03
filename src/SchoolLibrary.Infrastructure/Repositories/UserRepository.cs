using SchoolLibrary.Application.Abstractions;
using SchoolLibrary.Domain.Entities;
using SchoolLibrary.Infrastructure.Storage;

namespace SchoolLibrary.Infrastructure.Repositories;

/// <summary>Хранилище за <see cref="SystemUser"/>, работещо върху <see cref="JsonDataStore"/>.</summary>
public class UserRepository : IUserRepository
{
    private readonly JsonDataStore _store;

    public UserRepository(JsonDataStore store)
    {
        _store = store;
    }

    // TODO PB-02: реализация върху _store.Data

    public SystemUser? GetById(int id) => throw new NotImplementedException();

    public IReadOnlyList<SystemUser> GetAll() => throw new NotImplementedException();

    public SystemUser Add(SystemUser entity) => throw new NotImplementedException();

    public void Update(SystemUser entity) => throw new NotImplementedException();

    public SystemUser? GetByUsername(string username) => throw new NotImplementedException();
}
