using SchoolLibrary.Application.Abstractions;
using SchoolLibrary.Domain.Entities;
using SchoolLibrary.Infrastructure.Storage;

namespace SchoolLibrary.Infrastructure.Repositories;

public class LoanRepository : JsonRepository<Loan>, ILoanRepository
{
    public LoanRepository(JsonDataStore store) : base(store)
    {
    }

    protected override List<Loan> Items => Store.Data.Loans;

    protected override Loan Copy(Loan entity) => entity.Clone();

    public IReadOnlyList<Loan> GetActive() => Where(l => l.IsActive);

    public IReadOnlyList<Loan> GetByReaderId(int readerId) => Where(l => l.ReaderId == readerId);

    public Loan? GetActiveByCopyId(int bookCopyId) => FirstOrDefault(l => l.IsActive && l.BookCopyId == bookCopyId);
}
