using SchoolLibrary.Application.Abstractions;
using SchoolLibrary.Application.Models;
using SchoolLibrary.Application.Validation;
using SchoolLibrary.Domain.Entities;
using SchoolLibrary.Domain.Enums;

namespace SchoolLibrary.Application.Services;

/// <summary>
/// Модул „Книги“: заглавия, физически екземпляри и търсене в каталога
/// (FR-01, FR-02, FR-04, FR-05, FR-11, BR-11).
/// </summary>
public class CatalogService
{
    private readonly IBookRepository _books;
    private readonly IBookCopyRepository _copies;
    private readonly ILoanRepository _loans;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;

    public CatalogService(
        IBookRepository books,
        IBookCopyRepository copies,
        ILoanRepository loans,
        IUnitOfWork unitOfWork,
        IClock clock)
    {
        _books = books;
        _copies = copies;
        _loans = loans;
        _unitOfWork = unitOfWork;
        _clock = clock;
    }

    public Book? GetBook(int bookId) => _books.GetById(bookId);

    public BookCopy? GetCopy(int bookCopyId) => _copies.GetById(bookCopyId);

    public IReadOnlyList<BookCopy> GetCopies(int bookId) =>
        _copies.GetByBookId(bookId).OrderBy(c => c.InventoryNumber, StringComparer.OrdinalIgnoreCase).ToList();

    /// <summary>Добавя ново заглавие заедно с първия му физически екземпляр.</summary>
    public OperationResult<BookCopy> AddBookWithCopy(Book book, string inventoryNumber)
    {
        var normalizedBook = BookValidator.Normalize(book);
        var normalizedNumber = BookValidator.NormalizeInventoryNumber(inventoryNumber);

        var errors = BookValidator.Validate(normalizedBook, _clock.Today.Year);
        errors.AddRange(ValidateInventoryNumber(normalizedNumber, exceptCopyId: null));
        if (errors.Count > 0)
        {
            return OperationResult<BookCopy>.Fail(ServiceHelpers.JoinErrors(errors));
        }

        // DEF-02: същото издание вече съществува → трябва да се добави екземпляр, а не ново заглавие.
        var sameEdition = _books.GetAll().FirstOrDefault(b => IsSameEdition(b, normalizedBook));
        if (sameEdition is not null)
        {
            return OperationResult<BookCopy>.Fail(
                $"Книгата „{sameEdition.Title}“ от {sameEdition.Author} вече е в каталога. " +
                "За още едно копие я изберете в каталога и натиснете „Добави екземпляр“.");
        }

        normalizedBook.Id = 0;
        var savedBook = _books.Add(normalizedBook);
        var copy = _copies.Add(new BookCopy { BookId = savedBook.Id, InventoryNumber = normalizedNumber, IsActive = true });

        if (ServiceHelpers.TrySave(_unitOfWork) is { } saveError)
        {
            return OperationResult<BookCopy>.Fail(saveError.Message);
        }

        return OperationResult<BookCopy>.Ok(copy, $"Книгата „{savedBook.Title}“ е добавена с инвентарен номер {copy.InventoryNumber}.");
    }

    /// <summary>Добавя още един физически екземпляр към съществуващо заглавие.</summary>
    public OperationResult<BookCopy> AddCopy(int bookId, string inventoryNumber)
    {
        var book = _books.GetById(bookId);
        if (book is null)
        {
            return OperationResult<BookCopy>.Fail("Книгата не е намерена. Обновете списъка и опитайте отново.");
        }

        var normalizedNumber = BookValidator.NormalizeInventoryNumber(inventoryNumber);
        var errors = ValidateInventoryNumber(normalizedNumber, exceptCopyId: null);
        if (errors.Count > 0)
        {
            return OperationResult<BookCopy>.Fail(ServiceHelpers.JoinErrors(errors));
        }

        var copy = _copies.Add(new BookCopy { BookId = bookId, InventoryNumber = normalizedNumber, IsActive = true });

        if (ServiceHelpers.TrySave(_unitOfWork) is { } saveError)
        {
            return OperationResult<BookCopy>.Fail(saveError.Message);
        }

        return OperationResult<BookCopy>.Ok(copy, $"Добавен е екземпляр {copy.InventoryNumber} на „{book.Title}“.");
    }

