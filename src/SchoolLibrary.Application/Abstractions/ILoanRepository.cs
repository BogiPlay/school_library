using SchoolLibrary.Domain.Entities;

namespace SchoolLibrary.Application.Abstractions;

public interface ILoanRepository : IRepository<Loan>
{
    IReadOnlyList<Loan> GetActive();

    IReadOnlyList<Loan> GetByReaderId(int readerId);

    /// <summary>Активното заемане на екземпляр, ако има такова (BR-03).</summary>
    Loan? GetActiveByCopyId(int bookCopyId);
}
