using SchoolLibrary.Application.Abstractions;
using SchoolLibrary.Domain.Entities;
using SchoolLibrary.Infrastructure.Storage;

namespace SchoolLibrary.Infrastructure.Repositories;

public class BookCopyRepository : JsonRepository<BookCopy>, IBookCopyRepository
{
    public BookCopyRepository(JsonDataStore store) : base(store)
    {
    }

    protected override List<BookCopy> Items => Store.Data.BookCopies;

    protected override BookCopy Copy(BookCopy entity) => entity.Clone();

    /// <summary>Сравнението не зависи от главни/малки букви и интервали в краищата (FR-02).</summary>
    public BookCopy? GetByInventoryNumber(string inventoryNumber)
    {
        var wanted = inventoryNumber.Trim();
        return FirstOrDefault(c => string.Equals(c.InventoryNumber.Trim(), wanted, StringComparison.OrdinalIgnoreCase));
    }

    public IReadOnlyList<BookCopy> GetByBookId(int bookId) => Where(c => c.BookId == bookId);
}