    /// <summary>Редактира данните за заглавието. Промяната важи за всички негови екземпляри.</summary>
    public OperationResult UpdateBook(Book book)
    {
        if (_books.GetById(book.Id) is null)
        {
            return OperationResult.Fail("Книгата не е намерена. Обновете списъка и опитайте отново.");
        }

        var normalized = BookValidator.Normalize(book);
        var errors = BookValidator.Validate(normalized, _clock.Today.Year);
        if (errors.Count > 0)
        {
            return OperationResult.Fail(ServiceHelpers.JoinErrors(errors));
        }

        _books.Update(normalized);

        return ServiceHelpers.TrySave(_unitOfWork) ?? OperationResult.Ok("Промените по книгата са записани.");
    }

    /// <summary>
    /// Редактира заглавието и инвентарния номер на избрания екземпляр наведнъж:
    /// ако някое от двете е невалидно, не се записва нищо.
    /// </summary>
    public OperationResult UpdateBookAndCopy(Book book, int bookCopyId, string inventoryNumber)
    {
        var copy = _copies.GetById(bookCopyId);
        if (_books.GetById(book.Id) is null || copy is null || copy.BookId != book.Id)
        {
            return OperationResult.Fail("Книгата или екземплярът не са намерени. Обновете списъка и опитайте отново.");
        }

        var normalizedBook = BookValidator.Normalize(book);
        var normalizedNumber = BookValidator.NormalizeInventoryNumber(inventoryNumber);

        var errors = BookValidator.Validate(normalizedBook, _clock.Today.Year);
        errors.AddRange(ValidateInventoryNumber(normalizedNumber, exceptCopyId: bookCopyId));
        if (errors.Count > 0)
        {
            return OperationResult.Fail(ServiceHelpers.JoinErrors(errors));
        }

        _books.Update(normalizedBook);
        copy.InventoryNumber = normalizedNumber;
        _copies.Update(copy);

        return ServiceHelpers.TrySave(_unitOfWork) ?? OperationResult.Ok("Промените са записани.");
    }

    /// <summary>Сменя инвентарния номер на екземпляр (напр. при грешно въвеждане).</summary>
    public OperationResult UpdateCopyInventoryNumber(int bookCopyId, string inventoryNumber)
    {
        var copy = _copies.GetById(bookCopyId);
        if (copy is null)
        {
            return OperationResult.Fail("Екземплярът не е намерен. Обновете списъка и опитайте отново.");
        }

        var normalizedNumber = BookValidator.NormalizeInventoryNumber(inventoryNumber);
        var errors = ValidateInventoryNumber(normalizedNumber, exceptCopyId: bookCopyId);
        if (errors.Count > 0)
        {
            return OperationResult.Fail(ServiceHelpers.JoinErrors(errors));
        }

        copy.InventoryNumber = normalizedNumber;
        _copies.Update(copy);

        return ServiceHelpers.TrySave(_unitOfWork) ?? OperationResult.Ok("Инвентарният номер е променен.");
    }

    /// <summary>
    /// Активира или деактивира екземпляр (бракуван, изгубен). Екземпляри не се изтриват,
    /// за да се пази историята. Зает екземпляр не може да бъде деактивиран (BR-11).
    /// </summary>
    public OperationResult SetCopyActive(int bookCopyId, bool isActive)
    {
        var copy = _copies.GetById(bookCopyId);
        if (copy is null)
        {
            return OperationResult.Fail("Екземплярът не е намерен. Обновете списъка и опитайте отново.");
        }

        if (!isActive && _loans.GetActiveByCopyId(bookCopyId) is not null)
        {
            return OperationResult.Fail($"Екземпляр {copy.InventoryNumber} в момента е зает и не може да бъде деактивиран. Първо регистрирайте връщането.");
        }

        if (copy.IsActive == isActive)
        {
            return OperationResult.Ok();
        }

        copy.IsActive = isActive;
        _copies.Update(copy);

        return ServiceHelpers.TrySave(_unitOfWork)
               ?? OperationResult.Ok(isActive
                   ? $"Екземпляр {copy.InventoryNumber} е активиран."
                   : $"Екземпляр {copy.InventoryNumber} е деактивиран.");
    }

