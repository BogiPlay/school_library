using SchoolLibrary.Application.Abstractions;
using SchoolLibrary.Application.Models;
using SchoolLibrary.Domain.Entities;

namespace SchoolLibrary.Application.Services;

/// <summary>Управление на каталога: заглавия, екземпляри и търсене (FR-01, FR-02, FR-04).</summary>
public class CatalogService
{
    private readonly IBookRepository _books;
    private readonly IBookCopyRepository _copies;
    private readonly ILoanRepository _loans;
    private readonly IUnitOfWork _unitOfWork;

    public CatalogService(
        IBookRepository books,
        IBookCopyRepository copies,
        ILoanRepository loans,
        IUnitOfWork unitOfWork)
    {
        _books = books;
        _copies = copies;
        _loans = loans;
        _unitOfWork = unitOfWork;
    }

    /// <summary>Добавя заглавие с първи екземпляр. Валидира задължителните полета и уникалния инвентарен номер.</summary>
    public OperationResult<BookCopy> AddBookWithCopy(Book book, string inventoryNumber)
    {
        // TODO PB-03
        throw new NotImplementedException();
    }

    /// <summary>Добавя още един екземпляр към съществуващо заглавие.</summary>
    public OperationResult<BookCopy> AddCopy(int bookId, string inventoryNumber)
    {
        // TODO PB-03
        throw new NotImplementedException();
    }

    public OperationResult UpdateBook(Book book)
    {
        // TODO PB-03
        throw new NotImplementedException();
    }

    /// <summary>Отбелязва екземпляр като неактивен; отказва при активно заемане (BR-11).</summary>
    public OperationResult DeactivateCopy(int bookCopyId)
    {
        // TODO PB-03
        throw new NotImplementedException();
    }

    /// <summary>Търсене по заглавие, автор или инвентарен номер (FR-04, NFR-01).</summary>
    public IReadOnlyList<CatalogItem> Search(string text)
    {
        // TODO PB-05
        throw new NotImplementedException();
    }
}
