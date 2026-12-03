using SchoolLibrary.Domain.Entities;

namespace SchoolLibrary.Application.Abstractions;

public interface IBookCopyRepository : IRepository<BookCopy>
{
    /// <summary>Търсене по инвентарен номер – използва се и за проверка за уникалност (FR-02).</summary>
    BookCopy? GetByInventoryNumber(string inventoryNumber);

    IReadOnlyList<BookCopy> GetByBookId(int bookId);
}