    /// <summary>
    /// Търсене по заглавие, автор или инвентарен номер (FR-04). Празен текст връща целия каталог.
    /// Няколко думи се търсят заедно („вазов игото“). Резултатът е по екземпляри, със статус
    /// за всеки (FR-05), а за заетите – краен срок и дали са просрочени спрямо днешната дата.
    /// </summary>
    public IReadOnlyList<CatalogItem> Search(string? text)
    {
        var query = new SearchQuery(text);
        var today = _clock.Today;
        var books = _books.GetAll().ToDictionary(b => b.Id);
        var activeLoans = _loans.GetActive().GroupBy(l => l.BookCopyId).ToDictionary(g => g.Key, g => g.First());
        var copiesOnLoan = activeLoans.Keys.ToHashSet();

        return _copies.GetAll()
            .Where(c => books.ContainsKey(c.BookId))
            .Select(c =>
            {
                var book = books[c.BookId];
                activeLoans.TryGetValue(c.Id, out var loan);
                return new CatalogItem(
                    c.Id, book.Id, c.InventoryNumber, book.Title, book.Author, book.Publisher, book.Year,
                    ServiceHelpers.GetStatus(c, copiesOnLoan),
                    loan?.DueDate,
                    loan?.IsOverdue(today) ?? false);
            })
            .Where(item => query.IsEmpty || query.Matches(new[] { item.Title, item.Author }, item.InventoryNumber))
            .OrderBy(item => item.Title, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(item => item.InventoryNumber, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    /// <summary>
    /// Търсене по заглавие и автор с обобщена наличност за всяко заглавие (FR-04, FR-05):
    /// колко екземпляра има, колко са налични, заети и неактивни и кога най-рано се очаква връщане.
    /// Заглавия, търсени по инвентарен номер, също се намират.
    /// </summary>
    public IReadOnlyList<TitleAvailability> SearchTitles(string? text)
    {
        var query = new SearchQuery(text);

        return Search(null)
            .GroupBy(item => item.BookId)
            .Where(group => query.IsEmpty
                            || group.Any(i => query.Matches(new[] { i.Title, i.Author }, i.InventoryNumber)))
            .Select(group =>
            {
                var first = group.First();
                return new TitleAvailability(
                    first.BookId,
                    first.Title,
                    first.Author,
                    first.Publisher,
                    first.Year,
                    group.Count(),
                    group.Count(i => i.Status == CopyStatus.Available),
                    group.Count(i => i.Status == CopyStatus.OnLoan),
                    group.Count(i => i.Status == CopyStatus.Inactive),
                    group.Where(i => i.DueDate is not null).Min(i => i.DueDate));
            })
            .ToList();
    }

    /// <summary>Едно и също издание: заглавие, автор, издателство и година съвпадат (без значение от главни/малки букви).</summary>
    private static bool IsSameEdition(Book existing, Book candidate) =>
        string.Equals(existing.Title, candidate.Title, StringComparison.OrdinalIgnoreCase)
        && string.Equals(existing.Author, candidate.Author, StringComparison.OrdinalIgnoreCase)
        && string.Equals(existing.Publisher ?? string.Empty, candidate.Publisher ?? string.Empty, StringComparison.OrdinalIgnoreCase)
        && existing.Year == candidate.Year;

    private List<string> ValidateInventoryNumber(string normalizedNumber, int? exceptCopyId)
    {
        var errors = BookValidator.ValidateInventoryNumber(normalizedNumber);
        if (errors.Count == 0)
        {
            var existing = _copies.GetByInventoryNumber(normalizedNumber);
            if (existing is not null && existing.Id != exceptCopyId)
            {
                errors.Add($"Инвентарен номер {normalizedNumber} вече е използван за друг екземпляр.");
            }
        }

        return errors;
    }
}
