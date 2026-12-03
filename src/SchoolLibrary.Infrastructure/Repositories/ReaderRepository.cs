using SchoolLibrary.Application.Abstractions;
using SchoolLibrary.Domain.Entities;
using SchoolLibrary.Infrastructure.Storage;

namespace SchoolLibrary.Infrastructure.Repositories;

public class ReaderRepository : JsonRepository<Reader>, IReaderRepository
{
    public ReaderRepository(JsonDataStore store) : base(store)
    {
    }

    protected override List<Reader> Items => Store.Data.Readers;

    protected override Reader Copy(Reader entity) => entity.Clone();

    public Reader? GetByCardNumber(string cardNumber)
    {
        var wanted = cardNumber.Trim();
        return FirstOrDefault(r => string.Equals(r.CardNumber.Trim(), wanted, StringComparison.OrdinalIgnoreCase));
    }

    public IReadOnlyList<Reader> Search(string text) =>
        Where(r => ContainsText(r.FirstName, text)
                   || ContainsText(r.LastName, text)
                   || ContainsText(r.FullName, text)
                   || ContainsText(r.CardNumber, text)
                   || ContainsText(r.SchoolClass, text));
}
