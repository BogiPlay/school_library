using SchoolLibrary.Domain.Entities;

namespace SchoolLibrary.Application.Abstractions;

public interface IReaderRepository : IRepository<Reader>
{
    /// <summary>Търсене по уникалния номер на читателската карта.</summary>
    Reader? GetByCardNumber(string cardNumber);

    /// <summary>Търсене по име, фамилия, номер на карта или клас.</summary>
    IReadOnlyList<Reader> Search(string text);
}
