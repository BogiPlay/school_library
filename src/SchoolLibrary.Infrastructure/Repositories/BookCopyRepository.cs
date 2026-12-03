using SchoolLibrary.Application.Abstractions;
using SchoolLibrary.Domain;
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

    /// <summary>
    /// Сравнението не зависи от главни/малки букви, интервали в краищата и от кирилски
    /// букви, които изглеждат като латински (FR-02, DEF-03).
    /// </summary>
    public BookCopy? GetByInventoryNumber(string inventoryNumber)
    {
        var wanted = IdentifierKey.For(inventoryNumber);
        return FirstOrDefault(c => IdentifierKey.For(c.InventoryNumber) == wanted);
    }

    public IReadOnlyList<BookCopy> GetByBookId(int bookId) => Where(c => c.BookId == bookId);
}
