using SchoolLibrary.Application.Abstractions;
using SchoolLibrary.Application.Models;
using SchoolLibrary.Domain;
using SchoolLibrary.Domain.Entities;
using SchoolLibrary.Domain.Enums;

namespace SchoolLibrary.Application.Services;

/// <summary>
/// Централна бизнес логика за движението на книги: заемане, връщане,
/// просрочия и справки. Интерфейсът вика само този слой и никога не
/// работи директно с хранилищата (NFR-06).
/// </summary>
public class LibraryService
{
    private readonly IBookRepository _books;
    private readonly IBookCopyRepository _copies;
    private readonly IReaderRepository _readers;
    private readonly ILoanRepository _loans;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;
    private readonly LibraryRules _rules;

    public LibraryService(
        IBookRepository books,
        IBookCopyRepository copies,
        IReaderRepository readers,
        ILoanRepository loans,
        IUnitOfWork unitOfWork,
        IClock clock,
        LibraryRules rules)
    {
        _books = books;
        _copies = copies;
        _readers = readers;
        _loans = loans;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _rules = rules;
    }

    /// <summary>
    /// Регистрира заемане (UC-01, FR-06). Проверява BR-01, BR-02, BR-03,
    /// BR-06, BR-07 и BR-10; записва дата (BR-04) и срок (BR-05).
    /// </summary>
    public OperationResult<Loan> LendCopy(int readerId, int bookCopyId)
    {
        // TODO PB-07
        throw new NotImplementedException();
    }

    /// <summary>Регистрира връщане (UC-02, FR-07, BR-09).</summary>
    public OperationResult ReturnCopy(int loanId)
    {
        // TODO PB-08
        throw new NotImplementedException();
    }

    /// <summary>Наличност на екземпляр (FR-05) – изчислява се от активните заемания.</summary>
    public CopyStatus GetCopyStatus(int bookCopyId)
    {
        var copy = _copies.GetById(bookCopyId)
                   ?? throw new KeyNotFoundException($"Екземпляр с Id {bookCopyId} не съществува.");

        var copiesOnLoan = _loans.GetActiveByCopyId(bookCopyId) is null
            ? new HashSet<int>()
            : new HashSet<int> { bookCopyId };

        return ServiceHelpers.GetStatus(copy, copiesOnLoan);
    }

    /// <summary>Активни заемания (FR-09).</summary>
    public IReadOnlyList<LoanView> GetActiveLoans()
    {
        // TODO PB-10
        throw new NotImplementedException();
    }

    /// <summary>Просрочени активни заемания (FR-08, BR-08).</summary>
    public IReadOnlyList<LoanView> GetOverdueLoans()
    {
        // TODO PB-09
        throw new NotImplementedException();
    }

    /// <summary>Справка за налични, заети и просрочени (FR-10).</summary>
    public LibraryReport GetReport()
    {
        // TODO PB-11
        throw new NotImplementedException();
    }
}
