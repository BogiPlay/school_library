using SchoolLibrary.Application.Abstractions;
using SchoolLibrary.Domain.Entities;
using SchoolLibrary.Infrastructure.Storage;

namespace SchoolLibrary.Infrastructure.Repositories;

/// <summary>Хранилище за <see cref="Loan"/>, работещо върху <see cref="JsonDataStore"/>.</summary>
public class LoanRepository : ILoanRepository
{
    private readonly JsonDataStore _store;

    public LoanRepository(JsonDataStore store)
    {
        _store = store;
    }

    // TODO PB-02: реализация върху _store.Data

    public Loan? GetById(int id) => throw new NotImplementedException();

    public IReadOnlyList<Loan> GetAll() => throw new NotImplementedException();

    public Loan Add(Loan entity) => throw new NotImplementedException();

    public void Update(Loan entity) => throw new NotImplementedException();

    public IReadOnlyList<Loan> GetActive() => throw new NotImplementedException();

    public IReadOnlyList<Loan> GetByReaderId(int readerId) => throw new NotImplementedException();

    public Loan? GetActiveByCopyId(int bookCopyId) => throw new NotImplementedException();
}
