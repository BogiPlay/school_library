using SchoolLibrary.Domain.Entities;

namespace SchoolLibrary.Application.Abstractions;

public interface IReaderRepository : IRepository<Reader>
{
    /// <summary>Търсене по име или фамилия.</summary>
    IReadOnlyList<Reader> Search(string text);
}
