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
    private const string DateFormat = "dd.MM.yyyy";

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

    public LibraryRules Rules => _rules;

    // ======================== Заемане (UC-01, FR-06) ========================

    /// <summary>
    /// Проверява дали заемането е позволено, без да записва нищо, и връща
    /// какво ще бъде записано – за показване преди потвърждението.
    /// </summary>
    public OperationResult<LoanPreview> PreviewLoan(int readerId, int bookCopyId)
    {
        var check = CheckLoan(readerId, bookCopyId);
        if (check.Errors.Count > 0)
        {
            return OperationResult<LoanPreview>.Fail(ServiceHelpers.JoinErrors(check.Errors));
        }

        var today = _clock.Today;
        return OperationResult<LoanPreview>.Ok(new LoanPreview(
            check.Reader!.FullName,
            check.Reader.CardNumber,
            check.Copy!.InventoryNumber,
            check.Book?.Title ?? string.Empty,
            today,
            today.AddDays(_rules.LoanPeriodDays)));
    }

    /// <summary>
    /// Регистрира заемане. Проверява BR-01, BR-02, BR-03, BR-06, BR-07 и BR-10;
    /// записва днешната дата (BR-04) и краен срок след <see cref="LibraryRules.LoanPeriodDays"/> дни (BR-05).
    /// След записа екземплярът се показва като зает, защото има активно заемане (FR-05).
    /// </summary>
    public OperationResult<Loan> LendCopy(int readerId, int bookCopyId)
    {
        var check = CheckLoan(readerId, bookCopyId);
        if (check.Errors.Count > 0)
        {
            return OperationResult<Loan>.Fail(ServiceHelpers.JoinErrors(check.Errors));
        }

        var today = _clock.Today;
        var loan = _loans.Add(new Loan
        {
            ReaderId = readerId,
            BookCopyId = bookCopyId,
            LoanDate = today,
            DueDate = today.AddDays(_rules.LoanPeriodDays),
            ReturnDate = null,
        });

        if (ServiceHelpers.TrySave(_unitOfWork) is { } saveError)
        {
            return OperationResult<Loan>.Fail(saveError.Message);
        }

        return OperationResult<Loan>.Ok(
            loan,
            $"„{check.Book?.Title}“ ({check.Copy!.InventoryNumber}) е заета от {check.Reader!.FullName}. " +
            $"Краен срок за връщане: {loan.DueDate.ToString(DateFormat)}.");
    }

    // ======================== Връщане (UC-02, FR-07) ========================

    /// <summary>
    /// Приключва заемането: записва действителната дата на връщане (BR-09).
    /// Записът не се изтрива – остава в историята, а екземплярът отново е наличен.
    /// </summary>
    public OperationResult ReturnCopy(int loanId)
    {
        var loan = _loans.GetById(loanId);
        if (loan is null)
        {
            return OperationResult.Fail("Заемането не е намерено. Обновете списъка и опитайте отново.");
        }

        if (!loan.IsActive)
        {
            return OperationResult.Fail($"Тази книга вече е върната на {loan.ReturnDate!.Value.ToString(DateFormat)}.");
        }

        var today = _clock.Today;
        var daysLate = loan.IsOverdue(today) ? today.DayNumber - loan.DueDate.DayNumber : 0;

        loan.ReturnDate = today;
        _loans.Update(loan);

        if (ServiceHelpers.TrySave(_unitOfWork) is { } saveError)
        {
            return saveError;
        }

        var copy = _copies.GetById(loan.BookCopyId);
        var message = $"Екземпляр {copy?.InventoryNumber} е върнат и отново е наличен.";
        if (daysLate > 0)
        {
            message += $" Върнат е с {daysLate} {(daysLate == 1 ? "ден" : "дни")} закъснение.";
        }

        return OperationResult.Ok(message);
    }

    /// <summary>
    /// Намира активното заемане на екземпляр по инвентарен номер (UC-02, стъпка 2).
    /// </summary>
    public OperationResult<LoanView> FindActiveLoanByInventoryNumber(string inventoryNumber)
    {
        var copy = _copies.GetByInventoryNumber(inventoryNumber.Trim());
        if (copy is null)
        {
            return OperationResult<LoanView>.Fail($"Няма екземпляр с инвентарен номер {inventoryNumber.Trim().ToUpperInvariant()}.");
        }

        var loan = _loans.GetActiveByCopyId(copy.Id);
        if (loan is null)
        {
            return OperationResult<LoanView>.Fail($"Няма активно заемане за екземпляр {copy.InventoryNumber}.");
        }

        return OperationResult<LoanView>.Ok(ToViews(new[] { loan }).Single());
    }

    // ======================== Наличност и списъци ========================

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

    /// <summary>
    /// Активни заемания (FR-09), подредени по краен срок – първо най-спешните.
    /// Филтърът търси в име и карта на читателя, заглавие и инвентарен номер.
    /// </summary>
    public IReadOnlyList<LoanView> GetActiveLoans(string? filter = null) =>
        Filter(ToViews(_loans.GetActive()), filter)
            .OrderBy(l => l.DueDate)
            .ThenBy(l => l.ReaderName, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

    /// <summary>
    /// Просрочени активни заемания спрямо днешната дата (FR-08, BR-08) – първо най-дълго просрочените.
    /// Изчисляват се при всяко извикване, така че списъкът винаги отговаря на текущата дата.
    /// </summary>
    public IReadOnlyList<LoanView> GetOverdueLoans() =>
        GetActiveLoans()
            .Where(l => l.IsOverdue)
            .OrderByDescending(l => l.DaysOverdue)
            .ThenBy(l => l.ReaderName, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

    /// <summary>Просрочените заемания на един читател – причината да не може да заема (BR-07).</summary>
    public IReadOnlyList<LoanView> GetOverdueLoansForReader(int readerId) =>
        GetReaderHistory(readerId).Where(l => l.IsOverdue).ToList();

    /// <summary>Цялата история на заеманията на читател – активни и върнати (FR-07).</summary>
    public IReadOnlyList<LoanView> GetReaderHistory(int readerId) =>
        ToViews(_loans.GetByReaderId(readerId))
            .OrderByDescending(l => l.LoanDate)
            .ThenByDescending(l => l.LoanId)
            .ToList();

    /// <summary>
    /// Справка за състоянието на библиотеката към днешната дата (FR-10).
    /// Всеки екземпляр се брои точно в една група: наличен, зает или неактивен.
    /// </summary>
    public LibraryReport GetReport()
    {
        var today = _clock.Today;
        var copies = _copies.GetAll();
        var activeLoans = _loans.GetActive();
        var copiesOnLoan = activeLoans.Select(l => l.BookCopyId).ToHashSet();
        var statuses = copies.Select(c => ServiceHelpers.GetStatus(c, copiesOnLoan)).ToList();
        var overdue = activeLoans.Where(l => l.IsOverdue(today)).ToList();

        return new LibraryReport(
            today,
            TotalTitles: _books.GetAll().Count,
            TotalCopies: copies.Count,
            AvailableCopies: statuses.Count(s => s == CopyStatus.Available),
            CopiesOnLoan: statuses.Count(s => s == CopyStatus.OnLoan),
            InactiveCopies: statuses.Count(s => s == CopyStatus.Inactive),
            ActiveLoans: activeLoans.Count,
            OverdueLoans: overdue.Count,
            ActiveReaders: _readers.GetAll().Count(r => r.IsActive),
            ReadersWithOverdueLoans: overdue.Select(l => l.ReaderId).Distinct().Count());
    }

    // ======================== Проверки ========================

    private sealed record LoanCheck(Reader? Reader, BookCopy? Copy, Book? Book, List<string> Errors);

    /// <summary>
    /// Всички бизнес правила за заемане. Връща всички нарушения наведнъж,
    /// за да види библиотекарят веднага какво пречи (UC-01, A1–A5).
    /// </summary>
    private LoanCheck CheckLoan(int readerId, int bookCopyId)
    {
        var errors = new List<string>();
        var today = _clock.Today;

        // BR-01, BR-10 – читателят съществува и е активен
        var reader = _readers.GetById(readerId);
        if (reader is null)
        {
            errors.Add("Изберете читател.");
        }
        else if (!reader.IsActive)
        {
            errors.Add($"Читателят {reader.FullName} е неактивен и не може да получава нови книги.");
        }

        // BR-02, BR-03 – екземплярът съществува, активен е и не е зает
        var copy = _copies.GetById(bookCopyId);
        Book? book = null;
        if (copy is null)
        {
            errors.Add("Изберете екземпляр.");
        }
        else
        {
            book = _books.GetById(copy.BookId);
            if (!copy.IsActive)
            {
                errors.Add($"Екземпляр {copy.InventoryNumber} е неактивен (бракуван или изгубен) и не може да се заема.");
            }

            var existingLoan = _loans.GetActiveByCopyId(copy.Id);
            if (existingLoan is not null)
            {
                var holder = existingLoan.ReaderId == readerId ? "от същия читател" : "от друг читател";
                errors.Add($"Екземпляр {copy.InventoryNumber} вече е зает {holder} до {existingLoan.DueDate.ToString(DateFormat)}. Изберете наличен екземпляр.");
            }
        }

        // BR-06, BR-07 – лимит и просрочени заемания на читателя
        if (reader is not null)
        {
            var activeLoans = _loans.GetByReaderId(reader.Id).Where(l => l.IsActive).ToList();

            if (activeLoans.Count >= _rules.MaxActiveLoansPerReader)
            {
                errors.Add($"{reader.FullName} вече има {activeLoans.Count} активни заемания – максимумът е {_rules.MaxActiveLoansPerReader}. Първо трябва да върне книга.");
            }

            var overdue = activeLoans.Where(l => l.IsOverdue(today)).ToList();
            if (overdue.Count > 0)
            {
                var titles = string.Join(", ", ToViews(overdue).Select(v => $"„{v.Title}“ ({v.InventoryNumber}, срок {v.DueDate.ToString(DateFormat)})"));
                errors.Add($"{reader.FullName} има просрочени книги и не може да заема нови, докато не ги върне: {titles}.");
            }
        }

        return new LoanCheck(reader, copy, book, errors);
    }

    // ======================== Помощни ========================

    private IEnumerable<LoanView> ToViews(IEnumerable<Loan> loans)
    {
        var today = _clock.Today;
        var readers = new Dictionary<int, Reader?>();
        var copies = new Dictionary<int, BookCopy?>();
        var books = new Dictionary<int, Book?>();

        foreach (var loan in loans)
        {
            if (!readers.TryGetValue(loan.ReaderId, out var reader))
            {
                reader = readers[loan.ReaderId] = _readers.GetById(loan.ReaderId);
            }

            if (!copies.TryGetValue(loan.BookCopyId, out var copy))
            {
                copy = copies[loan.BookCopyId] = _copies.GetById(loan.BookCopyId);
            }

            Book? book = null;
            if (copy is not null && !books.TryGetValue(copy.BookId, out book))
            {
                book = books[copy.BookId] = _books.GetById(copy.BookId);
            }

            var isOverdue = loan.IsOverdue(today);
            yield return new LoanView(
                loan.Id,
                loan.ReaderId,
                reader?.CardNumber ?? string.Empty,
                reader?.FullName ?? "(изтрит читател)",
                loan.BookCopyId,
                copy?.InventoryNumber ?? string.Empty,
                book?.Title ?? "(изтрита книга)",
                book?.Author ?? string.Empty,
                loan.LoanDate,
                loan.DueDate,
                loan.ReturnDate,
                isOverdue,
                isOverdue ? today.DayNumber - loan.DueDate.DayNumber : 0);
        }
    }

    private static IEnumerable<LoanView> Filter(IEnumerable<LoanView> loans, string? filter)
    {
        var query = (filter ?? string.Empty).Trim();
        if (query.Length == 0)
        {
            return loans;
        }

        var queryKey = IdentifierKey.For(query);
        return loans.Where(l =>
            l.ReaderName.Contains(query, StringComparison.OrdinalIgnoreCase)
            || l.Title.Contains(query, StringComparison.OrdinalIgnoreCase)
            || IdentifierKey.For(l.ReaderCardNumber).Contains(queryKey, StringComparison.Ordinal)
            || IdentifierKey.For(l.InventoryNumber).Contains(queryKey, StringComparison.Ordinal));
    }
}
