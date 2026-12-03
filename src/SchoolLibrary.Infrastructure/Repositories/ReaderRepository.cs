using SchoolLibrary.Application.Abstractions;
using SchoolLibrary.Domain;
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
        var wanted = IdentifierKey.For(cardNumber);
        return FirstOrDefault(r => IdentifierKey.For(r.CardNumber) == wanted);
    }

    public IReadOnlyList<Reader> Search(string text) =>
        Where(r => ContainsText(r.FirstName, text)
                   || ContainsText(r.LastName, text)
                   || ContainsText(r.FullName, text)
                   || IdentifierKey.For(r.CardNumber).Contains(IdentifierKey.For(text), StringComparison.Ordinal)
                   || ContainsText(r.SchoolClass, text));
}
